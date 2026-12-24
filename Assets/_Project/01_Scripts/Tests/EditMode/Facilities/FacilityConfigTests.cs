using System;
using System.Linq;
using Hexpanse.Domain.Economy;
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

            Assert.Throws<ArgumentException>(() => new FacilityConfig(Array.Empty<FacilityStats>(), 0.5d));
            Assert.Throws<ArgumentException>(() => new FacilityConfig(stats.Take(3), 0.5d));
            Assert.Throws<ArgumentException>(() => new FacilityConfig(stats.Append(stats[0]), 0.5d));
        }

        [TestCase((FacilityKind)99, 100d, 1.5d, 1d, 0d, 1, 0d, 0d, "kind")]
        [TestCase(FacilityKind.Farm, 0d, 1.5d, 1d, 0d, 1, 0d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, -1d, 1.5d, 1d, 0d, 1, 0d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, double.NaN, 1.5d, 1d, 0d, 1, 0d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, double.PositiveInfinity, 1.5d, 1d, 0d, 1, 0d, 0d, "baseCost")]
        [TestCase(FacilityKind.Farm, 100d, 0.9d, 1d, 0d, 1, 0d, 0d, "costRate")]
        [TestCase(FacilityKind.Farm, 100d, double.NaN, 1d, 0d, 1, 0d, 0d, "costRate")]
        [TestCase(FacilityKind.Farm, 100d, double.PositiveInfinity, 1d, 0d, 1, 0d, 0d, "costRate")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, -1d, 0d, 1, 0d, 0d, "effect")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, double.NaN, 0d, 1, 0d, 0d, "effect")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, double.PositiveInfinity, 0d, 1, 0d, 0d, "effect")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, -1d, 1, 0d, 0d, "adjacencyBonus")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, double.NaN, 1, 0d, 0d, "adjacencyBonus")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, double.PositiveInfinity, 1, 0d, 0d, "adjacencyBonus")]
        [TestCase(FacilityKind.Fortress, 100d, 1.5d, 1d, 1.5d, 1, 0d, 0d, "adjacencyBonus")]
        [TestCase(FacilityKind.Farm, 100d, 1.5d, 1d, 0d, 0, 0d, 0d, "unlockLevel")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, -1d, 0d, "materialOutput")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, double.PositiveInfinity, 0d, "materialOutput")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, 0d, -1d, "terrainBonus")]
        [TestCase(FacilityKind.Mine, 100d, 1.5d, 1d, 0d, 1, 0d, double.NaN, "terrainBonus")]
        public void NewStats_WithInvalidValue_Throws(FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus, int unlockLevel, double materialOutput, double terrainBonus, string paramName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new FacilityStats(kind, baseCost, costRate, effect, adjacencyBonus, unlockLevel, Array.Empty<MaterialAmount>(), materialOutput, terrainBonus));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }

        // 농장은 자원 없이, 다른 시설은 스스로 만들지 않는 자원으로 지을 수 있어야 한다.
        [TestCase(FacilityKind.Farm, 1d, MaterialKind.Iron)]
        [TestCase(FacilityKind.Mine, 0d, MaterialKind.Stone)]
        [TestCase(FacilityKind.Mine, -1d, MaterialKind.Stone)]
        [TestCase(FacilityKind.Mine, double.NaN, MaterialKind.Stone)]
        [TestCase(FacilityKind.Mine, double.PositiveInfinity, MaterialKind.Stone)]
        [TestCase(FacilityKind.Mine, 1d, MaterialKind.Iron)]
        [TestCase(FacilityKind.Mine, 1d, MaterialKind.Stone, MaterialKind.Stone)]
        public void NewStats_WithInvalidMaterialCosts_Throws(FacilityKind kind, double amount, params MaterialKind[] materials)
        {
            MaterialAmount[] costs = materials.Select(material => new MaterialAmount(material, amount)).ToArray();

            ArgumentException exception = Assert.Throws<ArgumentException>(() => new FacilityStats(kind, 100d, 1.5d, 1d, 0d, 1, costs, 0d, 0d));
            Assert.That(exception.ParamName, Is.EqualTo("baseMaterialCosts"));
        }

        // 양이 달라도 자원의 조합이 같으면 거부한다.
        [Test]
        public void New_WithSameMaterialsForTwoKinds_Throws()
        {
            FacilityStats[] stats = TestFacilityConfigs.DefaultStats();
            int mineIndex = Array.FindIndex(stats, row => row.Kind == FacilityKind.Mine);
            stats[mineIndex] = new FacilityStats(FacilityKind.Mine, 600d, 1.5d, 0.5d, 0d, 4, new[] { new MaterialAmount(MaterialKind.Wood, 999d) }, 1d, 1d);

            Assert.Throws<ArgumentException>(() => new FacilityConfig(stats, 0.5d));
        }

        [TestCase(TerrainKind.Mountain, FacilityKind.Quarry, FacilityKind.Mine)]
        [TestCase(TerrainKind.River, FacilityKind.Farm, FacilityKind.Fishery)]
        [TestCase(TerrainKind.Plain)]
        public void GetFavoringStats_ReturnsKindsInUnlockOrder(TerrainKind terrain, params FacilityKind[] expected)
        {
            Assert.That(TestFacilityConfigs.Default().GetFavoringStats(terrain).Select(stats => stats.Kind), Is.EqualTo(expected));
        }

        // 수도 레벨이 없던 저장 데이터는 이미 지은 시설을 모두 지을 수 있는 레벨로 시작한다.
        [TestCase(1)]
        [TestCase(1, FacilityKind.Farm)]
        [TestCase(3, FacilityKind.Market, FacilityKind.Farm)]
        [TestCase(4, FacilityKind.Farm, FacilityKind.Mine, FacilityKind.Temple)]
        [TestCase(1, (FacilityKind)99)]
        public void GetRequiredCapitalLevel_ReturnsHighestUnlockLevel(int expected, params FacilityKind[] kinds)
        {
            var placedFacilities = kinds.Select((kind, index) => new PlacedFacility(new HexCoord(index + 1, 0), kind));

            Assert.That(TestFacilityConfigs.Default().GetRequiredCapitalLevel(placedFacilities), Is.EqualTo(expected));
        }

        [TestCase(2, FacilityKind.Lumberyard, FacilityKind.Temple)]
        [TestCase(3, FacilityKind.Quarry, FacilityKind.Market, FacilityKind.Outpost)]
        [TestCase(4, FacilityKind.Mine, FacilityKind.SurveyOffice)]
        [TestCase(8, FacilityKind.Library, FacilityKind.Lighthouse)]
        [TestCase(10, FacilityKind.Pyramid)]
        [TestCase(9)]
        public void GetUnlockedAt_ReturnsKindsOfThatLevel(int capitalLevel, params FacilityKind[] expected)
        {
            Assert.That(TestFacilityConfigs.Default().GetUnlockedAt(capitalLevel), Is.EquivalentTo(expected));
        }

        [TestCase(-0.1d)]
        [TestCase(1.1d)]
        [TestCase(double.NaN)]
        public void Create_WithInvalidRefundRate_Throws(double refundRate)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new FacilityConfig(TestFacilityConfigs.DefaultStats(), refundRate));

            Assert.That(exception.ParamName, Is.EqualTo("refundRate"));
        }
    }
}
