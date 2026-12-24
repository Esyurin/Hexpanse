using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Achievements;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Festivals;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using Hexpanse.Tests.EditMode.Facilities;
using Hexpanse.Tests.EditMode.Festivals;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Achievements
{
    public sealed class NationAchievementsTests
    {
        private static readonly HexCoord s_east = new(1, 0);
        private static readonly HexCoord s_farEast = new(2, 0);
        private static readonly HexCoord s_west = new(-1, 0);

        private readonly List<(AchievementKind Kind, double Goal)> _reached = new();
        private HexWorld _world;
        private NationEconomy _economy;
        private ResourceDevelopment _development;
        private NationCapital _capital;
        private NationFacilities _facilities;
        private NationFestival _festival;
        private TerritoryInfluence _influence;
        private TerritoryDefense _defense;
        private TileEvents _events;
        private NationAchievements _achievements;
        private double _roll;

        private static KeyValuePair<AchievementKind, double[]> Goals(AchievementKind kind, params double[] goals)
        {
            return new KeyValuePair<AchievementKind, double[]>(kind, goals);
        }

        // 사건은 1초마다 생기고, 클릭 한 번이면 타일을 지킨다.
        private void Start(HexWorld world, AchievementRecord[] records, double money, params KeyValuePair<AchievementKind, double[]>[] goals)
        {
            _world = world;
            _economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 0d, money, TestMaterials.Plenty());
            _development = new ResourceDevelopment(world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _capital = TestCapitals.CreateFullyUnlocked(_economy);
            _facilities = new NationFacilities(world, _economy, _development, _capital, TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            _festival = new NationFestival(_economy, _capital, TestFestivals.DefaultConfig(), default);
            _influence = new TerritoryInfluence(
                world, new InfluenceConfig(60d, 2d, 1d, 0d, 0d, 0d, 1d, 1d, 0.25d, 0.5d), _facilities, _capital, Array.Empty<TileInfluence>());
            _defense = new TerritoryDefense(world, _influence, _economy.Materials, new DefenseConfig(1, 300d, new[] { new MaterialAmount(MaterialKind.Wood, 1d) }));
            _events = new TileEvents(
                world, _economy, _facilities, new TileEventConfig(1d, 30d, 20d, 20d, 0.35d, 2, new RebellionConfig(0.15d, 2, 60d)), _ => 0, () => _roll);
            _achievements = new NationAchievements(
                new AchievementConfig(goals), records, world, _economy, _development, _capital, _facilities, _festival, _defense, _events);
            _reached.Clear();
            _achievements.Reached += (kind, goal) => _reached.Add((kind, goal));
        }

        private void Start(params KeyValuePair<AchievementKind, double[]>[] goals)
        {
            Start(HexWorld.Restore(12345, 4, new[] { HexCoord.Zero, s_east }, TestFacilityConfigs.BlankMap()), Array.Empty<AchievementRecord>(), 0d, goals);
        }

        [Test]
        public void Reached_CrossingGoals_RaisedOncePerGoalInOrder()
        {
            Start(Goals(AchievementKind.HeldMoney, 10d, 20d, 100d));

            _economy.Earn(25d);
            _economy.Earn(1d);

            Assert.That(_reached, Is.EqualTo(new[] { (AchievementKind.HeldMoney, 10d), (AchievementKind.HeldMoney, 20d) }));
            Assert.That((_achievements.GetReachedCount(AchievementKind.HeldMoney), _achievements.ReachedGoalCount, _achievements.GoalCount), Is.EqualTo((2, 2, 3)));
        }

        [Test]
        public void Reached_ValueDropsAndReturns_NotRaisedAgain()
        {
            Start(Goals(AchievementKind.Tiles, 3d));

            _world.TryClaim(s_farEast);
            Assert.That(_world.TryLose(s_farEast, 0), Is.True);
            Assert.That(_achievements.GetReachedCount(AchievementKind.Tiles), Is.EqualTo(1));
            Assert.That(_world.TryCapture(s_farEast), Is.True);

            Assert.That(_reached, Is.EqualTo(new[] { (AchievementKind.Tiles, 3d) }));
        }

        [Test]
        public void Constructor_StateAlreadyPastGoal_CountsItWithoutRaising()
        {
            Start(Goals(AchievementKind.Tiles, 1d, 2d, 3d), Goals(AchievementKind.CapitalLevel, 2d));

            Assert.That(_achievements.GetReachedCount(AchievementKind.Tiles), Is.EqualTo(2));
            Assert.That(_achievements.GetReachedCount(AchievementKind.CapitalLevel), Is.EqualTo(1));
            Assert.That(_reached, Is.Empty);
        }

        [Test]
        public void Constructor_WithRecords_ContinuesFromSavedValue()
        {
            Start(
                HexWorld.Restore(12345, 4, new[] { HexCoord.Zero }, TestFacilityConfigs.BlankMap()),
                new[] { new AchievementRecord(AchievementKind.Clicks, 9d), new AchievementRecord(AchievementKind.Tiles, 50d) }, 0d,
                Goals(AchievementKind.Clicks, 5d, 10d), Goals(AchievementKind.Tiles, 25d));

            Assert.That(_economy.TryClickTile(HexCoord.Zero), Is.True);

            Assert.That(_achievements.GetValue(AchievementKind.Clicks), Is.EqualTo(10d));
            Assert.That(_achievements.GetReachedCount(AchievementKind.Tiles), Is.EqualTo(1));
            Assert.That(_reached, Is.EqualTo(new[] { (AchievementKind.Clicks, 10d) }));
        }

        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Constructor_InvalidRecord_Throws(double value)
        {
            Assert.Throws<ArgumentException>(() => Start(
                HexWorld.CreateNew(1, TestFacilityConfigs.BlankMap()), new[] { new AchievementRecord(AchievementKind.Clicks, value) }, 0d));
        }

        // 시작할 때 가진 50도 번 돈으로 본다. 쓴 돈은 빠지지 않는다.
        [Test]
        public void EarnedMoney_AfterSpending_KeepsTotal()
        {
            Start(HexWorld.CreateNew(1, TestFacilityConfigs.BlankMap()), Array.Empty<AchievementRecord>(), 50d);

            _economy.Earn(100d);
            Assert.That(_economy.TrySpend(120d), Is.True);
            _economy.Earn(10d);

            Assert.That(_achievements.GetValue(AchievementKind.EarnedMoney), Is.EqualTo(160d));
            Assert.That(_achievements.GetValue(AchievementKind.HeldMoney), Is.EqualTo(150d));
        }

        [Test]
        public void Clicks_NotOwnedTile_NotCounted()
        {
            Start();

            Assert.That(_economy.TryClickTile(s_farEast), Is.False);
            Assert.That(_economy.TryClickTile(s_east), Is.True);

            Assert.That(_achievements.GetValue(AchievementKind.Clicks), Is.EqualTo(1d));
            Assert.That(_achievements.GetValue(AchievementKind.Population), Is.EqualTo(_economy.Population));
            Assert.That(_achievements.GetValue(AchievementKind.Income), Is.EqualTo(_economy.IncomePerSecond));
        }

        [Test]
        public void CapturedTiles_ByPreviousOwner_CountedSeparately()
        {
            Start();
            Assert.That(_world.TryAddRival(new HexCoord(4, 0), new[] { s_farEast }), Is.True);
            _world.AddRebelTiles(new[] { s_west });

            Assert.That(_world.TryCapture(s_farEast), Is.True);
            Assert.That(_world.TryCapture(s_west), Is.True);
            Assert.That(_world.TryClaim(new HexCoord(0, 1)), Is.True);

            Assert.That(_achievements.GetValue(AchievementKind.CapturedTiles), Is.EqualTo(1d));
            Assert.That(_achievements.GetValue(AchievementKind.RetakenRebelTiles), Is.EqualTo(1d));
            Assert.That(_achievements.GetValue(AchievementKind.Tiles), Is.EqualTo(5d));
        }

        [Test]
        public void MapRadius_AfterRingAdded_Raised()
        {
            Start(Goals(AchievementKind.MapRadius, 5d));

            _world.TryClaim(s_farEast);
            _world.TryClaim(new HexCoord(3, 0));

            Assert.That(_reached, Is.EqualTo(new[] { (AchievementKind.MapRadius, 5d) }));
        }

        [Test]
        public void Defenses_AfterDefending_Counted()
        {
            HexWorld world = HexWorld.Restore(12345, 4, new[] { HexCoord.Zero, s_east }, TestFacilityConfigs.BlankMap());
            Assert.That(world.TryAddRival(new HexCoord(9, 0), s_east.Neighbors().Where(coord => coord != HexCoord.Zero)), Is.True);
            Start(world, Array.Empty<AchievementRecord>(), 0d);

            _influence.Advance(1d);
            Assert.That(_defense.TryClick(s_east), Is.True);

            Assert.That(_achievements.GetValue(AchievementKind.Defenses), Is.EqualTo(1d));
        }

        [Test]
        public void Facilities_AfterPlacing_CountsTotalKindAndSpecial()
        {
            Start(HexWorld.Restore(12345, 4, new[] { HexCoord.Zero, s_east, s_farEast, s_west }, TestFacilityConfigs.BlankMap()), Array.Empty<AchievementRecord>(), 1e9d);

            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_east), Is.True);
            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_farEast), Is.True);
            Assert.That(_facilities.TryPlace(FacilityKind.Fortress, s_west), Is.True);
            Assert.That(_facilities.TrySell(s_east), Is.True);

            Assert.That(_achievements.GetValue(AchievementKind.Facilities), Is.EqualTo(3d));
            Assert.That(_achievements.GetValue(AchievementKind.FacilityKinds), Is.EqualTo(2d));
            Assert.That(_achievements.GetValue(AchievementKind.SpecialFacilities), Is.EqualTo(1d));
            Assert.That(_achievements.GetValue(AchievementKind.Farms), Is.EqualTo(2d));
        }

        [Test]
        public void DevelopedTiles_AfterDeveloping_CountsMaxedTilesSeparately()
        {
            Start(HexWorld.Restore(77, 4, new[] { HexCoord.Zero, s_east, s_farEast }, TestDevelopmentConfigs.TierByRing()), Array.Empty<AchievementRecord>(), 1e9d);

            while (_development.TryDevelop(s_east))
            {
            }

            Assert.That(_development.TryDevelop(s_farEast), Is.True);

            Assert.That(_achievements.GetValue(AchievementKind.DevelopedTiles), Is.EqualTo(2d));
            Assert.That(_achievements.GetValue(AchievementKind.MaxedTiles), Is.EqualTo(1d));
        }

        [Test]
        public void Materials_AfterEarning_KeepsHighestAmount()
        {
            Start();
            double fish = _economy.Materials.GetAmount(MaterialKind.Fish);

            _economy.Materials.Earn(MaterialKind.Fish, 5d);
            Assert.That(_festival.TryStart(), Is.True);

            Assert.That(_achievements.GetValue(AchievementKind.Fish), Is.EqualTo(fish + 5d));
            Assert.That(_achievements.GetValue(AchievementKind.Festivals), Is.EqualTo(1d));
        }

        // 확률은 태풍 35%, 반란 15%, 나머지 보급이다.
        [TestCase(0.9d, AchievementKind.Supplies)]
        [TestCase(0.1d, AchievementKind.StormRepairs)]
        [TestCase(0.4d, AchievementKind.Rebellions)]
        public void TileEvents_AfterResolving_CountsByKind(double roll, AchievementKind expected)
        {
            Start(HexWorld.Restore(12345, 4, new[] { HexCoord.Zero, s_east }, TestFacilityConfigs.BlankMap()), Array.Empty<AchievementRecord>(), 1e9d);
            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_east), Is.True);
            _roll = roll;

            _events.Advance(1d);
            Assert.That(_events.TryResolve(s_east, out _), Is.True);

            AchievementKind[] kinds = { AchievementKind.Supplies, AchievementKind.StormRepairs, AchievementKind.Rebellions };
            Assert.That(kinds.Where(kind => _achievements.GetValue(kind) > 0d), Is.EqualTo(new[] { expected }));
        }

        [Test]
        public void TileEvents_Expired_NotCounted()
        {
            Start();
            _roll = 0.4d;

            _events.Advance(1d);
            _events.Advance(30d);

            Assert.That(_achievements.GetValue(AchievementKind.Rebellions), Is.Zero);
        }

        [Test]
        public void GetRecords_AfterPlaying_HasOnlyKindsWithValue()
        {
            Start();
            _economy.TryClickTile(HexCoord.Zero);

            AchievementRecord[] records = _achievements.GetRecords();

            Assert.That(records.Single(record => record.Kind == AchievementKind.Clicks).Value, Is.EqualTo(1d));
            Assert.That(records.Any(record => record.Kind == AchievementKind.Defenses), Is.False);
        }

        [TestCase(0d)]
        [TestCase(-1d, 5d)]
        [TestCase(5d, 5d)]
        [TestCase(5d, double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Config_NotPositiveOrNotIncreasing_Throws(params double[] goals)
        {
            Assert.Throws<ArgumentException>(() => new AchievementConfig(new[] { Goals(AchievementKind.Tiles, goals) }));
        }

        [Test]
        public void Config_WithoutGoals_LeavesKindOut()
        {
            var config = new AchievementConfig(new[] { Goals(AchievementKind.Income, 10d), Goals(AchievementKind.Tiles, 10d, 25d), Goals(AchievementKind.Clicks) });

            Assert.That(config.Kinds, Is.EqualTo(new[] { AchievementKind.Tiles, AchievementKind.Income }));
            Assert.That(config.GoalCount, Is.EqualTo(3));
            Assert.That(config.GetGoals(AchievementKind.Clicks), Is.Empty);
        }
    }
}
