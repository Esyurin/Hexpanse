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

        // S-03 / AC-001
        [Test]
        public void New_StartsAtZero()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d));

            Assert.That(economy.Population, Is.EqualTo(0d));
            Assert.That(economy.Money, Is.EqualTo(0d));
        }

        // S-03 / AC-001
        [Test]
        public void New_KeepsGivenStartAmounts()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d), 100d, 50d);

            Assert.That(economy.Population, Is.EqualTo(100d));
            Assert.That(economy.Money, Is.EqualTo(50d));
        }

        // S-04 / AC-008, EC-005
        [TestCase(-1d, 0d, "population")]
        [TestCase(double.NaN, 0d, "population")]
        [TestCase(double.PositiveInfinity, 0d, "population")]
        [TestCase(0d, -1d, "money")]
        [TestCase(0d, double.NaN, "money")]
        [TestCase(0d, double.PositiveInfinity, "money")]
        public void New_RejectsInvalidStartAmount(double population, double money, string paramName)
        {
            HexWorld world = CreateWorld();
            var config = new EconomyConfig(1d);

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new NationEconomy(world, config, population, money));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }

        // S-05 / AC-002, FR-006
        [Test]
        public void ClickCapital_AddsPopulationAndNotifies()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(1d));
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

        // S-06 / AC-003, EC-001
        [Test]
        public void ClickTile_AddsPopulationOnlyWhenAlreadyOwned()
        {
            HexWorld world = CreateWorld();
            var economy = new NationEconomy(world, new EconomyConfig(1d));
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

        // S-07 / AC-007
        [Test]
        public void ClickTile_UsesInjectedPopulationPerClick()
        {
            var economy = new NationEconomy(CreateWorld(), new EconomyConfig(3d));

            economy.TryClickTile(HexCoord.Zero);
            economy.TryClickTile(HexCoord.Zero);

            Assert.That(economy.Population, Is.EqualTo(6d));
        }
    }
}
