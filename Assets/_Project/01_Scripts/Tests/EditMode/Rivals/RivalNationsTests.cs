using System;
using System.Linq;
using Hexpanse.Domain.Map;
using Hexpanse.Domain.Rivals;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Rivals
{
    public sealed class RivalNationsTests
    {
        private static readonly RivalConfig s_config = new(2, 8, 30d, 5);

        private static HexWorld CreateWorld(int seed = 12345)
        {
            return HexWorld.CreateNew(seed, TestFacilityConfigs.BlankMap());
        }

        private static RivalNations Create(HexWorld world, params RivalTerritory[] saved)
        {
            return new RivalNations(world, s_config, saved, _ => 0);
        }

        [Test]
        public void Create_WithoutSave_PlacesSameSeparatedCapitalsForSameSeed()
        {
            HexWorld world = CreateWorld();
            Create(world);
            HexWorld other = CreateWorld();
            Create(other);

            Assert.That(world.RivalCapitals, Has.Count.EqualTo(2));
            Assert.That(world.RivalCapitals, Is.EqualTo(other.RivalCapitals));
            Assert.That(world.RivalCapitals.Select(capital => capital.DistanceTo(HexCoord.Zero)), Is.All.EqualTo(8));
            Assert.That(world.RivalCapitals[0].DistanceTo(world.RivalCapitals[1]), Is.GreaterThanOrEqualTo(8));
        }

        [Test]
        public void Create_WithWideTerritory_PlacesOutsideIt()
        {
            HexWorld world = HexWorld.Restore(1, 12, HexCoord.Range(HexCoord.Zero, 10), TestFacilityConfigs.BlankMap());

            Create(world);

            Assert.That(world.RivalCapitals.Select(capital => capital.DistanceTo(HexCoord.Zero)), Is.All.EqualTo(14));
        }

        [Test]
        public void Advance_EveryInterval_GrowsConnectedUntilLimit()
        {
            HexWorld world = CreateWorld();
            RivalNations rivals = Create(world);

            rivals.Advance(29d);
            Assert.That(world.GetRivalTiles(0).Count(), Is.EqualTo(1));
            rivals.Advance(1d);
            Assert.That(world.GetRivalTiles(0).Count(), Is.EqualTo(2));

            rivals.Advance(3000d);
            foreach (RivalTerritory territory in rivals.GetTerritories())
            {
                Assert.That(territory.Tiles.Count, Is.EqualTo(5));
                Assert.That(territory.Tiles.All(coord => coord.Neighbors().Any(territory.Tiles.Contains)), Is.True);
            }
        }

        [Test]
        public void GetTerritories_ThenRestore_KeepsTiles()
        {
            HexWorld world = CreateWorld();
            RivalNations rivals = Create(world);
            rivals.Advance(90d);
            RivalTerritory[] saved = rivals.GetTerritories();

            HexWorld restored = CreateWorld();
            Create(restored, saved);

            Assert.That(restored.RivalCapitals, Is.EqualTo(world.RivalCapitals));
            Assert.That(restored.GetRivalTiles(0), Is.EquivalentTo(world.GetRivalTiles(0)));
            Assert.That(restored.GetRivalTiles(1), Is.EquivalentTo(world.GetRivalTiles(1)));
        }

        [Test]
        public void Create_WithOverlappingSave_KeepsPlayerTiles()
        {
            HexWorld world = CreateWorld();

            Create(world, new RivalTerritory(new HexCoord(2, 0), new[] { new HexCoord(2, 0), new HexCoord(1, 0), HexCoord.Zero }));

            Assert.That(world.IsOwned(HexCoord.Zero), Is.True);
            Assert.That(world.GetRival(HexCoord.Zero), Is.Null);
            Assert.That(world.GetRival(new HexCoord(1, 0)), Is.Zero);
        }

        [Test]
        public void TryClaim_RivalTile_IsRejectedAndNotExpandable()
        {
            HexWorld world = CreateWorld();
            var rivalTile = new HexCoord(1, 0);
            Create(world, new RivalTerritory(new HexCoord(2, 0), new[] { rivalTile }));

            Assert.That(world.TryClaim(rivalTile), Is.False);
            Assert.That(world.GetExpandableTiles().Count, Is.EqualTo(5));
            Assert.That(world.GetExpandableTiles(), Has.No.Member(rivalTile));
        }

        [TestCase(-1, 8, 30d, 5, "count")]
        [TestCase(2, 0, 30d, 5, "distance")]
        [TestCase(2, 8, 0d, 5, "claimSeconds")]
        [TestCase(2, 8, double.PositiveInfinity, 5, "claimSeconds")]
        [TestCase(2, 8, 30d, 0, "maxTiles")]
        public void CreateConfig_WithInvalidValue_Throws(int count, int distance, double claimSeconds, int maxTiles, string expectedParamName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new RivalConfig(count, distance, claimSeconds, maxTiles));

            Assert.That(exception.ParamName, Is.EqualTo(expectedParamName));
        }
    }
}
