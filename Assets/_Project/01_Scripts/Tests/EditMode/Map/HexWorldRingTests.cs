using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class HexWorldRingTests
    {
        private const int Seed = 12345;

        // S-34 / AC-014
        [Test]
        public void TryClaim_BelowEdgeThreshold_KeepsRadius()
        {
            HexWorld world = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            int ringEventCount = 0;
            world.RingAdded += (_, _) => ringEventCount++;

            ClaimLine(world, 2);

            Assert.That(world.Radius, Is.EqualTo(4));
            Assert.That(world.TileCount, Is.EqualTo(61));
            Assert.That(ringEventCount, Is.Zero);
        }

        // S-35 / AC-014, FR-013, FR-017
        [Test]
        public void TryClaim_AtEdgeThreshold_AddsRingAfterClaimEvent()
        {
            HexWorld world = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            ClaimLine(world, 2);

            var log = new List<string>();
            HexCoord claimedCoord = default;
            int radiusInClaimHandler = 0;
            int tileCountInClaimHandler = 0;
            world.TileClaimed += coord =>
            {
                log.Add("claimed");
                claimedCoord = coord;
                radiusInClaimHandler = world.Radius;
                tileCountInClaimHandler = world.TileCount;
            };

            int receivedRadius = 0;
            List<HexCoord> receivedCoords = null;
            int radiusInRingHandler = 0;
            int tileCountInRingHandler = 0;
            bool ringTileFoundInHandler = false;
            world.RingAdded += (radius, coords) =>
            {
                log.Add("ring");
                receivedRadius = radius;
                receivedCoords = coords.ToList();
                radiusInRingHandler = world.Radius;
                tileCountInRingHandler = world.TileCount;
                ringTileFoundInHandler = world.TryGetTile(coords[0], out _);
            };

            var target = new HexCoord(3, 0);
            bool result = world.TryClaim(target);

            Assert.That(result, Is.True);
            Assert.That(log, Is.EqualTo(new[] { "claimed", "ring" }));
            Assert.That(claimedCoord, Is.EqualTo(target));
            Assert.That(radiusInClaimHandler, Is.EqualTo(4));
            Assert.That(tileCountInClaimHandler, Is.EqualTo(61));
            Assert.That(receivedRadius, Is.EqualTo(5));
            Assert.That(receivedCoords, Is.EqualTo(HexCoord.Ring(HexCoord.Zero, 5)));
            Assert.That(receivedCoords, Has.Count.EqualTo(30));
            Assert.That(radiusInRingHandler, Is.EqualTo(5));
            Assert.That(tileCountInRingHandler, Is.EqualTo(91));
            Assert.That(ringTileFoundInHandler, Is.True);
            Assert.That(world.Radius, Is.EqualTo(5));
            Assert.That(world.TileCount, Is.EqualTo(91));
            Assert.That(world.TryGetTile(new HexCoord(5, 0), out _), Is.True);
        }

        // S-36 / AC-015, FR-014
        [Test]
        public void RingExpansion_KeepsExistingTilesAndMatchesFreshMap()
        {
            HexWorld fresh = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            HexWorld grown = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            HexWorld bigStart = HexWorld.CreateNew(Seed, TestMapConfigs.WithStartRadius(6));

            ClaimLine(grown, 4);

            Assert.That(grown.Radius, Is.EqualTo(6));
            Assert.That(grown.TileCount, Is.EqualTo(127));
            AssertSameTiles(fresh, grown, 4);
            AssertSameTiles(bigStart, grown, 6);
        }

        // S-37 / FR-013 (불변식)
        [Test]
        public void TryClaim_AddsAtMostOneRingPerClaim()
        {
            HexWorld world = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            var ringRadii = new List<int>();
            var ringSizes = new List<int>();
            world.RingAdded += (radius, coords) =>
            {
                ringRadii.Add(radius);
                ringSizes.Add(coords.Count);
            };

            var radii = new List<int>();
            for (int distance = 1; distance <= 4; distance++)
            {
                Assert.That(world.TryClaim(new HexCoord(distance, 0)), Is.True);
                radii.Add(world.Radius);
                int maxDistance = world.OwnedTiles.Max(coord => coord.DistanceTo(HexCoord.Zero));
                Assert.That(maxDistance, Is.LessThanOrEqualTo(world.Radius - 2), $"거리 {distance} 획득 후");
            }

            Assert.That(radii, Is.EqualTo(new[] { 4, 4, 5, 6 }));
            Assert.That(ringRadii, Is.EqualTo(new[] { 5, 6 }));
            Assert.That(ringSizes, Is.EqualTo(new[] { 30, 36 }));
        }

        private static void ClaimLine(HexWorld world, int distance)
        {
            for (int step = 1; step <= distance; step++)
            {
                Assert.That(world.TryClaim(new HexCoord(step, 0)), Is.True, $"({step}, 0) 획득");
            }
        }

        private static void AssertSameTiles(HexWorld expected, HexWorld actual, int radius)
        {
            foreach (HexCoord coord in HexCoord.Range(HexCoord.Zero, radius))
            {
                Assert.That(expected.TryGetTile(coord, out ResourceTier expectedTier), Is.True, coord.ToString());
                Assert.That(actual.TryGetTile(coord, out ResourceTier actualTier), Is.True, coord.ToString());
                Assert.That(actualTier, Is.EqualTo(expectedTier), coord.ToString());
            }
        }
    }
}
