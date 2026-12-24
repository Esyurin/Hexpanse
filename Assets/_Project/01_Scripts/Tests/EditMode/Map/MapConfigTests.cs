using System;
using System.Collections.Generic;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class MapConfigTests
    {
        // S-06 / AC-018, EC-011: 규칙 하나로 판정되는 잘못된 값
        [TestCase(0, 1, ResourceTier.Tier1, 0.1, 0)]
        [TestCase(3, 2, ResourceTier.Tier1, 0.1, 0)]
        [TestCase(1, 1, ResourceTier.None, 0.1, 0)]
        [TestCase(1, 1, (ResourceTier)9, 0.1, 0)]
        [TestCase(1, 1, ResourceTier.Tier1, -0.1, 0)]
        [TestCase(1, 1, ResourceTier.Tier1, 1.1, 0)]
        [TestCase(1, 1, ResourceTier.Tier1, double.NaN, 0)]
        [TestCase(1, 1, ResourceTier.Tier1, 0.1, -1)]
        public void Rule_RejectsInvalidValue(int minRing, int maxRing, ResourceTier tier, double chance, int guaranteed)
        {
            Assert.Throws<ArgumentException>(() => new ResourceSpawnRule(minRing, maxRing, tier, chance, guaranteed));
        }

        // S-06 / AC-018, EC-011, EC-013: 규칙 사이의 제약
        [Test]
        public void Config_RejectsGuaranteeOverRingTileCount()
        {
            Assert.Throws<ArgumentException>(() => Create(new ResourceSpawnRule(1, 1, ResourceTier.Tier1, 0.1, 7)));
        }

        [Test]
        public void Config_RejectsChanceSumOverOne()
        {
            Assert.Throws<ArgumentException>(() => Create(
                new ResourceSpawnRule(1, 1, ResourceTier.Tier1, 0.6, 0),
                new ResourceSpawnRule(1, 1, ResourceTier.Tier2, 0.5, 0)));
        }

        [Test]
        public void Config_RejectsGuaranteeSumOverRingTileCount()
        {
            Assert.Throws<ArgumentException>(() => Create(
                new ResourceSpawnRule(1, 1, ResourceTier.Tier1, 0.1, 4),
                new ResourceSpawnRule(1, 1, ResourceTier.Tier2, 0.1, 4)));
        }

        [Test]
        public void Config_RejectsOverlapWithInfiniteRange()
        {
            Assert.Throws<ArgumentException>(() => Create(
                new ResourceSpawnRule(4, null, ResourceTier.Tier1, 0.6, 0),
                new ResourceSpawnRule(5, 5, ResourceTier.Tier2, 0.6, 0)));
        }

        [Test]
        public void Config_RejectsStartRadiusBelowOne()
        {
            Assert.Throws<ArgumentException>(() => new MapConfig(0, TestMapConfigs.DefaultRules()));
        }

        // S-07 / AC-018
        [Test]
        public void Config_AcceptsChanceSumOfExactlyOne()
        {
            Assert.DoesNotThrow(() => Create(
                new ResourceSpawnRule(1, 1, ResourceTier.Tier1, 0.7, 0),
                new ResourceSpawnRule(1, 1, ResourceTier.Tier2, 0.2, 0),
                new ResourceSpawnRule(1, 1, ResourceTier.Tier3, 0.1, 0)));
        }

        [Test]
        public void Config_AcceptsEmptyRulesAndDefaultRules()
        {
            Assert.DoesNotThrow(() => Create());
            Assert.DoesNotThrow(() => TestMapConfigs.Default());
        }

        // S-07a / ADR-001 정렬 고정
        [Test]
        public void GetRulesForRing_SortsByTierAndKeepsInputOrderWithinTier()
        {
            MapConfig config = Create(
                new ResourceSpawnRule(1, null, ResourceTier.Tier3, 0.05, 0),
                new ResourceSpawnRule(1, null, ResourceTier.Tier1, 0.1, 0),
                new ResourceSpawnRule(1, null, ResourceTier.Tier2, 0.1, 0),
                new ResourceSpawnRule(1, null, ResourceTier.Tier1, 0.2, 0));

            IReadOnlyList<ResourceSpawnRule> rules = config.GetRulesForRing(1);

            Assert.That(rules.Count, Is.EqualTo(4));
            Assert.That(rules[0].Tier, Is.EqualTo(ResourceTier.Tier1));
            Assert.That(rules[0].Chance, Is.EqualTo(0.1));
            Assert.That(rules[1].Tier, Is.EqualTo(ResourceTier.Tier1));
            Assert.That(rules[1].Chance, Is.EqualTo(0.2));
            Assert.That(rules[2].Tier, Is.EqualTo(ResourceTier.Tier2));
            Assert.That(rules[3].Tier, Is.EqualTo(ResourceTier.Tier3));
        }

        private static MapConfig Create(params ResourceSpawnRule[] rules)
        {
            return new MapConfig(TestMapConfigs.DefaultStartRadius, rules);
        }
    }
}
