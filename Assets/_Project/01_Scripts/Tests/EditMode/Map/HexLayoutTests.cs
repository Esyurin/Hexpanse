using Hexpanse.Domain.Map;
using Hexpanse.Game.Map;
using NUnit.Framework;
using UnityEngine;

namespace Hexpanse.Tests.EditMode.Map
{
    public sealed class HexLayoutTests
    {
        private const float Size = 1f;
        private const float Tolerance = 1e-4f;

        [Test]
        public void FromWorld_RoundTripsEveryCoordWithinRadius6()
        {
            foreach (HexCoord coord in HexCoord.Range(HexCoord.Zero, 6))
            {
                Vector3 world = HexLayout.ToWorld(coord, Size);

                Assert.That(HexLayout.FromWorld(world, Size), Is.EqualTo(coord));
            }
        }

        [Test]
        public void ToWorld_SameRForSameRowAndDifferentRForDifferentRow()
        {
            Vector3 origin = HexLayout.ToWorld(new HexCoord(0, 0), Size);
            Vector3 east = HexLayout.ToWorld(new HexCoord(1, 0), Size);
            Vector3 nextRow = HexLayout.ToWorld(new HexCoord(0, 1), Size);

            Assert.That(east.z, Is.EqualTo(origin.z).Within(Tolerance));
            Assert.That(nextRow.z, Is.Not.EqualTo(origin.z).Within(Tolerance));
        }

        [TestCase(0, 0), TestCase(2, -1), TestCase(-3, 2)]
        public void ToWorld_NeighborCentersAreSqrt3TimesSizeApart(int q, int r)
        {
            var coord = new HexCoord(q, r);
            Vector3 center = HexLayout.ToWorld(coord, Size);

            foreach (HexCoord neighbor in coord.Neighbors())
            {
                float distance = Vector3.Distance(center, HexLayout.ToWorld(neighbor, Size));

                Assert.That(distance, Is.EqualTo(Size * Mathf.Sqrt(3f)).Within(Tolerance));
            }
        }

        [TestCase(0, 0), TestCase(2, -1), TestCase(-3, 2)]
        public void FromWorld_PointJustInsideEdge_ReturnsSameCoord(int q, int r)
        {
            var coord = new HexCoord(q, r);
            Vector3 center = HexLayout.ToWorld(coord, Size);

            foreach (HexCoord neighbor in coord.Neighbors())
            {
                Vector3 point = Vector3.Lerp(center, HexLayout.ToWorld(neighbor, Size), 0.49f);

                Assert.That(HexLayout.FromWorld(point, Size), Is.EqualTo(coord));
                Assert.That(HexLayout.FromWorld(point, Size), Is.EqualTo(coord));
            }
        }

        [Test]
        public void ToWorld_CapitalIsAtOrigin()
        {
            Vector3 capital = HexLayout.ToWorld(HexCoord.Zero, Size);

            Assert.That(capital.magnitude, Is.EqualTo(0f).Within(Tolerance));
        }
    }
}
