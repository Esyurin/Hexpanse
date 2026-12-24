using Hexpanse.Domain.Map;
using Hexpanse.Game.Map;
using NUnit.Framework;
using UnityEngine;

namespace Hexpanse.Tests.EditMode.Map
{
    public sealed class MinimapLayoutTests
    {
        [TestCase(4, 1f)]
        [TestCase(12, 1.5f)]
        public void ToNormalized_ForEveryTile_StaysInsideAndReturnsSameTile(int radius, float tileSize)
        {
            var layout = new MinimapLayout(radius, tileSize);
            foreach (HexCoord coord in HexCoord.Range(HexCoord.Zero, radius))
            {
                Vector2 normalized = layout.ToNormalized(HexLayout.ToWorld(coord, tileSize));

                Assert.That(normalized.x, Is.InRange(0f, 1f));
                Assert.That(normalized.y, Is.InRange(0f, 1f));
                Assert.That(layout.ToCoord(normalized), Is.EqualTo(coord));
            }
        }

        [Test]
        public void ToGround_AtCenter_ReturnsCapital()
        {
            var layout = new MinimapLayout(6, 1f);

            Assert.That(layout.ToGround(new Vector2(0.5f, 0.5f)), Is.EqualTo(Vector3.zero));
            Assert.That(layout.ToNormalized(Vector3.zero), Is.EqualTo(new Vector2(0.5f, 0.5f)));
        }

        [Test]
        public void ToNormalized_TowardNorthEast_IncreasesBothAxes()
        {
            Vector2 normalized = new MinimapLayout(4, 1f).ToNormalized(new Vector3(1f, 0f, 2f));

            Assert.That(normalized.x, Is.GreaterThan(0.5f));
            Assert.That(normalized.y, Is.GreaterThan(normalized.x));
        }
    }
}
