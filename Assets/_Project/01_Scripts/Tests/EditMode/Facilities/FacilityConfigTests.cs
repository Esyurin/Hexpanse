using System;
using System.Linq;
using Hexpanse.Domain.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    // VS-001 S-02
    public sealed class FacilityConfigTests
    {
        [Test]
        public void New_WithEveryKind_KeepsStats()
        {
            FacilityConfig config = TestFacilityConfigs.Default();

            FacilityStats market = config.GetStats(FacilityKind.Market);
            Assert.That((market.BaseCost, market.CostRate, market.Effect, market.AdjacencyBonus), Is.EqualTo((400d, 1.5d, 0.25d, 0.05d)));
            foreach (FacilityKind kind in Enum.GetValues(typeof(FacilityKind)))
            {
                Assert.That(config.GetStats(kind).Kind, Is.EqualTo(kind));
            }
        }

        [Test]
        public void New_WithMissingOrDuplicateKind_Throws()
        {
            FacilityStats[] stats = TestFacilityConfigs.DefaultStats();

            Assert.Throws<ArgumentException>(() => new FacilityConfig(Array.Empty<FacilityStats>()));
            Assert.Throws<ArgumentException>(() => new FacilityConfig(stats.Take(3)));
            Assert.Throws<ArgumentException>(() => new FacilityConfig(stats.Append(stats[0])));
        }

        [TestCase((FacilityKind)4, 100d, 1.5d, 1d, 0d, "kind")]
        [TestCase(FacilityKind.Farm, 0d, 1.5d, 1d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, -1d, 1.5d, 1d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, double.NaN, 1.5d, 1d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, double.PositiveInfinity, 1.5d, 1d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, 100d, 0.9d, 1d, 0d, "costRate")]
        [TestCase(FacilityKind.Farm, 100d, double.NaN, 1d, 0d, "costRate")]
        [TestCase(FacilityKind.Farm, 100d, double.PositiveInfinity, 1d, 0d, "costRate")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, -1d, 0d, "effect")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, double.NaN, 0d, "effect")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, double.PositiveInfinity, 0d, "effect")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, -1d, "adjacencyBonus")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, double.NaN, "adjacencyBonus")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, double.PositiveInfinity, "adjacencyBonus")]
        public void NewStats_WithInvalidValue_Throws(FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus, string paramName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new FacilityStats(kind, baseCost, costRate, effect, adjacencyBonus));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }
    }
}
