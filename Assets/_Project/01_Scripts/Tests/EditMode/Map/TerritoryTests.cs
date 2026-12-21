using System.Collections.Generic;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class TerritoryTests
    {
        private const int Seed = 12345;

        // S-25 / FR-011, EC-003
        [Test]
        public void GetExpandable_ExcludesTilesOutsideMap()
        {
            var map = new HexMap(Seed, TestMapConfigs.Default());
            Territory territory = CreateLineToEdge();

            IReadOnlyCollection<HexCoord> expandable = territory.GetExpandable(map);

            Assert.That(expandable.Count, Is.EqualTo(11));
            Assert.That(expandable, Has.No.Member(new HexCoord(5, 0)));
            Assert.That(expandable, Has.No.Member(new HexCoord(5, -1)));
            Assert.That(expandable, Has.No.Member(new HexCoord(4, 1)));
            Assert.That(expandable, Has.Member(new HexCoord(4, -1)));
            Assert.That(expandable, Has.Member(new HexCoord(3, 1)));
            foreach (HexCoord coord in expandable)
            {
                Assert.That(coord.DistanceTo(HexCoord.Zero), Is.LessThanOrEqualTo(4), coord.ToString());
                Assert.That(territory.IsOwned(coord), Is.False, coord.ToString());
            }
        }

        // S-26 / FR-011, EC-001~003
        [Test]
        public void CanExpandTo_ChecksMapOwnershipAndAdjacency()
        {
            var map = new HexMap(Seed, TestMapConfigs.Default());
            Territory territory = CreateLineToEdge();

            Assert.That(territory.CanExpandTo(new HexCoord(5, 0), map), Is.False);
            Assert.That(territory.CanExpandTo(new HexCoord(4, 0), map), Is.False);
            Assert.That(territory.CanExpandTo(new HexCoord(0, -3), map), Is.False);
            Assert.That(territory.CanExpandTo(new HexCoord(4, -1), map), Is.True);
        }

        private static Territory CreateLineToEdge()
        {
            var territory = new Territory(HexCoord.Zero);
            for (int q = 1; q <= 4; q++)
            {
                territory.Add(new HexCoord(q, 0));
            }

            return territory;
        }
    }
}
