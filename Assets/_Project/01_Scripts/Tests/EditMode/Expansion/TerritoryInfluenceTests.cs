using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Expansion
{
    public sealed class TerritoryInfluenceTests
    {
        private static readonly HexCoord s_center = new(2, 0);
        private static readonly HexCoord s_rivalCapital = new(-9, 0);

        private HexWorld _world;
        private NationCapital _capital;
        private NationFacilities _facilities;
        private TerritoryInfluence _influence;

        private void Start(IEnumerable<HexCoord> owned, params TileInfluence[] saved)
        {
            _world = HexWorld.Restore(12345, 4, owned.Append(HexCoord.Zero), TestFacilityConfigs.BlankMap());
            CreateInfluence(saved);
        }

        private void CreateInfluence(params TileInfluence[] saved)
        {
            var economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), 0d, 1000000d, TestMaterials.Plenty());
            var development = new ResourceDevelopment(_world, economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _capital = new NationCapital(economy, TestCapitals.DefaultConfig());
            _facilities = new NationFacilities(_world, economy, development, _capital, TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            _influence = new TerritoryInfluence(_world, new InfluenceConfig(60d, 2d, 1d, 0.5d, 0.05d, 0.5d, 1d, 1d, 0.25d, 0.5d), _facilities, _capital, saved);
        }

        // 다른 국가의 타일이 지정한 자리에 있는 상태로 시작한다. 수도는 멀리 둔다.
        private void StartWithRival(IEnumerable<HexCoord> owned, IEnumerable<HexCoord> rivalTiles, params TileInfluence[] saved)
        {
            _world = HexWorld.Restore(12345, 4, owned.Append(HexCoord.Zero), TestFacilityConfigs.BlankMap());
            Assert.That(_world.TryAddRival(s_rivalCapital, rivalTiles), Is.True);
            CreateInfluence(saved);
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

            Assert.That(_influence.GetEffectiveInfluence(s_center), Is.EqualTo((double)ownedNeighborCount));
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
            Assert.That(_influence.GetEffectiveInfluence(new HexCoord(4, 0)), Is.EqualTo(1d));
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
            Assert.That(_influence.GetEffectiveInfluence(far), Is.Zero);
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

        [Test]
        public void FacilityPlaced_NextToEmptyTile_RaisesOnlyOwnInfluence()
        {
            HexCoord neighbor = HexCoord.Direction(0);
            Start(new[] { neighbor });
            HexCoord target = neighbor + neighbor;
            Assert.That(_influence.GetEffectiveInfluence(target), Is.EqualTo(1d));

            Assert.That(_facilities.TryPlace(FacilityKind.Farm, neighbor), Is.True);
            Assert.That(_influence.GetInfluence(neighbor), Is.EqualTo(1.5d));
            Assert.That(_influence.GetEffectiveInfluence(target), Is.EqualTo(1d));
        }

        [Test]
        public void FacilityPlacedAndSold_NextToRivalTile_ChangesInfluence()
        {
            HexCoord neighbor = HexCoord.Direction(0);
            HexCoord target = neighbor + neighbor;
            StartWithRival(new[] { neighbor }, new[] { target });
            Assert.That(_influence.GetEffectiveInfluence(target), Is.EqualTo(0d));

            Assert.That(_facilities.TryPlace(FacilityKind.Farm, neighbor), Is.True);
            Assert.That(_influence.GetEffectiveInfluence(target), Is.EqualTo(0.5d));

            Assert.That(_facilities.TrySell(neighbor), Is.True);
            Assert.That(_influence.GetEffectiveInfluence(target), Is.EqualTo(0d));
        }

        [Test]
        public void CapitalUpgraded_RaisesOwnInfluenceButNotClaimSpeed()
        {
            StartAroundCenter(2);

            Assert.That(_capital.TryUpgrade(), Is.True);

            Assert.That(_influence.GetInfluence(HexCoord.Zero), Is.EqualTo(1.05d).Within(1e-9d));
            Assert.That(_influence.GetEffectiveInfluence(s_center), Is.EqualTo(2d));
        }

        [Test]
        public void Advance_EmptyTileWithStrongerRival_KeepsProgress()
        {
            HexCoord[] neighbors = s_center.Neighbors().ToArray();
            StartWithRival(neighbors.Take(2), neighbors.Skip(2).Take(3), new TileInfluence(s_center, 0.5d));

            Assert.That(_influence.GetEffectiveInfluence(s_center), Is.EqualTo(-1d));
            _influence.Advance(600d);

            Assert.That(_influence.GetProgress(s_center), Is.EqualTo(0.5d));
            Assert.That(_influence.GetRemainingSeconds(s_center), Is.EqualTo(double.PositiveInfinity));
        }

        [Test]
        public void Advance_SurroundedRivalTile_IsCaptured()
        {
            HexCoord[] neighbors = s_center.Neighbors().ToArray();
            StartWithRival(neighbors.Take(5), new[] { s_center });

            // 공격 5, 방어는 그 타일 자신의 1이다.
            Assert.That(_influence.GetEffectiveInfluence(s_center), Is.EqualTo(4d));
            _influence.Advance(240d);

            Assert.That(_world.IsOwned(s_center), Is.True);
            Assert.That(_world.GetRival(s_center), Is.Null);
        }

        [Test]
        public void Advance_SurroundedOwnedTile_IsLostToRival()
        {
            HexCoord[] neighbors = s_center.Neighbors().ToArray();
            StartWithRival(new[] { s_center }, neighbors.Take(4));
            HexCoord? lost = null;
            _world.TileLost += coord => lost = coord;

            Assert.That(_influence.GetEffectiveInfluence(s_center), Is.EqualTo(3d));
            Assert.That(_influence.GetAttacker(s_center), Is.Zero);
            _influence.Advance(480d);

            Assert.That(lost, Is.EqualTo(s_center));
            Assert.That(_world.IsOwned(s_center), Is.False);
            Assert.That(_world.GetRival(s_center), Is.Zero);
        }

        [Test]
        public void Advance_DefendedOwnedTile_RecoversToZero()
        {
            HexCoord[] neighbors = s_center.Neighbors().ToArray();
            StartWithRival(neighbors.Take(4).Append(s_center), neighbors.Skip(4), new TileInfluence(s_center, 0.5d));

            // 공격 2, 방어 5라 3만큼 되돌아간다.
            Assert.That(_influence.GetEffectiveInfluence(s_center), Is.EqualTo(-3d));
            _influence.Advance(120d);
            Assert.That(_influence.GetProgress(s_center), Is.EqualTo(0.25d).Within(1e-9d));

            _influence.Advance(600d);
            Assert.That(_influence.GetProgress(s_center), Is.Zero);
            Assert.That(_world.IsOwned(s_center), Is.True);
        }

        [Test]
        public void Advance_SurroundedCapitals_NeverChangeOwner()
        {
            _world = HexWorld.Restore(12345, 4, new[] { HexCoord.Zero, new HexCoord(3, 0) }, TestFacilityConfigs.BlankMap());
            Assert.That(_world.TryAddRival(new HexCoord(4, 0), HexCoord.Zero.Neighbors()), Is.True);
            CreateInfluence();

            Assert.That(_influence.IsContested(HexCoord.Zero), Is.False);
            Assert.That(_influence.IsContested(new HexCoord(4, 0)), Is.False);
            _influence.Advance(36000d);

            Assert.That(_world.IsOwned(HexCoord.Zero), Is.True);
            Assert.That(_world.IsRivalCapital(new HexCoord(4, 0)), Is.True);
        }
    }
}
