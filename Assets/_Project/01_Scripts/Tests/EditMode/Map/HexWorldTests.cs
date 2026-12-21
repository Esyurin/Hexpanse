using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class HexWorldTests
    {
        // S-13 / AC-010
        [Test]
        public void CreateNew_StartsWithCapitalAndStartRadius()
        {
            HexWorld world = HexWorld.CreateNew(12345, TestMapConfigs.Default());

            Assert.That(world.Seed, Is.EqualTo(12345));
            Assert.That(world.Radius, Is.EqualTo(4));
            Assert.That(world.TileCount, Is.EqualTo(61));
            Assert.That(world.OwnedTiles, Is.EquivalentTo(new[] { HexCoord.Zero }));
        }

        // S-14 / EC-004
        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void CreateNew_AcceptsAnyInt32Seed(int seed)
        {
            HexWorld world = HexWorld.CreateNew(seed, TestMapConfigs.Default());

            Assert.That(world.TileCount, Is.EqualTo(61));
        }

        // S-15 / AC-019, EC-003, FR-018
        [Test]
        public void Queries_ReportTileOwnershipAndCapital()
        {
            HexWorld world = HexWorld.CreateNew(12345, TestMapConfigs.Default());

            Assert.That(world.TryGetTile(HexCoord.Zero, out ResourceTier capitalTier), Is.True);
            Assert.That(capitalTier, Is.EqualTo(ResourceTier.None));
            Assert.That(world.IsOwned(HexCoord.Zero), Is.True);
            Assert.That(world.IsCapital(HexCoord.Zero), Is.True);

            var neighbor = new HexCoord(1, 0);
            Assert.That(world.TryGetTile(neighbor, out _), Is.True);
            Assert.That(world.IsOwned(neighbor), Is.False);
            Assert.That(world.IsCapital(neighbor), Is.False);

            Assert.That(world.TryGetTile(new HexCoord(4, -4), out _), Is.True);

            foreach (HexCoord outside in new[] { new HexCoord(5, 0), new HexCoord(100, 100) })
            {
                Assert.That(world.TryGetTile(outside, out ResourceTier outsideTier), Is.False);
                Assert.That(outsideTier, Is.EqualTo(ResourceTier.None));
                Assert.That(world.IsOwned(outside), Is.False);
                Assert.That(world.IsCapital(outside), Is.False);
            }
        }

        [Test]
        public void Queries_MatchGeneratedRings()
        {
            MapConfig config = TestMapConfigs.Default();
            HexWorld world = HexWorld.CreateNew(12345, config);

            for (int ring = 0; ring <= config.StartRadius; ring++)
            {
                foreach (HexTile tile in TileGenerator.GenerateRing(12345, config, ring))
                {
                    Assert.That(world.TryGetTile(tile.Coord, out ResourceTier tier), Is.True);
                    Assert.That(tier, Is.EqualTo(tile.Tier), tile.Coord.ToString());
                }
            }
        }

        // S-16 / AC-021, NFR-004
        [Test]
        public void CreateNew_FollowsInjectedConfig()
        {
            var allTier2 = new MapConfig(5, new[] { new ResourceSpawnRule(1, null, ResourceTier.Tier2, 1.0, 0) });
            HexWorld world = HexWorld.CreateNew(7, allTier2);

            Assert.That(world.TileCount, Is.EqualTo(91));
            IEnumerable<HexCoord> nonCapital = HexCoord.Range(HexCoord.Zero, 5).Where(c => c != HexCoord.Zero);
            foreach (HexCoord coord in nonCapital)
            {
                world.TryGetTile(coord, out ResourceTier tier);
                Assert.That(tier, Is.EqualTo(ResourceTier.Tier2), coord.ToString());
            }

            Assert.That(HexWorld.CreateNew(7, TestMapConfigs.WithStartRadius(5)).TileCount, Is.EqualTo(91));
        }
    }
}
