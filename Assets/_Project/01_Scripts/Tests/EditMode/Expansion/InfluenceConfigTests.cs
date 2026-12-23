using System;
using Hexpanse.Domain.Expansion;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Expansion
{
    public sealed class InfluenceConfigTests
    {
        [TestCase(0d, 2d, 1d, "claimSeconds")]
        [TestCase(double.NaN, 2d, 1d, "claimSeconds")]
        [TestCase(double.PositiveInfinity, 2d, 1d, "claimSeconds")]
        [TestCase(60d, 0.5d, 1d, "growthBase")]
        [TestCase(60d, double.NaN, 1d, "growthBase")]
        [TestCase(60d, 2d, 0d, "tileInfluence")]
        [TestCase(60d, 2d, double.PositiveInfinity, "tileInfluence")]
        public void Create_WithInvalidValue_Throws(double claimSeconds, double growthBase, double tileInfluence, string expectedParamName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new InfluenceConfig(claimSeconds, growthBase, tileInfluence));

            Assert.That(exception.ParamName, Is.EqualTo(expectedParamName));
        }
    }
}
