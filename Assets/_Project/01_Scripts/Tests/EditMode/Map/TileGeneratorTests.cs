using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class TileGeneratorTests
    {
        // S-08 / AC-006, NFR-001
        [Test]
        public void SameSeed_GeneratesSameRings()
        {
            MapConfig config = TestMapConfigs.Default();
            for (int ring = 0; ring <= 6; ring++)
            {
                IReadOnlyList<HexTile> first = TileGenerator.GenerateRing(12345, config, ring);
                IReadOnlyList<HexTile> second = TileGenerator.GenerateRing(12345, config, ring);

                Assert.That(Describe(second), Is.EqualTo(Describe(first)), $"ring={ring}");
            }
        }

        // S-09 / AC-006
        [Test]
        public void DifferentSeeds_GenerateDifferentMaps()
        {
            MapConfig config = TestMapConfigs.Default();
            List<string> baseline = GenerateRings(0, config, 1, 6);

            bool anyDifferent = Enumerable.Range(1, 10)
                .Any(seed => !GenerateRings(seed, config, 1, 6).SequenceEqual(baseline));

            Assert.That(anyDifferent, Is.True);
        }

        // S-10 / AC-007, AC-009
        [Test]
        public void TierLimits_FollowRingRules()
        {
            MapConfig config = TestMapConfigs.Default();
            bool tier3Seen = false;

            for (int seed = 0; seed < 300; seed++)
            {
                Assert.That(TileGenerator.GenerateRing(seed, config, 0)[0].Tier, Is.EqualTo(ResourceTier.None));

                for (int ring = 1; ring <= 6; ring++)
                {
                    foreach (HexTile tile in TileGenerator.GenerateRing(seed, config, ring))
                    {
                        if (ring <= 2)
                        {
                            Assert.That(tile.Tier, Is.EqualTo(ResourceTier.None).Or.EqualTo(ResourceTier.Tier1));
                        }
                        else if (ring == 3)
                        {
                            Assert.That(tile.Tier, Is.Not.EqualTo(ResourceTier.Tier3));
                        }
                        else if (tile.Tier == ResourceTier.Tier3)
                        {
                            tier3Seen = true;
                        }
                    }
                }
            }

            Assert.That(tier3Seen, Is.True);
        }

        // S-11 / AC-020, NFR-002
        [Test]
        public void Distribution_MatchesConfiguredChances()
        {
            MapConfig config = TestMapConfigs.Default();
            var counts = new Dictionary<ResourceTier, int>();
            int total = 0;

            for (int seed = 0; seed < 40; seed++)
            {
                for (int ring = 4; ring <= 10; ring++)
                {
                    foreach (HexTile tile in TileGenerator.GenerateRing(seed, config, ring))
                    {
                        counts.TryGetValue(tile.Tier, out int count);
                        counts[tile.Tier] = count + 1;
                        total++;
                    }
                }
            }

            Assert.That(total, Is.EqualTo(11760));
            AssertShare(counts, total, ResourceTier.Tier1, 0.14);
            AssertShare(counts, total, ResourceTier.Tier2, 0.10);
            AssertShare(counts, total, ResourceTier.Tier3, 0.05);
        }

        private static void AssertShare(Dictionary<ResourceTier, int> counts, int total, ResourceTier tier, double expected)
        {
            counts.TryGetValue(tier, out int count);
            Assert.That((double)count / total, Is.EqualTo(expected).Within(0.02), tier.ToString());
        }

        private static List<string> GenerateRings(int seed, MapConfig config, int fromRing, int toRing)
        {
            var result = new List<string>();
            for (int ring = fromRing; ring <= toRing; ring++)
            {
                result.AddRange(Describe(TileGenerator.GenerateRing(seed, config, ring)));
            }

            return result;
        }

        private static List<string> Describe(IReadOnlyList<HexTile> tiles)
        {
            return tiles.Select(tile => $"{tile.Coord}:{tile.Tier}").ToList();
        }
    }
}
