using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Expansion
{
    public sealed class TerritoryInfluenceTests
    {
        private static readonly HexCoord s_center = new(2, 0);

        private HexWorld _world;
        private TerritoryInfluence _influence;

        private void Start(IEnumerable<HexCoord> owned, params TileInfluence[] saved)
        {
            _world = HexWorld.Restore(12345, 4, owned.Append(HexCoord.Zero), TestFacilityConfigs.BlankMap());
            _influence = new TerritoryInfluence(_world, new InfluenceConfig(60d, 2d, 1d), saved);
        }

        // 가운데 타일의 이웃을 지정한 수만큼 점령한 상태로 시작한다.
        private void StartAroundCenter(int ownedNeighborCount, params TileInfluence[] saved)
        {
            Start(s_center.Neighbors().Take(ownedNeighborCount), saved);
        }

        [TestCase(6, 60d)]
        [TestCase(5, 120d)]
        [TestCase(4, 240d)]
        [TestCase(3, 480d)]
        [TestCase(2, 960d)]
        [TestCase(1, 1920d)]
        public void Advance_WithOwnedNeighbors_ClaimsAfterExponentialTime(int ownedNeighborCount, double expectedSeconds)
        {
            StartAroundCenter(ownedNeighborCount);

            Assert.That(_influence.GetReceivedInfluence(s_center), Is.EqualTo((double)ownedNeighborCount));
            Assert.That(_influence.GetRemainingSeconds(s_center), Is.EqualTo(expectedSeconds));

            // 이웃이 먼저 점령되면 더 빨라지므로 절반까지만 흘려 속도를 확인한다.
            _influence.Advance(expectedSeconds * 0.5d);
            Assert.That(_influence.GetProgress(s_center), Is.EqualTo(0.5d).Within(1e-9d));
            Assert.That(_world.IsOwned(s_center), Is.False);

            _influence.Advance(expectedSeconds * 0.5d);
            Assert.That(_world.IsOwned(s_center), Is.True);
        }

        [Test]
        public void Advance_InSmallSteps_ClaimsEnclosedTileAfterOneMinute()
        {
            StartAroundCenter(6);

            for (int i = 0; i < 599; i++)
            {
                _influence.Advance(0.1d);
            }

            Assert.That(_world.IsOwned(s_center), Is.False);
            _influence.Advance(0.11d);
            Assert.That(_world.IsOwned(s_center), Is.True);
            Assert.That(_influence.GetInfluence(s_center), Is.EqualTo(1d));
            Assert.That(_influence.GetProgress(s_center), Is.Zero);
        }

        [Test]
        public void TileClaimed_NextToInfluencedTile_KeepsProgressAndRaisesSpeed()
        {
            StartAroundCenter(5);
            _influence.Advance(60d);

            Assert.That(_world.TryClaim(s_center.Neighbors().Single(coord => !_world.IsOwned(coord))), Is.True);

            Assert.That(_influence.GetProgress(s_center), Is.EqualTo(0.5d).Within(1e-9d));
            Assert.That(_influence.GetRemainingSeconds(s_center), Is.EqualTo(30d).Within(1e-9d));
        }

        [Test]
        public void Advance_CompletingEdgeTile_SpreadsToNewNeighborsAndAddsRing()
        {
            var edge = new HexCoord(3, 0);
            Start(new[] { new HexCoord(1, 0), new HexCoord(2, 0) }, new TileInfluence(edge, 0.999d));

            _influence.Advance(10d);

            Assert.That(_world.IsOwned(edge), Is.True);
            Assert.That(_world.Radius, Is.EqualTo(5));
            Assert.That(_influence.GetReceivedInfluence(new HexCoord(4, 0)), Is.EqualTo(1d));
            Assert.That(_influence.GetProgress(new HexCoord(4, 0)), Is.Zero);
        }

        [Test]
        public void Advance_CompletingSeveralTilesAtOnce_ClaimsAll()
        {
            Start(Array.Empty<HexCoord>());

            _influence.Advance(1920d);

            Assert.That(_world.OwnedTiles, Is.EquivalentTo(HexCoord.Range(HexCoord.Zero, 1)));
        }

        [Test]
        public void Query_ForFarTile_HasNoInfluence()
        {
            Start(Array.Empty<HexCoord>());
            var far = new HexCoord(3, 0);

            Assert.That(_influence.GetInfluence(far), Is.Zero);
            Assert.That(_influence.GetReceivedInfluence(far), Is.Zero);
            Assert.That(_influence.GetProgress(far), Is.Zero);
            Assert.That(_influence.GetRemainingSeconds(far), Is.EqualTo(double.PositiveInfinity));
        }

        [Test]
        public void CopyTo_ThenRestore_KeepsProgress()
        {
            StartAroundCenter(6);
            _influence.Advance(30d);
            var saved = new List<TileInfluence> { new(HexCoord.Zero, 0.1d) };

            _influence.CopyTo(saved);
            Assert.That(saved.Select(tile => tile.Coord), Has.No.Member(HexCoord.Zero));

            StartAroundCenter(6, saved.ToArray());
            Assert.That(_influence.GetProgress(s_center), Is.EqualTo(0.5d).Within(1e-9d));
            Assert.That(_influence.GetRemainingSeconds(s_center), Is.EqualTo(30d).Within(1e-9d));
        }

        [Test]
        public void Create_WithUnusableSavedProgress_IgnoresIt()
        {
            HexCoord neighbor = HexCoord.Direction(0);
            Start(
                Array.Empty<HexCoord>(), new TileInfluence(neighbor, 1d), new TileInfluence(neighbor, -0.5d), new TileInfluence(neighbor, double.NaN),
                new TileInfluence(HexCoord.Zero, 0.5d), new TileInfluence(new HexCoord(3, 0), 0.5d), new TileInfluence(new HexCoord(99, 0), 0.5d));
            var tiles = new List<TileInfluence>();

            _influence.CopyTo(tiles);

            Assert.That(tiles, Is.Empty);
        }
    }
}
