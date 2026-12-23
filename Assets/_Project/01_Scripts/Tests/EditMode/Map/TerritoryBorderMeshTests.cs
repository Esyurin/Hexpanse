using System.Linq;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Map;
using NUnit.Framework;
using UnityEngine;

namespace Hexpanse.Tests.EditMode.Map
{
    public sealed class TerritoryBorderMeshTests
    {
        private const float TileHeight = 0.3f;
        private const int VerticesPerEdge = 18;

        // 타일의 자리로 옮긴 윗면의 꼭짓점.
        private static Vector3[] GetTopVertices(int mask, HexCoord coord)
        {
            Mesh mesh = TerritoryBorderMesh.Create(mask, 1f, TileHeight);
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Object.DestroyImmediate(mesh);
            return vertices.Where((_, index) => normals[index].y > 0.5f).Select(vertex => vertex + HexLayout.ToWorld(coord, 1f)).ToArray();
        }

        [TestCase(0b000001, 1)]
        [TestCase(0b010101, 3)]
        [TestCase(0b111111, 6)]
        public void Create_WithMask_AddsStripPerOuterEdge(int mask, int edgeCount)
        {
            Mesh mesh = TerritoryBorderMesh.Create(mask, 1f, TileHeight);

            Assert.That(mesh.vertexCount, Is.EqualTo(edgeCount * VerticesPerEdge));
            Assert.That(mesh.bounds.max.y, Is.GreaterThan(TileHeight));
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Create_ForEachDirection_FacesThatNeighbor([NUnit.Framework.Range(0, 5)] int direction)
        {
            Vector3[] vertices = GetTopVertices(1 << direction, HexCoord.Zero);
            Vector3 neighbor = HexLayout.ToWorld(HexCoord.Direction(direction), 1f).normalized;

            // 변까지의 거리는 0.866이고 띠는 그 안쪽 0.13까지다. 윗면이 위를 향해야 법선으로 골라진다.
            Assert.That(vertices, Has.Length.EqualTo(6));
            Assert.That(vertices.Min(vertex => Vector3.Dot(vertex, neighbor)), Is.EqualTo(0.736f).Within(1e-3f));
            Assert.That(vertices.Max(vertex => Vector3.Dot(vertex, neighbor)), Is.EqualTo(0.866f).Within(1e-3f));
        }

        [Test]
        public void Create_ForAdjacentOwnedTiles_ConnectsStrips()
        {
            // 서로 맞닿은 변(0과 3)만 안쪽이다.
            Vector3[] left = GetTopVertices(0b111110, HexCoord.Zero);
            Vector3[] right = GetTopVertices(0b110111, HexCoord.Direction(0));

            // 맞닿은 변의 양 끝에서 바깥 모서리와 안쪽 모서리가 하나씩 만난다.
            int shared = left.Distinct().Count(vertex => right.Any(other => Vector3.Distance(vertex, other) < 1e-4f));
            Assert.That(shared, Is.EqualTo(4));
        }
    }
}
