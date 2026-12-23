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
            _development.TileDeveloped += OnTileDeveloped;
            _capital.LevelChanged += OnCapitalLevelChanged;
        }

        /// <summary>시설이 놓인 직후 그 좌표를 알린다. 돈, 밀, 효과도 이미 바뀌어 있다.</summary>
        public event Action<HexCoord> FacilityPlaced;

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
            double effect = _config.GetStats(kind).Effect;
            return kind is FacilityKind.Farm or FacilityKind.Temple ? effect * _capital.PopulationRate : effect;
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

        /// <summary>그 지형에서 보너스를 받는 시설의 수치. 없으면 null이다.</summary>
        public FacilityStats FindFavoringStats(TerrainKind terrain)
        {
            return _config.FindFavoringStats(terrain);
        }

        /// <summary>그 종류를 하나 더 놓는 비용. 보유 수로 정해진다 (Spec FR-002).</summary>
        public double GetNextCost(FacilityKind kind)
        {
            return _config.GetStats(kind).BaseCost * GetCostScale(kind);
        }

        /// <summary>그 종류를 하나 더 놓을 때 돈과 함께 쓰는 밀.</summary>
        public double GetNextWheatCost(FacilityKind kind)
        {
            return _config.GetStats(kind).BaseWheatCost * GetCostScale(kind);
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

        /// <summary>해금됐고 돈과 밀이 충분하며 놓을 자리가 있는지 알린다.</summary>
        public bool CanPurchase(FacilityKind kind)
        {
            // 매 프레임 불리므로 비용이 모자라면 타일을 훑지 않는다.
            return IsUnlocked(kind) && CanAfford(kind) && _world.OwnedTiles.Any(CanPlaceAt);
        }

        /// <summary>그 자리의 시설 하나가 내는 효과. 놓기 전에 물어도 놓은 뒤와 같다 (AC-011).</summary>
        public double CalculateOutput(FacilityKind kind, HexCoord coord)
        {
            return kind switch
            {
                FacilityKind.Farm => CalculateFarmOutput(coord),
                FacilityKind.Temple => CalculateTempleOutput(coord),
                FacilityKind.Market => CalculateMarketOutput(coord),
                FacilityKind.Mine => CalculateMineOutput(coord),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
            };
        }

        /// <summary>그 자리의 시설 하나가 1초에 만드는 밀이나 철. 만드는 자원이 없는 종류면 0이다.</summary>
        public double CalculateMaterialOutput(FacilityKind kind, HexCoord coord)
        {
            // 수도의 인구 배율은 곱하지 않는다.
            FacilityStats stats = _config.GetStats(kind);
            return kind switch
            {
                FacilityKind.Farm => stats.MaterialOutput * GetFarmRate(coord),
                FacilityKind.Mine => stats.MaterialOutput * (1d + GetTerrainBonus(stats, coord)),
                _ => 0d,
            };
        }

        // 놓을 수 없으면 이유와 관계없이 상태를 바꾸지 않고 false를 돌려준다 (FR-004).
        public bool TryPlace(FacilityKind kind, HexCoord coord)
        {
            if (!IsUnlocked(kind) || !CanPlaceAt(coord) || !CanAfford(kind))
            {
                return false;
            }

            // 보유 수가 늘면 비용이 달라지므로 놓기 전에 쓴다.
            _economy.TrySpend(GetNextCost(kind));
            _economy.Materials.TrySpend(MaterialKind.Wheat, GetNextWheatCost(kind));
            _kindByCoord.Add(coord, kind);
            _economy.SetFacilityEffects(CalculateEffects());
            FacilityPlaced?.Invoke(coord);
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
            int ownedCount = _kindByCoord.Values.Count(ownedKind => ownedKind == kind);
            return Math.Pow(_config.GetStats(kind).CostRate, ownedCount);
        }

        private bool CanAfford(FacilityKind kind)
        {
            return _economy.CanSpend(GetNextCost(kind)) && _economy.Materials.CanSpend(MaterialKind.Wheat, GetNextWheatCost(kind));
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

        // 이웃과 지형의 보너스는 서로 곱하지 않고 더한다.
        private double GetFarmRate(HexCoord coord)
        {
            FacilityStats stats = _config.GetStats(FacilityKind.Farm);
            int neighborFarmCount = coord.Neighbors().Count(neighbor => IsFacility(neighbor, FacilityKind.Farm));
            return 1d + (stats.AdjacencyBonus * neighborFarmCount) + GetTerrainBonus(stats, coord);
        }

        private double CalculateFarmOutput(HexCoord coord)
        {
            return GetBaseOutput(FacilityKind.Farm) * GetFarmRate(coord);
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

        private double SumOutput(FacilityKind kind)
        {
            return GetWorkingTiles(kind).Sum(coord => CalculateOutput(kind, coord));
        }

        private double SumMaterialOutput(FacilityKind kind)
        {
            return GetWorkingTiles(kind).Sum(coord => CalculateMaterialOutput(kind, coord));
        }

        private bool IsFacility(HexCoord coord, FacilityKind kind)
        {
            return _kindByCoord.TryGetValue(coord, out FacilityKind placedKind) && placedKind == kind;
        }

        // 더하고 빼며 고치지 않고 매번 전체를 다시 합한다 (Facility ADR-001).
        private FacilityEffects CalculateEffects()
        {
            return new FacilityEffects(
                SumOutput(FacilityKind.Farm),
                SumOutput(FacilityKind.Temple),
                SumOutput(FacilityKind.Market),
                SumOutput(FacilityKind.Mine),
                SumMaterialOutput(FacilityKind.Farm),
                SumMaterialOutput(FacilityKind.Mine));
        }

        // 시장과 광산의 효과는 이웃한 자원의 개발에 따라 달라진다 (EC-008).
        private void OnTileDeveloped(HexCoord coord)
        {
            _economy.SetFacilityEffects(CalculateEffects());
        }

        // 농장과 신전의 효과에 수도의 인구 배율이 들어 있다.
        private void OnCapitalLevelChanged(int level)
        {
            _economy.SetFacilityEffects(CalculateEffects());
        }
    }
}
