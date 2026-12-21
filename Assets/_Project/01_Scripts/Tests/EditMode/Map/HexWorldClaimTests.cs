using System.Collections.Generic;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class HexWorldClaimTests
    {
        private const int Seed = 12345;

        // S-27 / AC-011
        [Test]
        public void GetExpandableTiles_AtStart_AreCapitalNeighbors()
        {
            HexWorld world = HexWorld.CreateNew(Seed, TestMapConfigs.Default());

            Assert.That(world.GetExpandableTiles(), Is.EquivalentTo(HexCoord.Zero.Neighbors()));
        }

        // S-28 / AC-011
        [Test]
        public void GetExpandableTiles_AfterClaim_MatchExpectedSet()
        {
            HexWorld world = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            world.TryClaim(new HexCoord(1, 0));

            var expected = new[]
            {
                new HexCoord(1, -1), new HexCoord(0, -1), new HexCoord(-1, 0), new HexCoord(-1, 1),
                new HexCoord(0, 1), new HexCoord(2, 0), new HexCoord(2, -1), new HexCoord(1, 1),
            };
            Assert.That(world.GetExpandableTiles(), Is.EquivalentTo(expected));
        }

        // S-29 / AC-012, FR-012, FR-016
        [Test]
        public void TryClaim_CapitalNeighbor_AddsTileAndRaisesEventOnce()
        {
            HexWorld world = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            var target = new HexCoord(1, 0);
            var claimed = new List<HexCoord>();
            bool ownedInHandler = false;
            world.TileClaimed += coord =>
            {
                claimed.Add(coord);
                ownedInHandler = world.IsOwned(coord);
            };

            bool result = world.TryClaim(target);

            Assert.That(result, Is.True);
            Assert.That(world.OwnedTiles, Is.EquivalentTo(new[] { HexCoord.Zero, target }));
            Assert.That(claimed, Is.EqualTo(new[] { target }));
            Assert.That(ownedInHandler, Is.True);
            Assert.That(world.Radius, Is.EqualTo(4));
        }

        // S-30 / AC-013, EC-001
        [Test]
        public void TryClaim_OwnedTile_IsRejected()
        {
            AssertRejected(HexWorld.CreateNew(Seed, TestMapConfigs.Default()), HexCoord.Zero);
        }

        // S-31 / AC-013, EC-002
        [Test]
        public void TryClaim_NonAdjacentTile_IsRejected()
        {
            AssertRejected(HexWorld.CreateNew(Seed, TestMapConfigs.Default()), new HexCoord(2, 0));
        }

        // S-32 / AC-013, EC-003
        [Test]
        public void TryClaim_OutsideMap_IsRejected()
        {
            AssertRejected(HexWorld.CreateNew(Seed, TestMapConfigs.Default()), new HexCoord(5, 0));
            AssertRejected(HexWorld.CreateNew(Seed, TestMapConfigs.Default()), new HexCoord(100, 100));
        }

        private static void AssertRejected(HexWorld world, HexCoord target)
        {
            int eventCount = 0;
            world.TileClaimed += _ => eventCount++;

            bool result = world.TryClaim(target);

            Assert.That(result, Is.False, target.ToString());
            Assert.That(world.OwnedTiles, Is.EquivalentTo(new[] { HexCoord.Zero }), target.ToString());
            Assert.That(world.Radius, Is.EqualTo(4), target.ToString());
            Assert.That(world.TileCount, Is.EqualTo(61), target.ToString());
            Assert.That(eventCount, Is.Zero, target.ToString());
        }
    }
}
