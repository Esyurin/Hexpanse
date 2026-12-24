using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Facilities
{
    /// <summary>
    /// 좌표별 시설을 소유하고, 배치 규칙과 이웃에 따른 효과를 계산한다 (Facility ADR-001).
    /// </summary>
    public sealed class NationFacilities
    {
        private static readonly FacilityKind[] s_kinds = (FacilityKind[])Enum.GetValues(typeof(FacilityKind));

        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly ResourceDevelopment _development;
        private readonly NationCapital _capital;
        private readonly FacilityConfig _config;
        private readonly Dictionary<HexCoord, FacilityKind> _kindByCoord = new();
        private readonly HashSet<HexCoord> _suspended = new();

        // 잘못된 기록은 ArgumentException으로 거부한다. 돈은 쓰지 않고 배치 알림도 내지 않는다 (Spec 5.7).
        // 이미 지은 시설은 해금 레벨이 나중에 올라도 그대로 둔다.
        public NationFacilities(
            HexWorld world, NationEconomy economy, ResourceDevelopment development, NationCapital capital, FacilityConfig config,
            IEnumerable<PlacedFacility> placedFacilities)
        {
            _world = world;
            _economy = economy;
            _development = development;
            _capital = capital;
            _config = config;

            Restore(placedFacilities);
            _economy.SetFacilityEffects(CalculateEffects());

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            _world.TileLost += OnTileLost;
            _development.TileDeveloped += OnTileDeveloped;
            _capital.LevelChanged += OnCapitalLevelChanged;
        }

        /// <summary>시설이 놓인 직후 그 좌표를 알린다. 돈, 자원, 효과도 이미 바뀌어 있다.</summary>
        public event Action<HexCoord> FacilityPlaced;

        /// <summary>시설을 팔거나 타일을 빼앗겨 시설이 없어진 직후 그 좌표를 알린다. 효과도 이미 바뀌어 있다.</summary>
        public event Action<HexCoord> FacilityRemoved;

        public bool TryGetFacility(HexCoord coord, out FacilityKind kind)
        {
            return _kindByCoord.TryGetValue(coord, out kind);
        }

        /// <summary>놓인 시설의 기록. 나중에 더 놓아도 돌려준 값은 그대로다.</summary>
        public PlacedFacility[] GetPlacedFacilities()
        {
            return _kindByCoord.Select(facility => new PlacedFacility(facility.Key, facility.Value)).ToArray();
        }

        /// <summary>그 종류의 기본 효과와 인접 보너스 수치.</summary>
        public FacilityStats GetStats(FacilityKind kind)
        {
            return _config.GetStats(kind);
        }

        /// <summary>이웃 없이 놓은 시설 하나의 효과. 수도 레벨을 포함한다.</summary>
        public double GetBaseOutput(FacilityKind kind)
        {
            FacilityStats stats = _config.GetStats(kind);
            return stats.EffectKind is FacilityEffectKind.Population or FacilityEffectKind.Click ? stats.Effect * _capital.PopulationRate : stats.Effect;
        }

        /// <summary>수도 레벨이 이 시설을 지을 수 있을 만큼 높은지 알린다.</summary>
        public bool IsUnlocked(FacilityKind kind)
        {
            return _capital.Level >= _config.GetStats(kind).UnlockLevel;
        }

        /// <summary>그 수도 레벨이 되면 새로 지을 수 있는 시설.</summary>
        public IEnumerable<FacilityKind> GetUnlockedAt(int capitalLevel)
        {
            return _config.GetUnlockedAt(capitalLevel);
        }

        /// <summary>그 지형에서 보너스를 받는 시설의 수치. 먼저 해금되는 시설이 앞에 온다.</summary>
        public IEnumerable<FacilityStats> GetFavoringStats(TerrainKind terrain)
        {
            return _config.GetFavoringStats(terrain);
        }

        /// <summary>그 종류를 하나 더 놓는 비용. 보유 수로 정해진다 (Spec FR-002).</summary>
        public double GetNextCost(FacilityKind kind)
        {
            return _config.GetStats(kind).BaseCost * GetCostScale(kind);
        }

        /// <summary>그 종류를 하나 더 놓을 때 돈과 함께 쓰는 자원.</summary>
        public IReadOnlyList<MaterialAmount> GetNextMaterialCosts(FacilityKind kind)
        {
            return ScaleMaterialCosts(kind, GetCostScale(kind));
        }

        /// <summary>그 종류를 하나 팔 때 돌려받는 돈. 마지막으로 놓은 하나의 비용을 기준으로 한다. 놓은 것이 없으면 쓰지 않는다.</summary>
        public double GetRefund(FacilityKind kind)
        {
            return _config.GetStats(kind).BaseCost * GetRefundScale(kind);
        }

        /// <summary>그 종류를 하나 팔 때 돈과 함께 돌려받는 자원.</summary>
        public IReadOnlyList<MaterialAmount> GetMaterialRefunds(FacilityKind kind)
        {
            return ScaleMaterialCosts(kind, GetRefundScale(kind));
        }

        /// <summary>하나만 지을 수 있는 종류를 이미 지었는지 알린다.</summary>
        public bool HasReachedLimit(FacilityKind kind)
        {
            return _config.GetStats(kind).IsSpecial && GetCount(kind) > 0;
        }

        /// <summary>그 종류를 하나라도 놓았는지 알린다.</summary>
        public bool HasFacility(FacilityKind kind)
        {
            return _kindByCoord.ContainsValue(kind);
        }

        /// <summary>특수 시설이 그 타일에 더하는 영향력. 여러 시설의 범위에 들면 모두 더한다.</summary>
        public double GetInfluenceBonus(HexCoord coord)
        {
            double bonus = 0d;
            foreach (KeyValuePair<HexCoord, FacilityKind> facility in _kindByCoord)
            {
                FacilityStats stats = _config.GetStats(facility.Value);
                if (stats.EffectKind == FacilityEffectKind.Influence && (stats.InfluenceRange == 0 || facility.Key.DistanceTo(coord) <= stats.InfluenceRange))
                {
                    bonus += stats.Effect;
                }
            }

            return bonus;
        }

        /// <summary>그 종류를 몇 개 놓았는지.</summary>
        public int GetCount(FacilityKind kind)
        {
            return _kindByCoord.Values.Count(placedKind => placedKind == kind);
        }

        public bool CanPlaceAt(HexCoord coord)
        {
            // 수도의 등급은 자원 없음이라 따로 거른다.
            return _world.IsOwned(coord)
                && !_world.IsCapital(coord)
                && _world.TryGetTile(coord, out ResourceTier tier)
                && tier == ResourceTier.None
                && !_kindByCoord.ContainsKey(coord);
        }

        public IReadOnlyList<HexCoord> GetPlaceableTiles()
        {
            return _world.OwnedTiles.Where(CanPlaceAt).ToArray();
        }

        /// <summary>해금됐고 더 지을 수 있으며, 돈과 자원이 충분하며 놓을 자리가 있는지 알린다.</summary>
        public bool CanPurchase(FacilityKind kind)
        {
            // 매 프레임 불리므로 비용이 모자라면 타일을 훑지 않는다.
            return IsUnlocked(kind) && !HasReachedLimit(kind) && CanAfford(kind) && _world.OwnedTiles.Any(CanPlaceAt);
        }

        /// <summary>
        /// 이웃과 지형의 보너스를 더한 그 자리의 배율. 서로 곱하지 않고 더한다. 신전, 시장, 광산은 이웃을 세는 규칙이 달라 지형만 들어 있다.
        /// </summary>
        public double GetRate(FacilityKind kind, HexCoord coord)
        {
            FacilityStats stats = _config.GetStats(kind);
            return 1d + (stats.AdjacencyBonus * CountFavoredNeighbors(kind, coord)) + GetTerrainBonus(stats, coord);
        }

        /// <summary>그 자리에 놓으면 이웃한 시설들이 더 얻는 배율의 합.</summary>
        public double GetBonusToNeighbors(FacilityKind kind, HexCoord coord)
        {
            double bonus = 0d;
            foreach (HexCoord neighbor in coord.Neighbors())
            {
                if (_kindByCoord.TryGetValue(neighbor, out FacilityKind neighborKind) && GetFavoredNeighbor(neighborKind) == kind)
                {
                    bonus += _config.GetStats(neighborKind).AdjacencyBonus;
                }
            }

            return bonus;
        }

        /// <summary>그 자리의 시설 하나가 내는 효과. 놓기 전에 물어도 놓은 뒤와 같다 (AC-011).</summary>
        public double CalculateOutput(FacilityKind kind, HexCoord coord)
        {
            return kind switch
            {
                FacilityKind.Temple => CalculateTempleOutput(coord),
                FacilityKind.Market => CalculateMarketOutput(coord),
                FacilityKind.Mine => CalculateMineOutput(coord),
                _ => GetBaseOutput(kind) * GetRate(kind, coord),
            };
        }

        /// <summary>그 자리의 시설 하나가 1초에 만드는 자원. 만드는 자원이 없는 종류면 0이다.</summary>
        public double CalculateMaterialOutput(FacilityKind kind, HexCoord coord)
        {
            // 수도의 인구 배율은 곱하지 않는다.
            FacilityStats stats = _config.GetStats(kind);
            return stats.Material.HasValue ? stats.MaterialOutput * GetRate(kind, coord) : 0d;
        }

        // 놓을 수 없으면 이유와 관계없이 상태를 바꾸지 않고 false를 돌려준다 (FR-004).
        public bool TryPlace(FacilityKind kind, HexCoord coord)
        {
            if (!IsUnlocked(kind) || HasReachedLimit(kind) || !CanPlaceAt(coord) || !CanAfford(kind))
            {
                return false;
            }

            // 보유 수가 늘면 비용이 달라지므로 놓기 전에 구한다. 돈이 바뀌는 알림에서 자동 건설이 끼어들 수 있어 돈은 자리와 자원을 정한 뒤에 쓴다.
            double cost = GetNextCost(kind);
            _economy.Materials.TrySpend(GetNextMaterialCosts(kind));
            _kindByCoord.Add(coord, kind);
            _economy.TrySpend(cost);
            _economy.SetFacilityEffects(CalculateEffects());
            FacilityPlaced?.Invoke(coord);
            return true;
        }

        // 시설이 없으면 상태를 바꾸지 않고 false를 돌려준다. 바뀌기 전의 시간을 먼저 반영(NationEconomy.Advance)한 뒤에 불러야 한다.
        public bool TrySell(HexCoord coord)
        {
            if (!_kindByCoord.TryGetValue(coord, out FacilityKind kind))
            {
                return false;
            }

            // 보유 수가 줄면 환급액이 달라지므로 빼기 전에 구한다.
            double refund = GetRefund(kind);
            IReadOnlyList<MaterialAmount> materialRefunds = GetMaterialRefunds(kind);
            Remove(coord);
            _economy.Earn(refund);
            foreach (MaterialAmount material in materialRefunds)
            {
                _economy.Materials.Earn(material.Kind, material.Amount);
            }

            FacilityRemoved?.Invoke(coord);
            return true;
        }

        /// <summary>그 시설이 잠시 멈춰 아무 효과도 내지 않는지 알린다.</summary>
        public bool IsSuspended(HexCoord coord)
        {
            return _suspended.Contains(coord);
        }

        // 멈춘 시설 전체를 넘긴다. 바뀌기 전의 시간을 먼저 반영(NationEconomy.Advance)한 뒤에 불러야 한다. 이웃에게 주는 보너스는 그대로다.
        public void SetSuspended(IReadOnlyCollection<HexCoord> coords)
        {
            if (_suspended.SetEquals(coords))
            {
                return;
            }

            _suspended.Clear();
            _suspended.UnionWith(coords);
            _economy.SetFacilityEffects(CalculateEffects());
        }

        private double GetCostScale(FacilityKind kind)
        {
            return Math.Pow(_config.GetStats(kind).CostRate, GetCount(kind));
        }

        private double GetRefundScale(FacilityKind kind)
        {
            return Math.Pow(_config.GetStats(kind).CostRate, GetCount(kind) - 1) * _config.RefundRate;
        }

        private MaterialAmount[] ScaleMaterialCosts(FacilityKind kind, double scale)
        {
            return _config.GetStats(kind).BaseMaterialCosts.Select(cost => new MaterialAmount(cost.Kind, cost.Amount * scale)).ToArray();
        }

        private void Remove(HexCoord coord)
        {
            _kindByCoord.Remove(coord);
            _suspended.Remove(coord);
            _economy.SetFacilityEffects(CalculateEffects());
        }

        private bool CanAfford(FacilityKind kind)
        {
            return _economy.CanSpend(GetNextCost(kind)) && _economy.Materials.CanSpend(GetNextMaterialCosts(kind));
        }

        private void Restore(IEnumerable<PlacedFacility> placedFacilities)
        {
            var restored = new HashSet<HexCoord>();
            foreach (PlacedFacility facility in placedFacilities)
            {
                if (!Enum.IsDefined(typeof(FacilityKind), facility.Kind))
                {
                    throw new ArgumentException($"{facility.Coord}의 시설 종류가 올바르지 않다: {facility.Kind}", nameof(placedFacilities));
                }

                if (!_world.IsOwned(facility.Coord) || _world.IsCapital(facility.Coord))
                {
                    throw new ArgumentException($"시설을 놓을 수 없는 {facility.Coord}에 시설 기록이 있다", nameof(placedFacilities));
                }

                if (!restored.Add(facility.Coord))
                {
                    throw new ArgumentException($"{facility.Coord}의 시설 기록이 두 번 이상 있다", nameof(placedFacilities));
                }

                // 등장 규칙이 바뀌어 자원이 된 타일로는 계정을 막지 않고 그 기록만 버린다 (Spec 5.7).
                _world.TryGetTile(facility.Coord, out ResourceTier tier);
                if (tier != ResourceTier.None)
                {
                    continue;
                }

                _kindByCoord.Add(facility.Coord, facility.Kind);
            }
        }

        private double GetTerrainBonus(FacilityStats stats, HexCoord coord)
        {
            return _world.GetTerrain(coord) == stats.FavoredTerrain ? stats.TerrainBonus : 0d;
        }

        // 신전, 시장, 광산은 이웃을 세는 규칙이 달라 따로 계산한다.
        private static FacilityKind? GetFavoredNeighbor(FacilityKind kind)
        {
            return kind switch
            {
                FacilityKind.Farm or FacilityKind.Ranch => FacilityKind.Farm,
                FacilityKind.Smithy => FacilityKind.Mine,
                FacilityKind.Library => FacilityKind.Temple,
                _ => null,
            };
        }

        private int CountFavoredNeighbors(FacilityKind kind, HexCoord coord)
        {
            if (GetFavoredNeighbor(kind) is FacilityKind favored)
            {
                return coord.Neighbors().Count(neighbor => IsFacility(neighbor, favored));
            }

            return kind switch
            {
                FacilityKind.Lumberyard => coord.Neighbors().Count(neighbor => _world.TryGetTile(neighbor, out ResourceTier tier) && tier == ResourceTier.Tier1),
                _ => 0,
            };
        }

        private double CalculateTempleOutput(HexCoord coord)
        {
            double output = GetBaseOutput(FacilityKind.Temple);
            return coord.Neighbors().Any(_world.IsCapital) ? output * _config.GetStats(FacilityKind.Temple).AdjacencyBonus : output;
        }

        // 단계가 높아도 개발된 자원 1개로 센다 (Spec 5.2).
        private double CalculateMarketOutput(HexCoord coord)
        {
            FacilityStats stats = _config.GetStats(FacilityKind.Market);
            int developedCount = coord.Neighbors().Count(neighbor => _development.GetLevel(neighbor) > 0);
            return stats.Effect + (stats.AdjacencyBonus * developedCount);
        }

        // 광산마다 따로 더하므로 한 자원에 이웃한 광산이 여럿이면 효과가 더해진다 (Spec 5.2).
        private double CalculateMineOutput(HexCoord coord)
        {
            FacilityStats stats = _config.GetStats(FacilityKind.Mine);
            return coord.Neighbors().Sum(_development.GetIncome) * stats.Effect * (1d + GetTerrainBonus(stats, coord));
        }

        private IEnumerable<HexCoord> GetWorkingTiles(FacilityKind kind)
        {
            return _kindByCoord.Where(facility => facility.Value == kind && !_suspended.Contains(facility.Key)).Select(facility => facility.Key);
        }

        private double SumOutput(FacilityEffectKind effectKind)
        {
            return s_kinds
                .Where(kind => _config.GetStats(kind).EffectKind == effectKind)
                .Sum(kind => GetWorkingTiles(kind).Sum(coord => CalculateOutput(kind, coord)));
        }

        private MaterialAmount[] SumMaterialOutputs()
        {
            return s_kinds
                .Where(kind => _config.GetStats(kind).Material.HasValue)
                .Select(kind => new MaterialAmount(
                    _config.GetStats(kind).Material.Value, GetWorkingTiles(kind).Sum(coord => CalculateMaterialOutput(kind, coord))))
                .ToArray();
        }

        private bool IsFacility(HexCoord coord, FacilityKind kind)
        {
            return _kindByCoord.TryGetValue(coord, out FacilityKind placedKind) && placedKind == kind;
        }

        // 더하고 빼며 고치지 않고 매번 전체를 다시 합한다 (Facility ADR-001).
        private FacilityEffects CalculateEffects()
        {
            return new FacilityEffects(
                SumOutput(FacilityEffectKind.Population),
                SumOutput(FacilityEffectKind.Click),
                SumOutput(FacilityEffectKind.IncomeRate),
                SumOutput(FacilityEffectKind.ResourceIncome),
                SumMaterialOutputs());
        }

        // 빼앗긴 타일의 시설은 환급 없이 사라진다. 시설이 없어도 이웃한 자원이 사라졌을 수 있어 효과를 다시 계산한다.
        private void OnTileLost(HexCoord coord)
        {
            bool hadFacility = _kindByCoord.ContainsKey(coord);
            Remove(coord);
            if (hadFacility)
            {
                FacilityRemoved?.Invoke(coord);
            }
        }

        // 시장과 광산의 효과는 이웃한 자원의 개발에 따라 달라진다 (EC-008).
        private void OnTileDeveloped(HexCoord coord)
        {
            _economy.SetFacilityEffects(CalculateEffects());
        }

        // 인구를 늘리는 시설의 효과에 수도의 인구 배율이 들어 있다.
        private void OnCapitalLevelChanged(int level)
        {
            _economy.SetFacilityEffects(CalculateEffects());
        }
    }
}
