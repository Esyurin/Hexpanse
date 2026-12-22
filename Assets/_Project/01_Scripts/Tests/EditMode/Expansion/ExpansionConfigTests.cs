using System;
using Hexpanse.Domain.Expansion;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Expansion
{
    public class ExpansionConfigTests
    {
        // VS-001 S-03 / AC-002, EC-005
        [TestCase(0d)]
        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Config_RejectsInvalidBase(double value)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new ExpansionConfig(value, 1.9d));

            Assert.That(exception.ParamName, Is.EqualTo("populationBase"));
        }

        // VS-001 S-03 / AC-002, EC-005
        [TestCase(0d)]
        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Config_RejectsInvalidExponent(double value)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new ExpansionConfig(20d, value));

            Assert.That(exception.ParamName, Is.EqualTo("populationExponent"));
        }
    }
}
