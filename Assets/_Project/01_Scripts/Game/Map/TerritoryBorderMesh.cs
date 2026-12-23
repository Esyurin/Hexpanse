using System.Collections.Generic;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 타일의 변 가운데 나라의 바깥을 향한 변에만 세우는 낮은 띠 모양의 메시를 만든다. 피벗은 타일의 바닥 중심이다.
    /// </summary>
    public static class TerritoryBorderMesh
    {
        // 크기 1 기준이다. 타일 사이의 틈 가운데부터 안쪽으로 그린다.
        private const float Width = 0.13f;
        private const float RaisedHeight = 0.05f;
        private const float SideDepth = 0.12f;

        /// <param name="mask">바깥을 향한 변의 비트. 비트의 순서는 HexCoord의 방향과 같다.</param>
        public static Mesh Create(int mask, float size, float tileHeight)
        {
            var vertices = new List<Vector3>();
            Vector3 top = Vector3.up * (tileHeight + (RaisedHeight * size));
            Vector3 bottom = Vector3.up * (tileHeight - (SideDepth * size));
            for (int edge = 0; edge < HexPrismMesh.CornerCount; edge++)
            {
                if (!IsOuter(mask, edge))
                {
                    continue;
                }

                Vector3 outerCurrent = HexPrismMesh.GetCorner(edge, size);
                Vector3 outerNext = HexPrismMesh.GetCorner(edge + 1, size);
                Vector3 innerCurrent = outerCurrent + GetInset(mask, edge - 1, edge, edge - 1, size);
                Vector3 innerNext = outerNext + GetInset(mask, edge + 1, edge + 1, edge + 2, size);

                AddQuad(vertices, innerCurrent + top, innerNext + top, outerNext + top, outerCurrent + top);
                AddQuad(vertices, outerCurrent + top, outerNext + top, outerNext + bottom, outerCurrent + bottom);
                AddQuad(vertices, innerNext + top, innerCurrent + top, innerCurrent + bottom, innerNext + bottom);
            }

            var mesh = new Mesh { name = $"TerritoryBorder {mask}" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(HexPrismMesh.GetSequentialTriangles(vertices.Count), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 꼭짓점에서 띠의 안쪽 모서리까지. 옆 변도 바깥이면 타일의 중심 쪽으로 꺾고, 같은 나라와 맞닿은 변이면 그 변을 따라가 이웃 타일의 띠와 이어진다.
        private static Vector3 GetInset(int mask, int adjacentEdge, int corner, int farCorner, float size)
        {
            Vector3 position = HexPrismMesh.GetCorner(corner, size);
            Vector3 target = IsOuter(mask, adjacentEdge) ? Vector3.zero : HexPrismMesh.GetCorner(farCorner, size);

            // 어느 쪽이든 띠와 60도를 이룬다.
            return (target - position).normalized * (Width * size / Mathf.Sin(60f * Mathf.Deg2Rad));
        }

        private static bool IsOuter(int mask, int edge)
        {
            int index = (edge + HexPrismMesh.CornerCount) % HexPrismMesh.CornerCount;
            return (mask & (1 << index)) != 0;
        }

        // 앞에서 볼 때 시계 방향으로 받는다.
        private static void AddQuad(List<Vector3> vertices, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            HexPrismMesh.AddTriangle(vertices, a, b, c);
            HexPrismMesh.AddTriangle(vertices, a, c, d);
        }
    }
}
