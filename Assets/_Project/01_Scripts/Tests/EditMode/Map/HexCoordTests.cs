using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class HexCoordTests
    {
        private static readonly HexCoord[] s_samples =
        {
            new HexCoord(0, 0), new HexCoord(3, -1), new HexCoord(-2, 5), new HexCoord(-7, -4),
        };

        // S-01 / AC-001
        [Test]
        public void Cube_SumsToZero_AndRoundTrips()
        {
            foreach (HexCoord coord in s_samples)
            {
                Assert.That(coord.Q + coord.R + coord.S, Is.EqualTo(0), coord.ToString());
                Assert.That(new HexCoord(coord.Q, coord.R), Is.EqualTo(coord));
            }
        }

        // S-02 / AC-002
        [TestCase(0, 0)]
        [TestCase(2, -3)]
        public void Neighbors_AreSixDistinctAtDistanceOne(int q, int r)
        {
            var center = new HexCoord(q, r);
            IReadOnlyList<HexCoord> neighbors = center.Neighbors();

            Assert.That(neighbors.Count, Is.EqualTo(6));
            Assert.That(neighbors.Distinct().Count(), Is.EqualTo(6));
            Assert.That(neighbors.All(n => center.DistanceTo(n) == 1), Is.True);
            Assert.That(neighbors[0], Is.EqualTo(new HexCoord(q + 1, r)));
        }

        // S-03 / AC-003
        [TestCase(0, 0, 2, -1, 2)]
        [TestCase(0, 0, 3, -3, 3)]
        [TestCase(1, 2, -2, 0, 5)]
        [TestCase(4, -2, 4, -2, 0)]
        public void DistanceTo_IsSymmetricAndMatchesExpected(int aq, int ar, int bq, int br, int expected)
        {
            var a = new HexCoord(aq, ar);
            var b = new HexCoord(bq, br);

            Assert.That(a.DistanceTo(b), Is.EqualTo(expected));
            Assert.That(b.DistanceTo(a), Is.EqualTo(expected));
        }

        // S-04 / AC-004
        [TestCase(0, 0)]
        [TestCase(1, -2)]
        public void Ring_HasSixKCoordsAllAtDistanceK(int q, int r)
        {
            var center = new HexCoord(q, r);
            Assert.That(HexCoord.Ring(center, 0), Is.EqualTo(new[] { center }));

            for (int k = 1; k <= 6; k++)
            {
                IReadOnlyList<HexCoord> ring = HexCoord.Ring(center, k);
                Assert.That(ring.Count, Is.EqualTo(6 * k), $"k={k}");
                Assert.That(ring.Distinct().Count(), Is.EqualTo(6 * k), $"k={k}");
                Assert.That(ring.All(c => center.DistanceTo(c) == k), Is.True, $"k={k}");
            }
        }

        [Test]
        public void Ring_StartsAtDirectionFour()
        {
            Assert.That(HexCoord.Ring(HexCoord.Zero, 1)[0], Is.EqualTo(new HexCoord(-1, 1)));
            Assert.That(HexCoord.Ring(new HexCoord(1, -2), 1)[0], Is.EqualTo(new HexCoord(0, -1)));
        }

        // S-05 / AC-005
        [TestCase(0, 1)]
        [TestCase(1, 7)]
        [TestCase(2, 19)]
        [TestCase(3, 37)]
        [TestCase(4, 61)]
        [TestCase(5, 91)]
        [TestCase(6, 127)]
        public void Range_CountIsHexNumber(int radius, int expected)
        {
            IReadOnlyList<HexCoord> range = HexCoord.Range(HexCoord.Zero, radius);

            Assert.That(range.Count, Is.EqualTo(expected));
            Assert.That(range.Distinct().Count(), Is.EqualTo(expected));
            Assert.That(range.All(c => HexCoord.Zero.DistanceTo(c) <= radius), Is.True);
        }
    }
}
