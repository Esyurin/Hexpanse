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
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new InfluenceConfig(claimSeconds, growthBase, tileInfluence, 0.5d, 0.05d, 0.5d, 1d, 1.2d, 0.25d, 0.5d));

            Assert.That(exception.ParamName, Is.EqualTo(expectedParamName));
        }

        [TestCase(-1d, 0.05d, 0.5d, 1d, 1.2d, "facilityBonus")]
        [TestCase(0.5d, double.NaN, 0.5d, 1d, 1.2d, "capitalLevelBonus")]
        [TestCase(0.5d, 0.05d, -1d, 1d, 1.2d, "maxCapitalBonus")]
        [TestCase(0.5d, 0.05d, 0.5d, -1d, 1.2d, "defenseRate")]
        [TestCase(0.5d, 0.05d, 0.5d, 1d, 0d, "rivalTileInfluence")]
        public void Create_WithInvalidBonus_Throws(
            double facilityBonus, double capitalLevelBonus, double maxCapitalBonus, double defenseRate, double rivalTileInfluence, string expectedParamName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new InfluenceConfig(60d, 2d, 1d, facilityBonus, capitalLevelBonus, maxCapitalBonus, defenseRate, rivalTileInfluence, 0.25d, 0.5d));

            Assert.That(exception.ParamName, Is.EqualTo(expectedParamName));
        }

        [TestCase(false, 1, 1d)]
        [TestCase(true, 1, 1.5d)]
        [TestCase(false, 5, 1.2d)]
        [TestCase(true, 11, 2d)]
        [TestCase(true, 100, 2d)]
        public void GetTileInfluence_WithFacilityAndCapital_AddsBonusesUpToLimit(bool hasFacility, int capitalLevel, double expected)
        {
            var config = new InfluenceConfig(60d, 2d, 1d, 0.5d, 0.05d, 0.5d, 1d, 1.2d, 0.25d, 0.5d);

            Assert.That(config.GetTileInfluence(hasFacility, capitalLevel), Is.EqualTo(expected).Within(1e-9d));
        }

        [TestCase(-0.1d, 0.5d, "neutralBonusRate")]
        [TestCase(double.NaN, 0.5d, "neutralBonusRate")]
        [TestCase(0.25d, -1d, "maxNeutralBonus")]
        [TestCase(0.25d, double.PositiveInfinity, "maxNeutralBonus")]
        public void Create_WithInvalidNeutralBonus_Throws(double neutralBonusRate, double maxNeutralBonus, string expectedParamName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new InfluenceConfig(60d, 2d, 1d, 0.5d, 0.05d, 0.5d, 1d, 1.2d, neutralBonusRate, maxNeutralBonus));

            Assert.That(exception.ParamName, Is.EqualTo(expectedParamName));
        }

        [TestCase(2, 0d, 2d)]
        [TestCase(2, 1d, 2.25d)]
        [TestCase(2, 2d, 2.5d)]
        [TestCase(2, 7d, 2.5d)]
        [TestCase(0, 0d, 0d)]
        public void GetNeutralInfluence_WithSpecialFacilities_AddsShareUpToLimit(int ownedNeighborCount, double specialInfluence, double expected)
        {
            var config = new InfluenceConfig(60d, 2d, 1d, 0.5d, 0.05d, 0.5d, 1d, 1.2d, 0.25d, 0.5d);

            Assert.That(config.GetNeutralInfluence(ownedNeighborCount, specialInfluence), Is.EqualTo(expected).Within(1e-9d));
        }

        [Test]
        public void GetClaimSeconds_AboveSix_IsNotFasterThanOneMinute()
        {
            var config = new InfluenceConfig(60d, 2d, 1d, 0.5d, 0.05d, 0.5d, 1d, 1.2d, 0.25d, 0.5d);

            Assert.That(config.GetClaimSeconds(12d), Is.EqualTo(60d));
        }
    }
}
