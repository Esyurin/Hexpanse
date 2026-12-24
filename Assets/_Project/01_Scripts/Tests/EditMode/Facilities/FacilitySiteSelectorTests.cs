using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    public sealed class FacilitySiteSelectorTests
    {
        private HexWorld _world;
        private ResourceDevelopment _development;
        private NationFacilities _facilities;
        private FacilitySiteSelector _selector;

        private void Start(MapConfig map, IEnumerable<HexCoord> owned, params PlacedFacility[] placed)
        {
            StartWith(HexWorld.Restore(12345, 6, owned.Append(HexCoord.Zero), map), placed);
        }

        private void StartWith(HexWorld world, params PlacedFacility[] placed)
        {
            _world = world;
            var economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), 0d, 1e9d, TestMaterials.Plenty());
            _development = new ResourceDevelopment(_world, economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _facilities = new NationFacilities(_world, economy, _development, TestCapitals.CreateFullyUnlocked(economy), TestFacilityConfigs.Default(), placed);
            _selector = new FacilitySiteSelector(_world, _development, _facilities);
        }

        private static IEnumerable<HexCoord> Disc(int radius)
        {
            for (int q = -radius; q <= radius; q++)
            {
                for (int r = -radius; r <= radius; r++)
                {
                    var coord = new HexCoord(q, r);
                    if (coord.DistanceTo(HexCoord.Zero) <= radius)
                    {
                        yield return coord;
                    }
                }
            }
        }

        // 산과 강이 없는 지도.
        private static MapConfig FlatMap(params ResourceSpawnRule[] rules)
        {
            return new MapConfig(4, rules, TerrainConfig.None);
        }

        private static MapConfig TerrainMap()
        {
            return new MapConfig(4, Array.Empty<ResourceSpawnRule>(), new TerrainConfig(0.68d, 0.06d));
        }

        private static bool TouchesCapital(HexCoord coord)
        {
            return coord.DistanceTo(HexCoord.Zero) == 1;
        }

        [Test]
        public void GetBestTiles_WithoutPlaceableTile_IsEmpty()
        {
            Start(FlatMap(), Array.Empty<HexCoord>());

            Assert.That(_selector.GetBestTiles(FacilityKind.Farm), Is.Empty);
        }

        [Test]
        public void GetBestTiles_Temple_PicksTilesNextToCapital()
        {
            Start(FlatMap(), Disc(2));

            Assert.That(_selector.GetBestTiles(FacilityKind.Temple), Is.EquivalentTo(HexCoord.Zero.Neighbors()));
        }

        // 수도 옆은 신전이 두 배로 일하는 자리라 비워 둔다.
        [Test]
        public void GetBestTiles_FirstFarm_LeavesTempleSites()
        {
            Start(FlatMap(), Disc(2));

            Assert.That(_selector.GetBestTiles(FacilityKind.Farm).Any(TouchesCapital), Is.False);
        }

        [Test]
        public void GetBestTiles_NextFarm_TouchesBothFarms()
        {
            var first = new HexCoord(2, 0);
            var second = new HexCoord(3, -1);
            Start(FlatMap(), Disc(3), new PlacedFacility(first, FacilityKind.Farm), new PlacedFacility(second, FacilityKind.Farm));

            IReadOnlyList<HexCoord> tiles = _selector.GetBestTiles(FacilityKind.Farm);

            Assert.That(tiles, Is.Not.Empty);
            Assert.That(tiles.All(coord => coord.DistanceTo(first) == 1 && coord.DistanceTo(second) == 1), Is.True);
        }

        // 이웃에게 주는 보너스도 센다. 광산은 대장간 옆이 좋다.
        [Test]
        public void GetBestTiles_MineWithSmithy_TouchesSmithy()
        {
            var smithy = new HexCoord(3, 0);
            Start(FlatMap(), Disc(3), new PlacedFacility(smithy, FacilityKind.Smithy));

            Assert.That(_selector.GetBestTiles(FacilityKind.Mine).All(coord => coord.DistanceTo(smithy) == 1), Is.True);
        }

        [TestCase(FacilityKind.Quarry, TerrainKind.Mountain)]
        [TestCase(FacilityKind.Mine, TerrainKind.Mountain)]
        [TestCase(FacilityKind.Fishery, TerrainKind.River)]
        public void GetBestTiles_WithFavoredTerrain_PicksIt(FacilityKind kind, TerrainKind terrain)
        {
            Start(TerrainMap(), Disc(5));
            Assert.That(_facilities.GetPlaceableTiles().Any(coord => _world.GetTerrain(coord) == terrain), Is.True);

            Assert.That(_selector.GetBestTiles(kind).All(coord => _world.GetTerrain(coord) == terrain), Is.True);
        }

        // 벌목장은 지형 보너스가 없으므로 산과 강을 남겨 둔다.
        [Test]
        public void GetBestTiles_WithoutTerrainBonus_LeavesTerrainToOthers()
        {
            Start(TerrainMap(), Disc(5));

            Assert.That(_selector.GetBestTiles(FacilityKind.Lumberyard).All(coord => _world.GetTerrain(coord) == TerrainKind.Plain), Is.True);
        }

        // 자원은 링 2에만 있다. 시장은 자원 타일이 가장 많이 닿는 자리를 고른다.
        [Test]
        public void GetBestTiles_Market_TouchesMostResources()
        {
            Start(FlatMap(new ResourceSpawnRule(2, 2, ResourceTier.Tier2, 0.5d, 0)), Disc(4));
            int Count(HexCoord coord)
            {
                return coord.Neighbors().Count(neighbor => _world.IsOwned(neighbor) && _world.TryGetTile(neighbor, out ResourceTier tier) && tier != ResourceTier.None);
            }

            HexCoord[] outer = _facilities.GetPlaceableTiles().Where(coord => !TouchesCapital(coord)).ToArray();
            int most = outer.Max(Count);

            Assert.That(most, Is.GreaterThan(1));
            Assert.That(_selector.GetBestTiles(FacilityKind.Market).All(coord => Count(coord) >= most), Is.True);
        }

        // 두 자원이 똑같이 좋으면 이미 개발한 쪽을 고른다.
        [Test]
        public void GetBestTiles_EquallyGoodSites_PrefersDevelopedResource()
        {
            Start(FlatMap(new ResourceSpawnRule(2, 2, ResourceTier.Tier2, 0.5d, 0)), Disc(4));
            IReadOnlyList<HexCoord> before = _selector.GetBestTiles(FacilityKind.Market);
            HexCoord resource = before[0].Neighbors().First(coord => _development.TryGetNextLevel(coord, out _));
            Assert.That(_development.TryDevelop(resource), Is.True);

            IReadOnlyList<HexCoord> after = _selector.GetBestTiles(FacilityKind.Market);

            Assert.That(after, Is.SubsetOf(before));
            Assert.That(after.All(coord => coord.DistanceTo(resource) == 1), Is.True);
        }

        // 다른 국가와 닿은 쪽이 국경의 다른 곳보다 먼저다.
        [Test]
        public void GetBestTiles_Fortress_PicksRivalBorder()
        {
            HexWorld world = HexWorld.Restore(12345, 6, Disc(3), FlatMap());
            var capital = new HexCoord(5, 0);
            Assert.That(world.TryAddRival(capital, Enumerable.Range(-3, 4).Select(r => new HexCoord(4, r))), Is.True);
            StartWith(world);

            IReadOnlyList<HexCoord> tiles = _selector.GetBestTiles(FacilityKind.Fortress);

            Assert.That(tiles, Is.Not.Empty);
            Assert.That(tiles.All(coord => coord.DistanceTo(capital) <= 3), Is.True);
        }

        // 빼앗기면 자동 옵션이 멈추므로 안쪽에 놓되, 신전에 좋은 수도 옆은 비워 둔다.
        [Test]
        public void GetBestTiles_AutomationFacility_StaysInsideAndLeavesTempleSites()
        {
            Start(FlatMap(), Disc(3));

            IReadOnlyList<HexCoord> tiles = _selector.GetBestTiles(FacilityKind.Outpost);

            Assert.That(tiles, Is.Not.Empty);
            Assert.That(tiles.All(coord => coord.DistanceTo(HexCoord.Zero) == 2), Is.True);
        }

        // 피라미드는 어디에 지어도 효과가 같으므로 아까운 자리만 피한다.
        [Test]
        public void GetBestTiles_Pyramid_LeavesTempleSites()
        {
            Start(FlatMap(), Disc(2));

            Assert.That(_selector.GetBestTiles(FacilityKind.Pyramid).Any(TouchesCapital), Is.False);
        }
    }
}
