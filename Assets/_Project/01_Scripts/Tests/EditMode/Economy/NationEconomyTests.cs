using System;
using System.Collections.Generic;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Economy
{
    public class NationEconomyTests
    {
        private const int Seed = 12345;

        private static HexWorld CreateWorld()
        {
            return HexWorld.CreateNew(Seed, TestMapConfigs.Default());
        }

        // VS-001 S-03 / AC-001
        [Test]
        public void New_StartsAtZero()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d));

            Assert.That(economy.Population, Is.EqualTo(0d));
            Assert.That(economy.Money, Is.EqualTo(0d));
        }

        // VS-001 S-03 / AC-001
        [Test]
        public void New_KeepsGivenStartAmounts()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), 100d, 50d);

            Assert.That(economy.Population, Is.EqualTo(100d));
            Assert.That(economy.Money, Is.EqualTo(50d));
        }

        // VS-001 S-04 / AC-008, EC-005
        [TestCase(-1d, 0d, "population")]
        [TestCase(double.NaN, 0d, "population")]
        [TestCase(double.PositiveInfinity, 0d, "population")]
        [TestCase(0d, -1d, "money")]
        [TestCase(0d, double.NaN, "money")]
        [TestCase(0d, double.PositiveInfinity, "money")]
        public void New_RejectsInvalidStartAmount(double population, double money, string paramName)
        {
            HexWorld world = CreateWorld();
            var config = new EconomyConfig(1d, 0.02d);

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new NationEconomy(world, config, population, money));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }

        // VS-001 S-05 / AC-002, FR-006
        [Test]
        public void ClickCapital_AddsPopulationAndNotifies()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d));
            var notified = new List<double>();
            economy.PopulationChanged += population =>
            {
                Assert.That(economy.Population, Is.EqualTo(population));
                notified.Add(population);
            };

            for (int i = 0; i < 10; i++)
            {
                Assert.That(economy.TryClickTile(HexCoord.Zero), Is.True);
            }

            Assert.That(economy.Population, Is.EqualTo(10d));
            Assert.That(economy.Money, Is.EqualTo(0d));
            Assert.That(notified, Is.EqualTo(new[] { 1d, 2d, 3d, 4d, 5d, 6d, 7d, 8d, 9d, 10d }));
        }

        // VS-001 S-06 / AC-003, EC-001
        [Test]
        public void ClickTile_AddsPopulationOnlyWhenAlreadyOwned()
        {
            HexWorld world = CreateWorld();
            var economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d));
            var neighbor = new HexCoord(1, 0);
            int notifiedCount = 0;
            economy.PopulationChanged += _ => notifiedCount++;

            Assert.That(economy.TryClickTile(neighbor), Is.False);
            Assert.That(economy.Population, Is.EqualTo(0d));
            Assert.That(world.OwnedTiles.Count, Is.EqualTo(1));

            Assert.That(world.TryClaim(neighbor), Is.True);
            Assert.That(economy.Population, Is.EqualTo(0d));

            Assert.That(economy.TryClickTile(neighbor), Is.True);
            Assert.That(economy.Population, Is.EqualTo(1d));

            Assert.That(economy.TryClickTile(new HexCoord(3, 0)), Is.False);
            Assert.That(economy.Population, Is.EqualTo(1d));
            Assert.That(notifiedCount, Is.EqualTo(1));
            Assert.That(world.OwnedTiles.Count, Is.EqualTo(2));
        }

        // VS-001 S-07 / AC-007
        [Test]
        public void ClickTile_UsesInjectedPopulationPerClick()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(3d, 0.02d));

            economy.TryClickTile(HexCoord.Zero);
            economy.TryClickTile(HexCoord.Zero);

            Assert.That(economy.Population, Is.EqualTo(6d));
        }

        // VS-002 S-03 / AC-004, FR-006
        [Test]
        public void Advance_AddsIncomeForElapsedTime()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), 10d);
            var notified = new List<double>();
            economy.MoneyChanged += money =>
            {
                Assert.That(economy.Money, Is.EqualTo(money));
                notified.Add(money);
            };

            Assert.That(economy.IncomePerSecond, Is.EqualTo(0.2d).Within(1e-9));
            economy.Advance(10d);

            Assert.That(economy.Money, Is.EqualTo(2d).Within(1e-9));
            Assert.That(economy.Population, Is.EqualTo(10d));
            Assert.That(notified.Count, Is.EqualTo(1));
        }

        // VS-002 S-04 / AC-004, EC-003, EC-004
        [TestCase(0d, 10d)]
        [TestCase(10d, 0d)]
        [TestCase(10d, -1d)]
        public void Advance_ChangesNothingWithoutIncomeOrTime(double population, double elapsedSeconds)
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), population, 5d);
            int notifiedCount = 0;
            economy.MoneyChanged += _ => notifiedCount++;

            economy.Advance(elapsedSeconds);

            Assert.That(economy.Money, Is.EqualTo(5d));
            Assert.That(notifiedCount, Is.EqualTo(0));
        }

        // VS-002 S-05 / AC-005
        [Test]
        public void Advance_SplitIntoSteps_MatchesSingleStep()
        {
            var single = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), 10d);
            var split = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), 10d);

            single.Advance(10d);
            for (int i = 0; i < 1000; i++)
            {
                split.Advance(0.01d);
            }

            Assert.That(split.Money, Is.EqualTo(single.Money).Within(single.Money * 1e-9));
        }

        // VS-002 S-06 / AC-006
        [Test]
        public void AdvanceThenClick_UsesPopulationBeforeClick()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), 10d);

            economy.Advance(60d);
            economy.TryClickTile(HexCoord.Zero);

            Assert.That(economy.Money, Is.EqualTo(12d).Within(1e-9));
            Assert.That(economy.Population, Is.EqualTo(11d));
        }

        // VS-002 S-06 / AC-007
        [Test]
        public void Advance_UsesInjectedIncomePerPopulation()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.5d), 10d);

            economy.Advance(10d);

            Assert.That(economy.Money, Is.EqualTo(50d).Within(1e-9));
        }

        // ResourceDevelopment VS-001 S-10
        [Test]
        public void TrySpend_NeedsEnoughMoney()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), 0d, 50d);
            var notified = new List<double>();
            economy.MoneyChanged += notified.Add;

            Assert.That(economy.TrySpend(50.1d), Is.False);
            Assert.That(economy.Money, Is.EqualTo(50d));
            Assert.That(notified, Is.Empty);

            Assert.That(economy.TrySpend(50d), Is.True);
            Assert.That(economy.Money, Is.EqualTo(0d));
            Assert.That(notified, Is.EqualTo(new[] { 0d }));
        }

        // ResourceDevelopment VS-001 S-10
        [Test]
        public void SetResourceIncome_AddsToPopulationIncome()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), 100d);
            var notified = new List<double>();
            economy.IncomeChanged += notified.Add;

            economy.SetResourceIncome(2d);

            Assert.That(economy.IncomePerSecond, Is.EqualTo(4d));
            Assert.That(notified, Is.EqualTo(new[] { 4d }));
        }

        // Facility VS-001 S-06 / AC-007, EC-007
        [TestCase(1)]
        [TestCase(1000)]
        public void Advance_WithGrowingPopulation_IsIndependentOfStepCount(int stepCount)
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d));
            economy.SetFacilityEffects(new FacilityEffects(1d, 0d, 0d, 0d));

            for (int i = 0; i < stepCount; i++)
            {
                economy.Advance(100d / stepCount);
            }

            Assert.That(economy.Population, Is.EqualTo(100d).Within(1e-7d));
            Assert.That(economy.Money, Is.EqualTo(100d).Within(1e-7d));
        }

        // Facility VS-001 S-09
        [Test]
        public void Advance_WithGrowingPopulation_NotifiesAfterBothValuesChange()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), 100d);
            economy.SetFacilityEffects(new FacilityEffects(1d, 0d, 0d, 0d));
            var notified = new List<string>();
            void Record(string name)
            {
                Assert.That(economy.Population, Is.EqualTo(101d));
                Assert.That(economy.Money, Is.EqualTo(2.01d).Within(1e-9d));
                notified.Add(name);
            }

            economy.MoneyChanged += _ => Record("money");
            economy.PopulationChanged += _ => Record("population");
            economy.IncomeChanged += _ => Record("income");

            economy.Advance(1d);
            economy.Advance(0d);

            Assert.That(notified, Is.EqualTo(new[] { "money", "population", "income" }));
        }

        // Facility VS-001 S-09
        [Test]
        public void Advance_WithoutPopulationGrowth_NotifiesOnlyMoney()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d, 0.02d), 100d);
            economy.SetFacilityEffects(new FacilityEffects(0d, 0d, 0d, 0d));
            int moneyCount = 0;
            economy.MoneyChanged += _ => moneyCount++;
            economy.PopulationChanged += _ => Assert.Fail("인구가 바뀌지 않았다");
            economy.IncomeChanged += _ => Assert.Fail("수입이 바뀌지 않았다");

            economy.Advance(1d);

            Assert.That(moneyCount, Is.EqualTo(1));
        }
    }
}
