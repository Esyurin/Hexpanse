using System;
using Hexpanse.Domain.Economy;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Economy
{
    public class EconomyConfigTests
    {
        // S-02 / AC-007
        [Test]
        public void Config_KeepsPopulationPerClick()
        {
            Assert.That(new EconomyConfig(3d).PopulationPerClick, Is.EqualTo(3d));
        }

        // S-02 / AC-007, EC-006
        [TestCase(0d)]
        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Config_RejectsInvalidPopulationPerClick(double populationPerClick)
        {
            Assert.Throws<ArgumentException>(() => new EconomyConfig(populationPerClick));
        }
    }
}
