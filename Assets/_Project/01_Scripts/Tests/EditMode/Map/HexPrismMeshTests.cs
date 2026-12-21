using Hexpanse.Game.Map;
using NUnit.Framework;
using UnityEngine;

namespace Hexpanse.Tests.EditMode.Map
{
    public sealed class HexPrismMeshTests
    {
        private const float Size = 1f;
        private const float Height = 0.3f;
        private const float Tolerance = 1e-4f;

        private Mesh _mesh;

        [SetUp]
        public void SetUp()
        {
            _mesh = HexPrismMesh.Create(Size, Height);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void Create_Has18Triangles()
        {
            Assert.That(_mesh.triangles.Length, Is.EqualTo(18 * 3));
        }

        [Test]
        public void Create_EveryTriangleFacesOutward()
        {
            Vector3[] vertices = _mesh.vertices;
            int[] triangles = _mesh.triangles;

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 b = vertices[triangles[i + 1]];
                Vector3 c = vertices[triangles[i + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a);

                bool isTop = Mathf.Approximately(a.y, Height)
                    && Mathf.Approximately(b.y, Height)
                    && Mathf.Approximately(c.y, Height);
                Vector3 center = (a + b + c) / 3f;
                Vector3 outward = isTop ? Vector3.up : new Vector3(center.x, 0f, center.z);

                Assert.That(Vector3.Dot(normal, outward), Is.GreaterThan(0f), $"triangle {i / 3}");
            }
        }

        [Test]
        public void Create_BoundsSpanGroundToHeight()
        {
            Bounds bounds = _mesh.bounds;

            Assert.That(bounds.min.y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(bounds.max.y, Is.EqualTo(Height).Within(Tolerance));
            Assert.That(bounds.max.x, Is.EqualTo(Size * Mathf.Sqrt(3f) / 2f).Within(Tolerance));
            Assert.That(bounds.max.z, Is.EqualTo(Size).Within(Tolerance));
        }
    }
}
