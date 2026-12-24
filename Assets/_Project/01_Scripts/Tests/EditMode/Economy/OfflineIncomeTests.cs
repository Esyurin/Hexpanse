using System;
using System.Collections.Generic;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Economy
{
    public sealed class OfflineIncomeTests
    {
        private const double HourSeconds = 3600d;

        // VS-001 S-02 / AC-001, AC-003, EC-006
        [TestCase(0d, 0d)]
        [TestCase(-5d, 0d)]
        [TestCase(HourSeconds, 36000d)]
        [TestCase(8d * HourSeconds, 288000d)]
        [TestCase(10d * HourSeconds, 288000d)]
        public void Money_IsCappedElapsedIncome(double elapsedSeconds, double expected)
        {
            Assert.That(new OfflineIncome(new OfflineIncomeConfig(8d, 1d), elapsedSeconds, 10d).Money, Is.EqualTo(expected));
            Assert.That(new OfflineIncome(new OfflineIncomeConfig(8d, 0.5d), elapsedSeconds, 10d).Money, Is.EqualTo(expected / 2d));
        }

        // VS-001 S-03
        [TestCase(0d, 1d)]
        [TestCase(8d, 0d)]
        public void Money_WithZeroConfig_IsZero(double maxHours, double efficiency)
        {
            var config = new OfflineIncomeConfig(maxHours, efficiency);

            Assert.That(new OfflineIncome(config, HourSeconds, 10d).Money, Is.Zero);
        }

        // VS-001 S-03
        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void NewConfig_RejectsInvalidAmount(double amount)
        {
            Assert.That(Assert.Throws<ArgumentException>(() => new OfflineIncomeConfig(amount, 1d)).ParamName, Is.EqualTo("maxHours"));
            Assert.That(Assert.Throws<ArgumentException>(() => new OfflineIncomeConfig(8d, amount)).ParamName, Is.EqualTo("efficiency"));
        }

        // VS-001 S-04 / AC-002. 자원은 링 2에만 있고, 시장과 광산이 개발한 나무 (1, 1)에 이웃한다.
        [Test]
        public void Earn_WithRestoredNation_AddsOnlyMoney()
        {
            HexCoord[] owned = { HexCoord.Zero, new(1, 0), new(0, 1), new(-1, 1), new(-1, 0), new(1, 1) };
            var map = new MapConfig(4, new[] { new ResourceSpawnRule(2, 2, ResourceTier.Tier1, 1d, 0) });
            HexWorld world = HexWorld.Restore(7, 4, owned, map);
            var economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 100d, 50d);
            var development = new ResourceDevelopment(world, economy, TestDevelopmentConfigs.Default(), new[] { new DevelopedTile(new HexCoord(1, 1), 2) });
            _ = new NationFacilities(world, economy, development, TestCapitals.CreateFullyUnlocked(economy), TestFacilityConfigs.Default(), new[]
            {
                new PlacedFacility(new HexCoord(-1, 1), FacilityKind.Farm),
                new PlacedFacility(new HexCoord(-1, 0), FacilityKind.Temple),
                new PlacedFacility(new HexCoord(1, 0), FacilityKind.Market),
                new PlacedFacility(new HexCoord(0, 1), FacilityKind.Mine),
            });
            double income = economy.IncomePerSecond;
            var moneyNotices = new List<double>();
            int populationNotices = 0;
            economy.MoneyChanged += moneyNotices.Add;
            economy.PopulationChanged += _ => populationNotices++;

            economy.Earn(new OfflineIncome(new OfflineIncomeConfig(8d, 1d), HourSeconds, income).Money);

            // (인구 2 + 나무 3 + 광산 1.5) × 시장 1.3
            Assert.That(income, Is.EqualTo(8.45d).Within(1e-9));
            Assert.That(economy.Money, Is.EqualTo(50d + (income * HourSeconds)).Within(1e-6));
            Assert.That(moneyNotices, Is.EqualTo(new[] { economy.Money }));
            Assert.That(populationNotices, Is.Zero);
            Assert.That(economy.Population, Is.EqualTo(100d));
            Assert.That(economy.IncomePerSecond, Is.EqualTo(income));
            Assert.That(world.OwnedTiles, Has.Count.EqualTo(owned.Length));
        }

        // VS-002 S-02 / AC-006
        [TestCase(59d, 10d, false)]
        [TestCase(60d, 10d, true)]
        [TestCase(60d, 0.02d, true)]
        [TestCase(60d, 0.01d, false)]
        [TestCase(HourSeconds, 0d, false)]
        [TestCase(-60d, 10d, false)]
        public void ShouldAnnounce_NeedsMinuteAndMoney(double elapsedSeconds, double incomePerSecond, bool expected)
        {
            Assert.That(new OfflineIncome(new OfflineIncomeConfig(8d, 1d), elapsedSeconds, incomePerSecond).ShouldAnnounce, Is.EqualTo(expected));
        }

        // VS-002 S-03 / AC-007
        [TestCase(8d * HourSeconds, false)]
        [TestCase((8d * HourSeconds) + 1d, true)]
        public void IsCapped_OnlyBeyondMaxHours_KeepsRealElapsed(double elapsedSeconds, bool expected)
        {
            var income = new OfflineIncome(new OfflineIncomeConfig(8d, 1d), elapsedSeconds, 10d);

            Assert.That(income.IsCapped, Is.EqualTo(expected));
            Assert.That(income.ElapsedSeconds, Is.EqualTo(elapsedSeconds));
        }
    }
}
