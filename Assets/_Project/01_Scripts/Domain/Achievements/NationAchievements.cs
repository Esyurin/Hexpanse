using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Festivals;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Achievements
{
    /// <summary>
    /// 게임의 변화를 듣고 업적의 최고값과 누적값을 센다. 값은 줄지 않으므로 타일을 빼앗기거나 돈을 써도 달성한 업적은 남는다.
    /// </summary>
    public sealed class NationAchievements
    {
        private static readonly Dictionary<FacilityKind, AchievementKind> s_kindByFacility = new()
        {
            [FacilityKind.Farm] = AchievementKind.Farms,
            [FacilityKind.Lumberyard] = AchievementKind.Lumberyards,
            [FacilityKind.Temple] = AchievementKind.Temples,
            [FacilityKind.Quarry] = AchievementKind.Quarries,
            [FacilityKind.Market] = AchievementKind.Markets,
            [FacilityKind.Mine] = AchievementKind.Mines,
            [FacilityKind.Fishery] = AchievementKind.Fisheries,
            [FacilityKind.Ranch] = AchievementKind.Ranches,
            [FacilityKind.Smithy] = AchievementKind.Smithies,
            [FacilityKind.Library] = AchievementKind.Libraries,
        };

        private static readonly Dictionary<MaterialKind, AchievementKind> s_kindByMaterial = new()
        {
            [MaterialKind.Wheat] = AchievementKind.Wheat,
            [MaterialKind.Wood] = AchievementKind.Wood,
            [MaterialKind.Stone] = AchievementKind.Stone,
            [MaterialKind.Iron] = AchievementKind.Iron,
            [MaterialKind.Fish] = AchievementKind.Fish,
            [MaterialKind.Leather] = AchievementKind.Leather,
            [MaterialKind.Tools] = AchievementKind.Tools,
            [MaterialKind.Knowledge] = AchievementKind.Knowledge,
        };

        private readonly AchievementConfig _config;
        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly ResourceDevelopment _development;
        private readonly NationFacilities _facilities;
        private readonly NationFestival _festival;
        private readonly double[] _values = new double[Enum.GetValues(typeof(AchievementKind)).Length];
        private readonly int[] _reachedCounts = new int[Enum.GetValues(typeof(AchievementKind)).Length];
        private double _lastMoney;

        // 잘못된 기록은 ArgumentException으로 거부한다. 복원한 상태로 이미 채운 목표는 알리지 않고 달성한 것으로 둔다.
        public NationAchievements(
            AchievementConfig config, IEnumerable<AchievementRecord> records, HexWorld world, NationEconomy economy, ResourceDevelopment development,
            NationCapital capital, NationFacilities facilities, NationFestival festival, TerritoryDefense defense, TileEvents events)
        {
            _config = config;
            _world = world;
            _economy = economy;
            _development = development;
            _facilities = facilities;
            _festival = festival;
            _lastMoney = economy.Money;

            foreach (AchievementRecord record in records)
            {
                // NaN도 함께 걸러진다.
                bool isValid = record.Value >= 0d && !double.IsInfinity(record.Value);
                if (!isValid)
                {
                    throw new ArgumentException($"{record.Kind}의 업적 기록이 올바르지 않다: {record.Value}", nameof(records));
                }

                Raise(record.Kind, record.Value);
            }

            Raise(AchievementKind.CapitalLevel, capital.Level);
            Raise(AchievementKind.Population, economy.Population);
            Raise(AchievementKind.HeldMoney, economy.Money);
            Raise(AchievementKind.EarnedMoney, economy.Money);
            Raise(AchievementKind.Income, economy.IncomePerSecond);
            RaiseTerritory();
            RaiseDevelopment();
            RaiseFacilities();
            RaiseMaterials();
            RaiseFestivals();

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            world.TileClaimed += _ => RaiseTerritory();
            world.RingAdded += (_, _) => RaiseTerritory();
            world.TileCaptured += OnTileCaptured;
            economy.TileClicked += () => Add(AchievementKind.Clicks, 1d);
            economy.PopulationChanged += population => Raise(AchievementKind.Population, population);
            economy.IncomeChanged += income => Raise(AchievementKind.Income, income);
            economy.MoneyChanged += OnMoneyChanged;
            economy.Materials.Changed += RaiseMaterials;
            development.TileDeveloped += _ => RaiseDevelopment();
            capital.LevelChanged += level => Raise(AchievementKind.CapitalLevel, level);
            facilities.FacilityPlaced += _ => RaiseFacilities();
            festival.Started += RaiseFestivals;
            defense.Defended += _ => Add(AchievementKind.Defenses, 1d);
            events.TileResolved += OnEventResolved;
        }

        /// <summary>목표 하나를 달성한 직후 업적과 그 목표를 알린다. 한 번에 여러 목표를 넘으면 목표마다 알린다.</summary>
        public event Action<AchievementKind, double> Reached;

        /// <summary>목표가 있는 업적. 보여 줄 순서다.</summary>
        public IEnumerable<AchievementKind> Kinds => _config.Kinds;

        public int GoalCount => _config.GoalCount;

        /// <summary>모든 업적에서 달성한 목표의 수.</summary>
        public int ReachedGoalCount => _reachedCounts.Sum();

        public IReadOnlyList<double> GetGoals(AchievementKind kind)
        {
            return _config.GetGoals(kind);
        }

        /// <summary>지금까지의 최고값 또는 누적값.</summary>
        public double GetValue(AchievementKind kind)
        {
            return _values[(int)kind];
        }

        public int GetReachedCount(AchievementKind kind)
        {
            return _reachedCounts[(int)kind];
        }

        /// <summary>값이 있는 업적의 기록. 나중에 값이 바뀌어도 돌려준 기록은 그대로다.</summary>
        public AchievementRecord[] GetRecords()
        {
            return _values
                .Select((value, index) => new AchievementRecord((AchievementKind)index, value))
                .Where(record => record.Value > 0d)
                .ToArray();
        }

        // 돈과 자원은 프레임마다 바뀌므로 다음 목표하고만 비교한다.
        private void Raise(AchievementKind kind, double value)
        {
            int index = (int)kind;
            if (value <= _values[index])
            {
                return;
            }

            _values[index] = value;
            IReadOnlyList<double> goals = _config.GetGoals(kind);
            while (_reachedCounts[index] < goals.Count && goals[_reachedCounts[index]] <= value)
            {
                double goal = goals[_reachedCounts[index]];
                _reachedCounts[index]++;
                Reached?.Invoke(kind, goal);
            }
        }

        private void Add(AchievementKind kind, double amount)
        {
            Raise(kind, GetValue(kind) + amount);
        }

        private void RaiseTerritory()
        {
            Raise(AchievementKind.Tiles, _world.OwnedTiles.Count);
            Raise(AchievementKind.MapRadius, _world.Radius);
        }

        private void RaiseDevelopment()
        {
            DevelopedTile[] developedTiles = _development.GetDevelopedTiles();
            Raise(AchievementKind.DevelopedTiles, developedTiles.Length);
            Raise(AchievementKind.MaxedTiles, developedTiles.Count(tile => tile.Level >= _development.GetMaxLevel(tile.Coord)));
        }

        private void RaiseFacilities()
        {
            IReadOnlyList<PlacedFacility> placed = _facilities.GetPlacedFacilities();
            FacilityKind[] kinds = placed.Select(facility => facility.Kind).Distinct().ToArray();
            Raise(AchievementKind.Facilities, placed.Count);
            Raise(AchievementKind.FacilityKinds, kinds.Length);
            Raise(AchievementKind.SpecialFacilities, kinds.Count(kind => _facilities.GetStats(kind).IsSpecial));
            foreach (FacilityKind facilityKind in kinds)
            {
                if (s_kindByFacility.TryGetValue(facilityKind, out AchievementKind kind))
                {
                    Raise(kind, placed.Count(facility => facility.Kind == facilityKind));
                }
            }
        }

        private void RaiseMaterials()
        {
            foreach (KeyValuePair<MaterialKind, AchievementKind> pair in s_kindByMaterial)
            {
                Raise(pair.Value, _economy.Materials.GetAmount(pair.Key));
            }
        }

        private void RaiseFestivals()
        {
            Raise(AchievementKind.Festivals, _festival.HeldCount);
        }

        // 쓴 돈은 빼지 않고 늘어난 만큼만 더한다. 시설을 팔아 돌려받은 돈도 번 돈으로 센다.
        private void OnMoneyChanged(double money)
        {
            double earned = money - _lastMoney;
            _lastMoney = money;
            if (earned > 0d)
            {
                Add(AchievementKind.EarnedMoney, earned);
            }

            Raise(AchievementKind.HeldMoney, money);
        }

        private void OnTileCaptured(HexCoord coord, int previousOwner)
        {
            Add(previousOwner == HexWorld.Rebels ? AchievementKind.RetakenRebelTiles : AchievementKind.CapturedTiles, 1d);
        }

        private void OnEventResolved(TileEventKind kind)
        {
            AchievementKind achievement = kind switch
            {
                TileEventKind.Storm => AchievementKind.StormRepairs,
                TileEventKind.Rebellion => AchievementKind.Rebellions,
                _ => AchievementKind.Supplies,
            };
            Add(achievement, 1d);
        }
    }
}
