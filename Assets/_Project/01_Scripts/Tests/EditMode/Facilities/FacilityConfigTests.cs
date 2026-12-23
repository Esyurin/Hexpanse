using System;
using System.Linq;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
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

        [TestCase((FacilityKind)4, 100d, 1.5d, 1d, 0d, 1, 0d, 0d, 0d, "kind")]
        [TestCase(FacilityKind.Farm, 0d, 1.5d, 1d, 0d, 1, 0d, 0d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, -1d, 1.5d, 1d, 0d, 1, 0d, 0d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, double.NaN, 1.5d, 1d, 0d, 1, 0d, 0d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, double.PositiveInfinity, 1.5d, 1d, 0d, 1, 0d, 0d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, 100d, 0.9d, 1d, 0d, 1, 0d, 0d, 0d, "costRate")]
        [TestCase(FacilityKind.Farm, 100d, double.NaN, 1d, 0d, 1, 0d, 0d, 0d, "costRate")]
        [TestCase(FacilityKind.Farm, 100d, double.PositiveInfinity, 1d, 0d, 1, 0d, 0d, 0d, "costRate")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, -1d, 0d, 1, 0d, 0d, 0d, "effect")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, double.NaN, 0d, 1, 0d, 0d, 0d, "effect")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, double.PositiveInfinity, 0d, 1, 0d, 0d, 0d, "effect")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, -1d, 1, 0d, 0d, 0d, "adjacencyBonus")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, double.NaN, 1, 0d, 0d, 0d, "adjacencyBonus")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, double.PositiveInfinity, 1, 0d, 0d, 0d, "adjacencyBonus")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, 0d, 0, 0d, 0d, 0d, "unlockLevel")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, 0d, 1, 1d, 0d, 0d, "baseWheatCost")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, -1d, 0d, 0d, "baseWheatCost")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, double.NaN, 0d, 0d, "baseWheatCost")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, 0d, -1d, 0d, "materialOutput")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, 0d, double.PositiveInfinity, 0d, "materialOutput")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, 0d, 0d, -1d, "terrainBonus")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, 0d, 0d, double.NaN, "terrainBonus")]
        public void NewStats_WithInvalidValue_Throws(FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus, int unlockLevel, double baseWheatCost, double materialOutput, double terrainBonus, string paramName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new FacilityStats(kind, baseCost, costRate, effect, adjacencyBonus, unlockLevel, baseWheatCost, materialOutput, terrainBonus));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }

        // 수도 레벨이 없던 저장 데이터는 이미 지은 시설을 모두 지을 수 있는 레벨로 시작한다.
        [TestCase(1)]
        [TestCase(1, FacilityKind.Farm)]
        [TestCase(3, FacilityKind.Market, FacilityKind.Farm)]
        [TestCase(4, FacilityKind.Farm, FacilityKind.Mine, FacilityKind.Temple)]
        [TestCase(1, (FacilityKind)4)]
        public void GetRequiredCapitalLevel_ReturnsHighestUnlockLevel(int expected, params FacilityKind[] kinds)
        {
            var placedFacilities = kinds.Select((kind, index) => new PlacedFacility(new HexCoord(index + 1, 0), kind));

            Assert.That(TestFacilityConfigs.Default().GetRequiredCapitalLevel(placedFacilities), Is.EqualTo(expected));
        }

        [TestCase(2, FacilityKind.Temple)]
        [TestCase(4, FacilityKind.Mine)]
        [TestCase(5)]
        public void GetUnlockedAt_ReturnsKindsOfThatLevel(int capitalLevel, params FacilityKind[] expected)
        {
            Assert.That(TestFacilityConfigs.Default().GetUnlockedAt(capitalLevel), Is.EquivalentTo(expected));
        }
    }
}
