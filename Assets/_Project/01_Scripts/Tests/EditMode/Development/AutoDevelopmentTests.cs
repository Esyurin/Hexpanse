using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Development
{
    public sealed class AutoDevelopmentTests
    {
        private static readonly HexCoord s_wood = new(1, 0);
        private static readonly HexCoord s_otherWood = new(0, 1);
        private static readonly HexCoord s_stone = new(2, 0);
        private static readonly HexCoord s_gold = new(3, 0);

        private readonly List<HexCoord> _developed = new();
        private HexWorld _world;
        private NationEconomy _economy;
        private ResourceDevelopment _development;
        private FacilityPlacement _placement;
        private AutoDevelopment _autoDevelopment;
        private bool _isUnlocked;

        [SetUp]
        public void SetUp()
        {
            _isUnlocked = true;
        }

        // 인구가 0이라 돈은 개발한 타일에서만 나온다.
        private void Start(double money, bool isEnabled, params HexCoord[] claimed)
        {
            StartOn(TestDevelopmentConfigs.TierByRing(), money, isEnabled, claimed);
        }

        private void StartOn(MapConfig map, double money, bool isEnabled, params HexCoord[] claimed)
        {
            _developed.Clear();
            _world = HexWorld.CreateNew(12345, map);
            foreach (HexCoord coord in claimed)
            {
                Assert.That(_world.TryClaim(coord), Is.True);
            }

            _economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), 0d, money);
            _development = new ResourceDevelopment(_world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            var facilities = new NationFacilities(
                _world, _economy, _development, TestCapitals.CreateFullyUnlocked(_economy), TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            _placement = new FacilityPlacement(facilities, new FacilitySiteSelector(_world, _development, facilities), _ => 0, () => true, false);
            _autoDevelopment = new AutoDevelopment(_world, _economy, _development, _placement, () => _isUnlocked, isEnabled);
            _development.TileDeveloped += _developed.Add;
        }

        [Test]
        public void MoneyChanged_WhenDisabled_DoesNotDevelop()
        {
            Start(0d, false, s_wood);

            _economy.Earn(1000d);

            Assert.That(_developed, Is.Empty);
            Assert.That(_economy.Money, Is.EqualTo(1000d));
        }

        [Test]
        public void MoneyChanged_WhenLocked_WaitsUntilUnlocked()
        {
            _isUnlocked = false;
            Start(0d, true, s_wood);

            _economy.Earn(80d);
            Assert.That(_developed, Is.Empty);

            _isUnlocked = true;
            _economy.Earn(1d);
            Assert.That(_developed, Is.EqualTo(new[] { s_wood }));
        }

        [TestCase(79.9d, 0, 79.9d)]
        [TestCase(80d, 1, 0d)]
        [TestCase(399d, 1, 319d)]
        [TestCase(400d, 2, 0d)]
        public void MoneyChanged_WhenEnabled_DevelopsAsFarAsMoneyAllows(double earned, int expectedLevel, double expectedMoney)
        {
            Start(0d, true, s_wood);

            _economy.Earn(earned);

            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(expectedLevel));
            Assert.That(_economy.Money, Is.EqualTo(expectedMoney).Within(1e-9d));
        }

        [Test]
        public void DevelopWhileReady_WithSeveralTiles_StartsFromLowestCost()
        {
            Start(80d + 80d + 320d + 320d + 320d + 1200d, true, s_wood, s_otherWood, s_stone, s_gold);

            _autoDevelopment.DevelopWhileReady();

            Assert.That(_developed.Take(2), Is.EquivalentTo(new[] { s_wood, s_otherWood }));
            Assert.That(_developed.Skip(2).Take(3), Is.EquivalentTo(new[] { s_wood, s_otherWood, s_stone }));
            Assert.That(_developed.Skip(5), Is.EqualTo(new[] { s_gold }));
            Assert.That(_economy.Money, Is.EqualTo(0d));
        }

        [Test]
        public void Advance_EarningCost_DevelopsAndRaisesIncome()
        {
            Start(80d, true, s_wood);
            _autoDevelopment.DevelopWhileReady();

            _economy.Advance(319d);
            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(1));

            _economy.Advance(1d);
            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(2));
            Assert.That(_economy.Money, Is.EqualTo(0d));
            Assert.That(_economy.ResourceIncomePerSecond, Is.EqualTo(3d));
        }

        [Test]
        public void MoneyChanged_WithEveryTileAtMaxLevel_KeepsMoney()
        {
            Start(1680d, true, s_wood);
            _autoDevelopment.DevelopWhileReady();
            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(3));

            _economy.Earn(5000d);

            Assert.That(_economy.Money, Is.EqualTo(5000d));
        }

        [Test]
        public void MoneyChanged_AfterClaimingCheaperTile_DevelopsItFirst()
        {
            Start(0d, true, s_wood);
            _economy.Earn(80d);

            Assert.That(_world.TryClaim(s_otherWood), Is.True);
            _economy.Earn(80d);

            Assert.That(_developed, Is.EqualTo(new[] { s_wood, s_otherWood }));
        }

        [Test]
        public void MoneyChanged_AfterLosingTarget_DevelopsRemainingTile()
        {
            Start(0d, true, s_wood, s_stone);
            _economy.Earn(1d);

            Assert.That(_world.TryAddRival(new HexCoord(4, 0), Array.Empty<HexCoord>()), Is.True);
            Assert.That(_world.TryLose(s_wood, 0), Is.True);
            _economy.Earn(319d);

            Assert.That(_developed, Is.EqualTo(new[] { s_stone }));
        }

        [Test]
        public void MoneyChanged_WhilePlacingFacility_KeepsMoneyUntilItEnds()
        {
            // 링 1은 빈 땅이라 농장을 놓을 수 있고, 링 2만 자원이다.
            var map = new MapConfig(4, new[] { new ResourceSpawnRule(2, 2, ResourceTier.Tier1, 1d, 0) });
            StartOn(map, 100d, false, s_wood, s_stone);
            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.True);
            _autoDevelopment.SetEnabled(true);
            _economy.Earn(20d);
            Assert.That(_economy.Money, Is.EqualTo(120d));

            _placement.Cancel();
            _economy.Earn(1d);

            Assert.That(_developed, Is.EqualTo(new[] { s_stone }));
            Assert.That(_economy.Money, Is.EqualTo(41d));
        }

        [Test]
        public void SetEnabled_WithEnoughMoney_NotifiesOnceAndDevelops()
        {
            Start(80d, false, s_wood);
            var notified = new List<bool>();
            _autoDevelopment.EnabledChanged += () => notified.Add(_autoDevelopment.IsEnabled);

            _autoDevelopment.SetEnabled(true);
            _autoDevelopment.SetEnabled(true);
            Assert.That(_developed, Is.EqualTo(new[] { s_wood }));

            _autoDevelopment.SetEnabled(false);
            _economy.Earn(320d);

            Assert.That(notified, Is.EqualTo(new[] { true, false }));
            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(1));
        }
    }
}
