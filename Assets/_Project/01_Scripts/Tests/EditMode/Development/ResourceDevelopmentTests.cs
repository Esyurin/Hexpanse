using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Development
{
    public sealed class ResourceDevelopmentTests
    {
        private const int Seed = 12345;

        private static readonly HexCoord s_wood = new(1, 0);
        private static readonly HexCoord s_stone = new(2, 0);
        private static readonly HexCoord s_gold = new(3, 0);

        private HexWorld _world;
        private NationEconomy _economy;
        private ResourceDevelopment _development;

        private void Start(double population, double money, DevelopmentConfig config = null, params HexCoord[] claimed)
        {
            _world = HexWorld.CreateNew(Seed, TestDevelopmentConfigs.TierByRing());
            foreach (HexCoord coord in claimed)
            {
                Assert.That(_world.TryClaim(coord), Is.True);
            }

            _economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), population, money);
            _development = new ResourceDevelopment(_world, _economy, config ?? TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
        }

        // VS-001 S-03 / AC-001, EC-001
        [TestCase(80d, true, 1, 0d)]
        [TestCase(79.9d, false, 0, 79.9d)]
        public void TryDevelop_NeedsFullCost(double money, bool expected, int expectedLevel, double expectedMoney)
        {
            Start(0d, money, null, s_wood);

            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(0));
            Assert.That(_development.TryDevelop(s_wood), Is.EqualTo(expected));
            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(expectedLevel));
            Assert.That(_economy.Money, Is.EqualTo(expectedMoney));
        }

        // VS-001 S-04 / AC-002
        [TestCase(1, new[] { 1600d, 1280d, 0d }, new[] { 1d, 3d, 9d })]
        [TestCase(2, new[] { 6400d, 5120d, 0d }, new[] { 4d, 12d, 36d })]
        [TestCase(3, new[] { 24000d, 19200d, 0d }, new[] { 15d, 45d, 135d })]
        public void TryDevelop_ThroughEveryLevel_FollowsTable(int q, double[] expectedMoney, double[] expectedIncome)
        {
            var coord = new HexCoord(q, 0);
            double totalCost = TestDevelopmentConfigs.DefaultLevels().Where(row => (int)row.Tier == q).Sum(row => row.Cost);
            Start(0d, totalCost, null, new[] { s_wood, s_stone, s_gold }.Take(q).ToArray());

            for (int i = 0; i < 3; i++)
            {
                Assert.That(_development.TryDevelop(coord), Is.True);
                Assert.That(_development.GetLevel(coord), Is.EqualTo(i + 1));
                Assert.That(_economy.Money, Is.EqualTo(expectedMoney[i]));
                Assert.That(_economy.ResourceIncomePerSecond, Is.EqualTo(expectedIncome[i]));
            }

            Assert.That(_development.TryDevelop(coord), Is.False);
            Assert.That(_economy.ResourceIncomePerSecond, Is.EqualTo(expectedIncome[2]));
        }

        // VS-001 S-04 / FR-003
        [Test]
        public void TryDevelop_AtMaxLevelWithMoney_ChangesNothing()
        {
            Start(0d, 100000d, null, s_wood);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(_development.TryDevelop(s_wood), Is.True);
            }

            Assert.That(_development.TryDevelop(s_wood), Is.False);
            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(3));
            Assert.That(_economy.Money, Is.EqualTo(98320d));
        }

        // VS-001 S-05 / AC-003
        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(9, 0)]
        public void TryDevelop_OnCapitalUnownedOrOutsideTile_ChangesNothing(int q, int r)
        {
            Start(0d, 100000d);

            AssertNotDevelopable(new HexCoord(q, r));
        }

        // VS-001 S-05 / AC-003
        [Test]
        public void TryDevelop_OnOwnedEmptyTile_ChangesNothing()
        {
            _world = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            HexCoord empty = _world.GetExpandableTiles().First(coord => _world.TryGetTile(coord, out ResourceTier tier) && tier == ResourceTier.None);
            Assert.That(_world.TryClaim(empty), Is.True);
            _economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), 0d, 100000d);
            _development = new ResourceDevelopment(_world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());

            AssertNotDevelopable(empty);
        }

        // VS-001 S-06 / AC-004, EC-005
        [TestCase(100d, 15d)]
        [TestCase(0d, 13d)]
        public void Income_AddsPopulationAndDevelopedTiles(double population, double expectedIncome)
        {
            Start(population, 80d + 320d + 1280d, null, s_wood, s_stone);
            Assert.That(_development.TryDevelop(s_wood), Is.True);
            Assert.That(_development.TryDevelop(s_stone), Is.True);
            Assert.That(_development.TryDevelop(s_stone), Is.True);

            Assert.That(_economy.IncomePerSecond, Is.EqualTo(expectedIncome).Within(1e-9));
            Assert.That(_economy.Money, Is.EqualTo(0d));
            _economy.Advance(10d);
            Assert.That(_economy.Money, Is.EqualTo(expectedIncome * 10d).Within(1e-9));
        }

        // VS-001 S-07 / AC-006, EC-004
        [Test]
        public void Advance_AroundDevelop_UsesIncomeOfThatTime()
        {
            Start(100d, 78d, null, s_wood);

            _economy.Advance(1d);
            Assert.That(_development.TryDevelop(s_wood), Is.True);
            Assert.That(_economy.Money, Is.EqualTo(0d));

            _economy.Advance(1d);
            Assert.That(_economy.Money, Is.EqualTo(3d).Within(1e-9));
        }

        // VS-001 S-08 / AC-013, FR-011
        [Test]
        public void Events_FollowSuccessOnly()
        {
            Start(0d, 80d, null, s_wood);
            var notified = new List<string>();
            _economy.PopulationChanged += _ => notified.Add("population");
            _economy.MoneyChanged += _ => notified.Add("money");
            _economy.IncomeChanged += income =>
            {
                Assert.That(income, Is.EqualTo(_economy.IncomePerSecond));
                notified.Add("income");
            };
            _development.TileDeveloped += coord =>
            {
                Assert.That(coord, Is.EqualTo(s_wood));
                Assert.That(_development.GetLevel(coord), Is.EqualTo(1));
                Assert.That(_economy.Money, Is.EqualTo(0d));
                Assert.That(_economy.IncomePerSecond, Is.EqualTo(1d));
                notified.Add("developed");
            };

            _development.TryDevelop(s_wood);
            Assert.That(notified, Is.EqualTo(new[] { "money", "income", "developed" }));

            notified.Clear();
            _development.TryDevelop(s_wood);
            Assert.That(notified, Is.Empty);

            _economy.TryClickTile(HexCoord.Zero);
            Assert.That(notified, Is.EqualTo(new[] { "population", "income" }));
        }

        // VS-001 S-09 / AC-007
        [Test]
        public void TryDevelop_WithChangedTable_FollowsIt()
        {
            var config = new DevelopmentConfig(TestDevelopmentConfigs.DefaultLevels().Where(row => row.Tier != ResourceTier.Tier1)
                .Append(new ResourceLevel(ResourceTier.Tier1, 1, 5d, 7d))
                .Append(new ResourceLevel(ResourceTier.Tier1, 2, 6d, 0.5d)));
            Start(0d, 100d, config, s_wood);

            Assert.That(_development.TryDevelop(s_wood), Is.True);
            Assert.That((_economy.Money, _economy.IncomePerSecond), Is.EqualTo((95d, 7d)));
            Assert.That(_development.TryDevelop(s_wood), Is.True);
            Assert.That((_economy.Money, _economy.IncomePerSecond), Is.EqualTo((89d, 0.5d)));
            Assert.That(_development.TryDevelop(s_wood), Is.False);
        }

        // VS-003 S-02 / AC-011
        [TestCase(319.9d, false)]
        [TestCase(320d, true)]
        public void CanDevelop_FollowsNextCost(double money, bool expected)
        {
            Restore(0d, money, new DevelopedTile(s_wood, 1));

            Assert.That(_development.TryGetNextLevel(s_wood, out ResourceLevel nextLevel), Is.True);
            Assert.That((nextLevel.Level, nextLevel.Cost), Is.EqualTo((2, 320d)));
            Assert.That(_development.GetMaxLevel(s_wood), Is.EqualTo(3));
            Assert.That(_development.CanDevelop(s_wood), Is.EqualTo(expected));
            Assert.That(_development.TryDevelop(s_wood), Is.EqualTo(expected));
        }

        // VS-003 S-02 / AC-011
        [Test]
        public void CanDevelop_WithoutNextLevel_IsFalse()
        {
            Restore(0d, 100000d, new DevelopedTile(s_wood, 3));
            var gold = new HexCoord(3, 0);

            foreach (HexCoord coord in new[] { s_wood, gold, HexCoord.Zero, new HexCoord(9, 0) })
            {
                Assert.That(_development.TryGetNextLevel(coord, out _), Is.False);
                Assert.That(_development.CanDevelop(coord), Is.False);
            }

            Assert.That(_development.GetMaxLevel(HexCoord.Zero), Is.EqualTo(0));
            Assert.That(_development.GetMaxLevel(new HexCoord(9, 0)), Is.EqualTo(0));
        }

        // 나무와 돌을 소유한 게임에 저장된 기록을 넣는다.
        private void Restore(double population, double money, params DevelopedTile[] developedTiles)
        {
            Start(population, money, null, s_wood, s_stone);
            _development = new ResourceDevelopment(_world, _economy, TestDevelopmentConfigs.Default(), developedTiles);
        }

        // VS-002 S-02 / AC-008
        [Test]
        public void Restore_KeepsLevelMoneyAndIncome()
        {
            Restore(100d, 1285d, new DevelopedTile(s_wood, 2), new DevelopedTile(s_stone, 1));

            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(2));
            Assert.That(_development.GetLevel(s_stone), Is.EqualTo(1));
            Assert.That(_economy.Money, Is.EqualTo(1285d));
            Assert.That(_economy.IncomePerSecond, Is.EqualTo(9d));

            Assert.That(_development.TryDevelop(s_wood), Is.True);
            Assert.That(_development.GetLevel(s_wood), Is.EqualTo(3));
            Assert.That(_economy.Money, Is.EqualTo(5d));
        }

        // VS-002 S-03 / AC-009
        [TestCase(1, 0, 0)]
        [TestCase(1, 0, -1)]
        [TestCase(0, 1, 1)]
        [TestCase(9, 0, 1)]
        public void Restore_WithBrokenRecord_Throws(int q, int r, int level)
        {
            Assert.Throws<ArgumentException>(() => Restore(0d, 0d, new DevelopedTile(new HexCoord(q, r), level)));
        }

        // VS-002 S-03 / AC-009. 버리는 기록도 중복이면 거부한다.
        [TestCase(1, 0)]
        [TestCase(0, 0)]
        public void Restore_WithDuplicateRecord_Throws(int q, int r)
        {
            var tile = new DevelopedTile(new HexCoord(q, r), 1);

            Assert.Throws<ArgumentException>(() => Restore(0d, 0d, tile, tile));
        }

        // VS-002 S-04 / AC-009, EC-006
        [Test]
        public void Restore_AfterDesignDataChanged_DropsOrLowersRecord()
        {
            Restore(0d, 0d, new DevelopedTile(HexCoord.Zero, 2), new DevelopedTile(s_wood, 4));

            DevelopedTile restored = _development.GetDevelopedTiles().Single();
            Assert.That((restored.Coord, restored.Level), Is.EqualTo((s_wood, 3)));
            Assert.That(_development.GetLevel(HexCoord.Zero), Is.EqualTo(0));
            Assert.That(_economy.IncomePerSecond, Is.EqualTo(9d));
        }

        private void AssertNotDevelopable(HexCoord coord)
        {
            Assert.That(_development.TryDevelop(coord), Is.False);
            Assert.That(_development.GetLevel(coord), Is.EqualTo(0));
            Assert.That(_economy.Money, Is.EqualTo(100000d));
            Assert.That(_economy.ResourceIncomePerSecond, Is.EqualTo(0d));
        }
    }
}
