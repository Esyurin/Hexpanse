using System;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Events;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Events
{
    public sealed class TileEventsTests
    {
        private static readonly HexCoord s_east = new(1, 0);
        private static readonly HexCoord s_southEast = new(0, 1);
        private static readonly HexCoord s_west = new(-1, 0);

        private HexWorld _world;
        private NationEconomy _economy;
        private NationFacilities _facilities;
        private TileEvents _events;
        private double _roll;

        // 간격 60초, 지속 30초, 20초치 보상(최소 20), 태풍 35%, 시설 2개. 후보 중 첫 타일을 고른다.
        private void Start(params PlacedFacility[] facilities)
        {
            HexWorld world = HexWorld.CreateNew(1, new MapConfig(4, Array.Empty<ResourceSpawnRule>()));
            foreach (PlacedFacility facility in facilities)
            {
                Assert.That(world.TryClaim(facility.Coord), Is.True);
            }

            StartWith(world, facilities);
        }

        private void StartWith(HexWorld world, params PlacedFacility[] facilities)
        {
            _world = world;
            _economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 1000d, 0d);
            var development = new ResourceDevelopment(world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _facilities = new NationFacilities(world, _economy, development, TestCapitals.CreateFullyUnlocked(_economy), TestFacilityConfigs.Default(), facilities);
            _events = new TileEvents(world, _economy, _facilities, new TileEventConfig(60d, 30d, 20d, 20d, 0.35d, 2), _ => 0, () => _roll);
            _roll = 0.9d;
        }

        [Test]
        public void Advance_AfterInterval_BeginsSupplyAndExpires()
        {
            Start(new PlacedFacility(s_east, FacilityKind.Farm));
            int changedCount = 0;
            _events.Changed += () => changedCount++;

            _events.Advance(59d);
            Assert.That(_events.ActiveKind, Is.Null);
            _events.Advance(1d);

            Assert.That(_events.ActiveKind, Is.EqualTo(TileEventKind.Supply));
            Assert.That(_events.Tiles, Is.EqualTo(new[] { s_east }));
            _events.Advance(29d);
            Assert.That(_events.RemainingSeconds, Is.EqualTo(1d).Within(1e-9d));

            // 놓쳐도 잃는 것이 없다.
            _events.Advance(1d);
            Assert.That(_events.ActiveKind, Is.Null);
            Assert.That(_events.Tiles, Is.Empty);
            Assert.That(_economy.Money, Is.Zero);
            Assert.That(changedCount, Is.EqualTo(2));
        }

        [Test]
        public void Advance_WithOnlyCapital_WaitsAgain()
        {
            StartWith(HexWorld.CreateNew(1, TestFacilityConfigs.BlankMap()));

            _events.Advance(60d);

            Assert.That(_events.ActiveKind, Is.Null);
        }

        // 농장은 밀, 광산은 철, 신전은 돈을 준다. 생산이 적으면 최소량 20을 준다.
        [TestCase(FacilityKind.Farm, MaterialKind.Wheat, 20d)]
        [TestCase(FacilityKind.Mine, MaterialKind.Iron, 20d)]
        [TestCase(FacilityKind.Temple, null, 400d)]
        public void TryResolve_Supply_GivesWhatTheTileProduces(FacilityKind kind, MaterialKind? expectedMaterial, double expectedAmount)
        {
            Start(new PlacedFacility(s_east, kind));
            _events.Advance(60d);

            Assert.That(_events.TryResolve(s_west, out _), Is.False);
            Assert.That(_events.TryResolve(s_east, out TileEventReward reward), Is.True);

            Assert.That(reward.Material, Is.EqualTo(expectedMaterial));
            Assert.That(reward.Amount, Is.EqualTo(expectedAmount));
            double earned = expectedMaterial is MaterialKind material ? _economy.Materials.GetAmount(material) : _economy.Money;
            Assert.That(earned, Is.EqualTo(expectedAmount));
            Assert.That(_events.ActiveKind, Is.Null);
            Assert.That(_events.TryResolve(s_east, out _), Is.False);
        }

        // 빈 타일이면 지형에 맞는 자원을 준다. 먼저 해금되는 시설의 자원이라 강은 밀, 산은 석재이고 평지는 돈이다.
        [TestCase(1d, 0.5d, MaterialKind.Wheat)]
        [TestCase(0d, 0d, MaterialKind.Stone)]
        [TestCase(1d, 0d, null)]
        public void TryResolve_SupplyOnEmptyTile_FollowsTerrain(double mountainThreshold, double riverHalfWidth, MaterialKind? expected)
        {
            HexWorld world = HexWorld.CreateNew(
                1, new MapConfig(4, Array.Empty<ResourceSpawnRule>(), new TerrainConfig(mountainThreshold, riverHalfWidth)));
            Assert.That(world.TryClaim(s_east), Is.True);
            StartWith(world);
            _events.Advance(60d);

            Assert.That(_events.TryResolve(s_east, out TileEventReward reward), Is.True);

            Assert.That(reward.Material, Is.EqualTo(expected));
        }

        [Test]
        public void Storm_SuspendsFacilitiesUntilEachIsClicked()
        {
            Start(new PlacedFacility(s_east, FacilityKind.Farm), new PlacedFacility(s_west, FacilityKind.Farm), new PlacedFacility(s_southEast, FacilityKind.Mine));
            _roll = 0.1d;

            _events.Advance(60d);

            Assert.That(_events.ActiveKind, Is.EqualTo(TileEventKind.Storm));
            Assert.That(_events.Tiles, Is.EquivalentTo(new[] { s_east, s_west }));
            Assert.That(_economy.Materials.GetOutputPerSecond(MaterialKind.Wheat), Is.Zero);
            Assert.That(_economy.Materials.GetOutputPerSecond(MaterialKind.Iron), Is.EqualTo(1d));

            Assert.That(_events.TryResolve(s_east, out TileEventReward reward), Is.True);
            Assert.That(reward.Amount, Is.Zero);
            Assert.That(_facilities.IsSuspended(s_east), Is.False);
            Assert.That(_facilities.IsSuspended(s_west), Is.True);
            Assert.That(_economy.Materials.GetOutputPerSecond(MaterialKind.Wheat), Is.EqualTo(1d));

            Assert.That(_events.TryResolve(s_west, out _), Is.True);
            Assert.That(_events.ActiveKind, Is.Null);
            Assert.That(_economy.Materials.GetOutputPerSecond(MaterialKind.Wheat), Is.EqualTo(2d));
        }

        [Test]
        public void Storm_AfterDuration_RestoresEveryFacility()
        {
            Start(new PlacedFacility(s_east, FacilityKind.Farm));
            _roll = 0.1d;
            _events.Advance(60d);
            Assert.That(_facilities.IsSuspended(s_east), Is.True);

            _events.Advance(30d);

            Assert.That(_facilities.IsSuspended(s_east), Is.False);
            Assert.That(_facilities.GetPlacedFacilities().Length, Is.EqualTo(1));
            Assert.That(_economy.Materials.GetOutputPerSecond(MaterialKind.Wheat), Is.EqualTo(1d));
        }

        // 시설이 없으면 태풍 차례에도 보급이 온다.
        [Test]
        public void Advance_WithoutFacility_NeverBeginsStorm()
        {
            HexWorld world = HexWorld.CreateNew(1, TestFacilityConfigs.BlankMap());
            Assert.That(world.TryClaim(s_east), Is.True);
            StartWith(world);
            _roll = 0d;

            _events.Advance(60d);

            Assert.That(_events.ActiveKind, Is.EqualTo(TileEventKind.Supply));
        }

        [TestCase(0d, 30d, 20d, 20d, 0.3d, 3, "intervalSeconds")]
        [TestCase(double.NaN, 30d, 20d, 20d, 0.3d, 3, "intervalSeconds")]
        [TestCase(60d, 0d, 20d, 20d, 0.3d, 3, "durationSeconds")]
        [TestCase(60d, 30d, -1d, 20d, 0.3d, 3, "rewardSeconds")]
        [TestCase(60d, 30d, 20d, double.PositiveInfinity, 0.3d, 3, "rewardMinimum")]
        [TestCase(60d, 30d, 20d, 20d, 1.1d, 3, "stormChance")]
        [TestCase(60d, 30d, 20d, 20d, 0.3d, 0, "stormFacilityCount")]
        public void NewConfig_WithInvalidValue_Throws(
            double interval, double duration, double rewardSeconds, double rewardMinimum, double stormChance, int stormFacilityCount, string paramName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new TileEventConfig(
                interval, duration, rewardSeconds, rewardMinimum, stormChance, stormFacilityCount));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }

        [Test]
        public void Format_ShowsNoticeAndResult()
        {
            Assert.That(TileEventFormat.FormatNotice(TileEventKind.Supply, 1, 12.1d), Is.EqualTo("보급품 도착, 13초 남음"));
            Assert.That(TileEventFormat.FormatNotice(TileEventKind.Storm, 3, 30d), Is.EqualTo("태풍으로 시설 3개 멈춤, 30초 남음"));
            Assert.That(TileEventFormat.FormatResult(new TileEventReward(MaterialKind.Iron, 1234d)), Is.EqualTo("철 +1.2K"));
            Assert.That(TileEventFormat.FormatResult(new TileEventReward(null, 20d)), Is.EqualTo("돈 +20"));
            Assert.That(TileEventFormat.FormatResult(default), Is.EqualTo("복구"));
        }

        [Test]
        public void Storm_WhenEveryStoppedFacilityIsGone_Ends()
        {
            Start(new PlacedFacility(s_east, FacilityKind.Farm), new PlacedFacility(s_southEast, FacilityKind.Farm));
            _roll = 0d;
            _events.Advance(60d);
            Assert.That(_events.Tiles, Is.EquivalentTo(new[] { s_east, s_southEast }));

            Assert.That(_facilities.TrySell(s_east), Is.True);
            Assert.That(_events.Tiles, Is.EqualTo(new[] { s_southEast }));
            Assert.That(_facilities.IsSuspended(s_southEast), Is.True);

            Assert.That(_world.TryLose(s_southEast, 0), Is.True);
            Assert.That(_events.ActiveKind, Is.Null);
        }

        [Test]
        public void Supply_OnLostTile_Ends()
        {
            Start(new PlacedFacility(s_east, FacilityKind.Farm));
            _events.Advance(60d);
            Assert.That(_events.ActiveKind, Is.EqualTo(TileEventKind.Supply));

            Assert.That(_world.TryLose(s_east, 0), Is.True);

            Assert.That(_events.ActiveKind, Is.Null);
        }
    }
}
