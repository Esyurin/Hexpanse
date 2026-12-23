using System.Collections.Generic;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 바닥 중심을 피벗으로 하고 윗면 모서리를 깎은 pointy-top 육각 기둥 메시를 만든다 (ADR-001).
    /// UV0의 x는 윗면에서 변까지의 거리, y는 옆면의 위에서부터 깊이(0~1)다.
    /// </summary>
    public static class HexPrismMesh
    {
        public const int CornerCount = 6;

        // 깎은 모서리의 너비와 높이. 크기 1 기준이다.
        private const float BevelWidth = 0.05f;
        private const float BevelHeight = 0.035f;

        public static Mesh Create(float size, float height)
        {
            var vertices = new List<Vector3>();
            var shapes = new List<Vector2>();
            AddTop(vertices, shapes, size, height);
            float sideTop = height - BevelHeight * size;
            for (int k = 0; k < CornerCount; k++)
            {
                Vector3 current = GetCorner(k, size);
                Vector3 next = GetCorner(k + 1, size);
                Vector3 up = Vector3.up * sideTop;

                // 바깥에서 볼 때 시계 방향.
                AddTriangle(vertices, current, current + up, next + up);
                AddTriangle(vertices, current, next + up, next);
                shapes.AddRange(new[] { Vector2.up, Vector2.zero, Vector2.zero, Vector2.up, Vector2.zero, Vector2.up });
            }

            var mesh = new Mesh { name = "HexPrism" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, shapes);
            mesh.SetTriangles(GetSequentialTriangles(vertices.Count), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>윗면과 깎은 모서리를 넣는다. 위에 덮는 강도 같은 모양을 쓴다.</summary>
        public static void AddTop(List<Vector3> vertices, List<Vector2> shapes, float size, float height)
        {
            float apothem = size * Mathf.Sqrt(3f) / 2f;
            float bevelWidth = BevelWidth * size;
            float innerSize = size * (apothem - bevelWidth) / apothem;
            Vector3 up = Vector3.up * height;
            Vector3 down = Vector3.up * (height - BevelHeight * size);
            var center = new Vector2(apothem, 0f);
            var inner = new Vector2(bevelWidth, 0f);
            for (int k = 0; k < CornerCount; k++)
            {
                Vector3 innerCurrent = GetCorner(k, innerSize) + up;
                Vector3 innerNext = GetCorner(k + 1, innerSize) + up;
                Vector3 outerCurrent = GetCorner(k, size) + down;
                Vector3 outerNext = GetCorner(k + 1, size) + down;

                // 위에서 볼 때 시계 방향이라 앞면이 위를 향한다.
                AddTriangle(vertices, up, innerNext, innerCurrent);
                AddTriangle(vertices, innerCurrent, innerNext, outerNext);
                AddTriangle(vertices, innerCurrent, outerNext, outerCurrent);
                shapes.AddRange(new[] { center, inner, inner, inner, inner, Vector2.zero, inner, Vector2.zero, Vector2.zero });
            }
        }

        // 면마다 꼭짓점을 따로 둬 노멀을 분리한다.
        public static void AddTriangle(List<Vector3> vertices, Vector3 a, Vector3 b, Vector3 c)
        {
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }

        public static int[] GetSequentialTriangles(int vertexCount)
        {
            var triangles = new int[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                triangles[i] = i;
            }

            return triangles;
        }

        /// <summary>꼭짓점의 자리. HexCoord의 방향 k를 향한 변은 꼭짓점 k와 k + 1 사이다.</summary>
        public static Vector3 GetCorner(int index, float size)
        {
            float angle = (60f * index - 30f) * Mathf.Deg2Rad;
            return new Vector3(size * Mathf.Cos(angle), 0f, size * Mathf.Sin(angle));
        }
    }
}
