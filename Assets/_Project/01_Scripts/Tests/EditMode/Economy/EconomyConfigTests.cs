using System;
using Hexpanse.Domain.Economy;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Economy
{
    public class EconomyConfigTests
    {
        // VS-001 S-02 / AC-007
        [Test]
        public void Config_KeepsPopulationPerClick()
        {
            Assert.That(new EconomyConfig(3d, 0.02d).PopulationPerClick, Is.EqualTo(3d));
        }

        // VS-001 S-02 / AC-007, EC-006
        [TestCase(0d)]
        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Config_RejectsInvalidPopulationPerClick(double populationPerClick)
        {
            Assert.Throws<ArgumentException>(() => new EconomyConfig(populationPerClick, 0.02d));
        }

        // VS-002 S-02 / AC-007
        [TestCase(0.5d)]
        [TestCase(0d)]
        public void Config_KeepsIncomePerPopulation(double incomePerPopulation)
        {
            Assert.That(new EconomyConfig(1d, incomePerPopulation).IncomePerPopulation, Is.EqualTo(incomePerPopulation));
        }

        // VS-002 S-02 / AC-007, EC-006
        [TestCase(-0.01d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Config_RejectsInvalidIncomePerPopulation(double incomePerPopulation)
        {
            Assert.Throws<ArgumentException>(() => new EconomyConfig(1d, incomePerPopulation));
        }
    }
}
