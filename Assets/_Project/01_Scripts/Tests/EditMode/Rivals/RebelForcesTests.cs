using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Domain.Rivals;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Rivals
{
    public sealed class RebelForcesTests
    {
        private static readonly HexCoord s_east = new(1, 0);

        private HexWorld _world;
        private NationFacilities _facilities;
        private TerritoryInfluence _influence;
        private TileEvents _events;
        private RebelForces _rebels;

        // 사건은 언제나 반란이고, 후보 중 첫 타일을 고른다. 첫 후보는 저장된 순서의 첫 타일이다.
        private void Start(IEnumerable<HexCoord> owned, IEnumerable<HexCoord> rebelTiles, params PlacedFacility[] facilities)
        {
            _world = HexWorld.Restore(12345, 4, owned.Append(HexCoord.Zero), TestFacilityConfigs.BlankMap());
            _world.AddRebelTiles(rebelTiles);
            var economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), 0d, 0d, TestMaterials.Plenty());
            var development = new ResourceDevelopment(_world, economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            NationCapital capital = TestCapitals.CreateFullyUnlocked(economy);
            _facilities = new NationFacilities(_world, economy, development, capital, TestFacilityConfigs.Default(), facilities);
            _influence = new TerritoryInfluence(
                _world, new InfluenceConfig(60d, 2d, 1d, 0d, 0d, 0d, 1d, 1d, 0.25d, 0.5d), _facilities, capital, Array.Empty<TileInfluence>());
            var rebellion = new RebellionConfig(1d, 1, 60d);
            _events = new TileEvents(_world, economy, _facilities, new TileEventConfig(60d, 30d, 20d, 20d, 0d, 1, rebellion), _ => 0, () => 0d);
            _rebels = new RebelForces(_world, _influence, _events, rebellion, _ => 0);
        }

        private HexCoord[] GetRebelTiles()
        {
            return _world.GetRivalTiles(HexWorld.Rebels).ToArray();
        }

        private void IgnoreRebellion()
        {
            _events.Advance(60d);
            Assert.That(_events.ActiveKind, Is.EqualTo(TileEventKind.Rebellion));
            _events.Advance(30d);
        }

        [Test]
        public void Rebellion_WhenIgnored_TakesTileWithItsFacility()
        {
            Start(new[] { s_east }, Array.Empty<HexCoord>(), new PlacedFacility(s_east, FacilityKind.Farm));
            var lost = new List<HexCoord>();
            _world.TileLost += lost.Add;

            IgnoreRebellion();

            Assert.That(lost, Is.EqualTo(new[] { s_east }));
            Assert.That(_world.IsOwned(s_east), Is.False);
            Assert.That(_world.GetRival(s_east), Is.EqualTo(HexWorld.Rebels));
            Assert.That(_world.IsRivalCapital(s_east), Is.False);
            Assert.That(_facilities.GetPlacedFacilities(), Is.Empty);
        }

        // 내 타일과 빈 타일을 가리지 않고 주변 6칸이 함께 넘어간다.
        [Test]
        public void Rebellion_WhenIgnored_TakesEveryNeighbor()
        {
            var center = new HexCoord(2, 0);
            Start(new[] { center, s_east, new HexCoord(3, -1) }, Array.Empty<HexCoord>());

            IgnoreRebellion();

            Assert.That(GetRebelTiles(), Is.EquivalentTo(center.Neighbors().Append(center)));
            Assert.That(_world.OwnedTiles, Is.EquivalentTo(new[] { HexCoord.Zero }));
        }

        [Test]
        public void Rebellion_WhenIgnored_SkipsProtectedNeighbors()
        {
            HexCoord[] neighbors = s_east.Neighbors().Where(coord => coord != HexCoord.Zero).ToArray();
            Start(new[] { s_east, neighbors[0] }, Array.Empty<HexCoord>());
            _influence.Hold(neighbors[0], 300d);
            Assert.That(_world.TryAddRival(neighbors[1], Array.Empty<HexCoord>()), Is.True);

            IgnoreRebellion();

            Assert.That(GetRebelTiles(), Is.EquivalentTo(neighbors.Skip(2).Append(s_east)));
            Assert.That(_world.OwnedTiles, Is.EquivalentTo(new[] { HexCoord.Zero, neighbors[0] }));
            Assert.That(_world.GetRival(neighbors[1]), Is.EqualTo(0));
        }

        [Test]
        public void Rebellion_OnHeldTile_TakesNothing()
        {
            Start(new[] { s_east }, Array.Empty<HexCoord>());
            _influence.Hold(s_east, 300d);

            IgnoreRebellion();

            Assert.That(_world.IsOwned(s_east), Is.True);
            Assert.That(GetRebelTiles(), Is.Empty);
        }

        [Test]
        public void Advance_EveryInterval_TakesOneConnectedTile()
        {
            Start(Array.Empty<HexCoord>(), new[] { new HexCoord(3, 0) });

            _rebels.Advance(59d);
            Assert.That(GetRebelTiles(), Has.Length.EqualTo(1));
            _rebels.Advance(1d);
            Assert.That(GetRebelTiles(), Has.Length.EqualTo(2));

            _rebels.Advance(600d);
            HexCoord[] tiles = GetRebelTiles();
            Assert.That(tiles, Has.Length.EqualTo(12));
            Assert.That(tiles.All(tile => tile.Neighbors().Any(tiles.Contains)), Is.True);
            Assert.That(tiles, Has.No.Member(HexCoord.Zero));
        }

        [Test]
        public void Advance_AfterFirstUprising_WaitsFullInterval()
        {
            Start(new[] { s_east }, Array.Empty<HexCoord>());
            _rebels.Advance(59d);

            IgnoreRebellion();
            _rebels.Advance(59d);
            Assert.That(GetRebelTiles(), Has.Length.EqualTo(6));

            _rebels.Advance(1d);
            Assert.That(GetRebelTiles(), Has.Length.EqualTo(7));
        }

        [Test]
        public void Advance_SurroundedByProtectedTiles_TakesNothing()
        {
            // (1, 0)의 이웃을 수도, 고정한 내 타일, 다른 국가의 타일로만 채운다.
            HexCoord[] neighbors = s_east.Neighbors().Where(coord => coord != HexCoord.Zero).ToArray();
            Start(neighbors.Take(3), new[] { s_east });
            foreach (HexCoord coord in neighbors.Take(3))
            {
                _influence.Hold(coord, 300d);
            }

            Assert.That(_world.TryAddRival(neighbors[3], neighbors.Skip(4)), Is.True);

            _rebels.Advance(120d);

            Assert.That(GetRebelTiles(), Is.EqualTo(new[] { s_east }));
        }

        [Test]
        public void Advance_NextToMyTile_CanTakeIt()
        {
            HexCoord first = s_east.Neighbors().First(coord => coord != HexCoord.Zero);
            Start(s_east.Neighbors(), new[] { s_east });

            _rebels.Advance(60d);

            Assert.That(GetRebelTiles(), Is.EquivalentTo(new[] { s_east, first }));
            Assert.That(_world.IsOwned(first), Is.False);
        }

        [Test]
        public void Influence_AroundRebels_CapturesThemBack()
        {
            Start(s_east.Neighbors(), new[] { s_east });
            Assert.That(_influence.GetEffectiveInfluence(s_east), Is.EqualTo(5d));

            _influence.Advance(_influence.GetRemainingSeconds(s_east));

            Assert.That(_world.IsOwned(s_east), Is.True);
            Assert.That(GetRebelTiles(), Is.Empty);
        }

        [Test]
        public void Influence_OfRebels_AttacksMyTile()
        {
            Start(new[] { s_east }, s_east.Neighbors().Where(coord => coord != HexCoord.Zero));

            Assert.That(_influence.GetAttacker(s_east), Is.EqualTo(HexWorld.Rebels));
            Assert.That(_influence.IsAtRisk(s_east), Is.True);
        }

        [Test]
        public void AddRebelTiles_OnOwnedTile_SkipsIt()
        {
            Start(new[] { s_east }, new[] { s_east, new HexCoord(2, 0) });

            Assert.That(GetRebelTiles(), Is.EqualTo(new[] { new HexCoord(2, 0) }));
            Assert.That(_world.GetExpandableTiles(), Has.No.Member(new HexCoord(2, 0)));
        }
    }
}
