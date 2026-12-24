using System;
using System.Linq;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Development
{
    public sealed class DevelopmentConfigTests
    {
        // VS-001 S-02
        [Test]
        public void New_WithConfirmedLevels_KeepsEveryLevel()
        {
            DevelopmentConfig config = TestDevelopmentConfigs.Default();

            foreach (ResourceLevel expected in TestDevelopmentConfigs.DefaultLevels())
            {
                ResourceLevel actual = config.GetLevel(expected.Tier, expected.Level);
                Assert.That(config.GetMaxLevel(expected.Tier), Is.EqualTo(3));
                Assert.That((actual.Tier, actual.Level, actual.Cost, actual.Income), Is.EqualTo((expected.Tier, expected.Level, expected.Cost, expected.Income)));
            }
        }

        // VS-001 S-02. 줄의 순서는 단계에 영향을 주지 않는다.
        [Test]
        public void New_WithShuffledLevels_SortsByLevel()
        {
            var config = new DevelopmentConfig(TestDevelopmentConfigs.DefaultLevels().Reverse());

            Assert.That(config.GetLevel(ResourceTier.Tier1, 1).Cost, Is.EqualTo(80d));
            Assert.That(config.GetLevel(ResourceTier.Tier1, 3).Cost, Is.EqualTo(1280d));
        }

        // VS-001 S-02 / Spec 5.4
        [TestCase(ResourceTier.Tier1, 0)]
        [TestCase(ResourceTier.Tier3, 0)]
        [TestCase(ResourceTier.Tier2, 1)]
        [TestCase(ResourceTier.Tier2, 2)]
        public void New_WithMissingLevel_Throws(ResourceTier tier, int missingLevel)
        {
            // 0이면 그 등급 전체를 뺀다.
            ResourceLevel[] levels = TestDevelopmentConfigs.DefaultLevels()
                .Where(row => row.Tier != tier || (missingLevel != 0 && row.Level != missingLevel)).ToArray();

            Assert.Throws<ArgumentException>(() => new DevelopmentConfig(levels));
        }

        [Test]
        public void New_WithEmptyOrDuplicateLevels_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DevelopmentConfig(Array.Empty<ResourceLevel>()));
            Assert.Throws<ArgumentException>(() => new DevelopmentConfig(
                TestDevelopmentConfigs.DefaultLevels().Append(new ResourceLevel(ResourceTier.Tier1, 1, 5d, 5d))));
        }

        // VS-001 S-02 / Spec 5.4
        [TestCase(ResourceTier.None, 1, 1d, 1d, "tier")]
        [TestCase((ResourceTier)4, 1, 1d, 1d, "tier")]
        [TestCase(ResourceTier.Tier1, 0, 1d, 1d, "level")]
        [TestCase(ResourceTier.Tier1, 1, 0d, 1d, "cost")]
        [TestCase(ResourceTier.Tier1, 1, -1d, 1d, "cost")]
        [TestCase(ResourceTier.Tier1, 1, double.NaN, 1d, "cost")]
        [TestCase(ResourceTier.Tier1, 1, double.PositiveInfinity, 1d, "cost")]
        [TestCase(ResourceTier.Tier1, 1, 1d, -1d, "income")]
        [TestCase(ResourceTier.Tier1, 1, 1d, double.NaN, "income")]
        [TestCase(ResourceTier.Tier1, 1, 1d, double.PositiveInfinity, "income")]
        public void NewLevel_WithInvalidValue_Throws(ResourceTier tier, int level, double cost, double income, string paramName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new ResourceLevel(tier, level, cost, income));

            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }
    }
}
