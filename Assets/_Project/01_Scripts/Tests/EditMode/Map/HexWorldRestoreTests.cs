using System;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class HexWorldRestoreTests
    {
        private const int Seed = 12345;

        // S-39 / AC-016, FR-015
        [Test]
        public void Restore_AfterClaims_MatchesOriginalState()
        {
            HexWorld original = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            var claims = new[]
            {
                new HexCoord(1, 0), new HexCoord(2, 0), new HexCoord(3, 0), new HexCoord(4, 0), new HexCoord(0, 1),
            };
            foreach (HexCoord coord in claims)
            {
                Assert.That(original.TryClaim(coord), Is.True, $"{coord} 획득");
            }

            HexWorld restored = HexWorld.Restore(
                original.Seed, original.Radius, original.OwnedTiles, TestMapConfigs.Default());

            Assert.That(restored.Radius, Is.EqualTo(6));
            Assert.That(restored.TileCount, Is.EqualTo(127));
            Assert.That(restored.OwnedTiles, Is.EquivalentTo(original.OwnedTiles));
            AssertSameTiles(original, restored, 6);
            Assert.That(restored.GetExpandableTiles(), Is.EquivalentTo(original.GetExpandableTiles()));
        }

        // S-40 / AC-016
        [Test]
        public void Restore_CapitalOnly_MatchesNewGame()
        {
            HexWorld fresh = HexWorld.CreateNew(Seed, TestMapConfigs.Default());

            HexWorld restored = HexWorld.Restore(Seed, 4, new[] { HexCoord.Zero }, TestMapConfigs.Default());

            Assert.That(restored.Radius, Is.EqualTo(4));
            Assert.That(restored.TileCount, Is.EqualTo(61));
            Assert.That(restored.OwnedTiles, Is.EquivalentTo(new[] { HexCoord.Zero }));
            AssertSameTiles(fresh, restored, 4);
        }

        // S-41 / AC-017, EC-005
        [Test]
        public void Restore_WithoutCapital_Throws()
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                HexWorld.Restore(Seed, 4, new[] { new HexCoord(1, 0) }, TestMapConfigs.Default()));

            Assert.That(exception.ParamName, Is.EqualTo("owned"));
        }

        // S-42 / AC-017, EC-006
        [Test]
        public void Restore_CoordOutsideSavedRadius_Throws()
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                HexWorld.Restore(Seed, 4, new[] { HexCoord.Zero, new HexCoord(5, 0) }, TestMapConfigs.Default()));

            Assert.That(exception.ParamName, Is.EqualTo("owned"));
        }

        // S-43 / AC-017, EC-014
        [TestCase(0)]
        [TestCase(-1)]
        public void Restore_NonPositiveRadius_Throws(int savedRadius)
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                HexWorld.Restore(Seed, savedRadius, new[] { HexCoord.Zero }, TestMapConfigs.Default()));

            Assert.That(exception.ParamName, Is.EqualTo("savedRadius"));
        }

        // S-44 / EC-007
        [Test]
        public void Restore_DuplicateCoords_AreMerged()
        {
            var owned = new[] { HexCoord.Zero, new HexCoord(1, 0), new HexCoord(1, 0), HexCoord.Zero };

            HexWorld restored = HexWorld.Restore(Seed, 4, owned, TestMapConfigs.Default());

            Assert.That(restored.OwnedTiles, Has.Count.EqualTo(2));
            Assert.That(restored.OwnedTiles, Is.EquivalentTo(new[] { HexCoord.Zero, new HexCoord(1, 0) }));
        }

        // S-45 / AC-022, EC-008
        [Test]
        public void Restore_StartRadiusLargerThanSaved_UsesStartRadius()
        {
            HexWorld fresh = HexWorld.CreateNew(Seed, TestMapConfigs.Default());

            HexWorld restored = HexWorld.Restore(Seed, 4, new[] { HexCoord.Zero }, TestMapConfigs.WithStartRadius(5));

            Assert.That(restored.Radius, Is.EqualTo(5));
            Assert.That(restored.TileCount, Is.EqualTo(91));
            AssertSameTiles(fresh, restored, 4);
        }

        // S-46 / AC-022, EC-008
        [Test]
        public void Restore_OwnedTileNearEdge_GrowsRadius()
        {
            HexWorld fresh = HexWorld.CreateNew(Seed, TestMapConfigs.Default());
            var owned = new[] { HexCoord.Zero, new HexCoord(1, 0), new HexCoord(2, 0), new HexCoord(3, 0) };

            HexWorld restored = HexWorld.Restore(Seed, 4, owned, TestMapConfigs.Default());

            Assert.That(restored.Radius, Is.EqualTo(5));
            Assert.That(restored.TileCount, Is.EqualTo(91));
            AssertSameTiles(fresh, restored, 4);
        }

        // S-47 / EC-006 (경계)
        [Test]
        public void Restore_CoordOnSavedRadius_IsAccepted()
        {
            var edge = new HexCoord(4, 0);

            HexWorld restored = HexWorld.Restore(Seed, 4, new[] { HexCoord.Zero, edge }, TestMapConfigs.Default());

            Assert.That(restored.Radius, Is.EqualTo(6));
            Assert.That(restored.TileCount, Is.EqualTo(127));
            Assert.That(restored.IsOwned(edge), Is.True);
        }

        // S-48 / AC-023, EC-015
        [Test]
        public void Restore_DisconnectedTerritory_ExpandsFromEachPiece()
        {
            var piece = new HexCoord(3, 0);

            HexWorld restored = HexWorld.Restore(Seed, 4, new[] { HexCoord.Zero, piece }, TestMapConfigs.Default());

            Assert.That(restored.Radius, Is.EqualTo(5));
            var expected = HexCoord.Zero.Neighbors().Concat(piece.Neighbors()).ToArray();
            Assert.That(expected, Has.Length.EqualTo(12));
            Assert.That(restored.GetExpandableTiles(), Is.EquivalentTo(expected));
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
