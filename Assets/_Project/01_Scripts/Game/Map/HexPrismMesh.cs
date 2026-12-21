using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 바닥 중심을 피벗으로 하는 pointy-top 육각 기둥 메시를 만든다 (ADR-001).
    /// </summary>
    public static class HexPrismMesh
    {
        private const int CornerCount = 6;

        public static Mesh Create(float size, float height)
        {
            var corners = new Vector3[CornerCount];
            for (int k = 0; k < CornerCount; k++)
            {
                float angle = (60f * k - 30f) * Mathf.Deg2Rad;
                corners[k] = new Vector3(size * Mathf.Cos(angle), 0f, size * Mathf.Sin(angle));
            }

            // 윗면: 중심 1 + 꼭짓점 6, 옆면: 변마다 4. 면마다 꼭짓점을 따로 둬 노멀을 분리한다.
            var vertices = new Vector3[1 + CornerCount + CornerCount * 4];
            var triangles = new int[(CornerCount + CornerCount * 2) * 3];
            Vector3 up = Vector3.up * height;

            vertices[0] = up;
            for (int k = 0; k < CornerCount; k++)
            {
                vertices[1 + k] = corners[k] + up;
            }

            int t = 0;
            for (int k = 0; k < CornerCount; k++)
            {
                int next = (k + 1) % CornerCount;
                // (중심, k+1번, k번): 위에서 볼 때 시계 방향이라 앞면이 위를 향한다.
                triangles[t++] = 0;
                triangles[t++] = 1 + next;
                triangles[t++] = 1 + k;
            }

            int sideStart = 1 + CornerCount;
            for (int k = 0; k < CornerCount; k++)
            {
                int next = (k + 1) % CornerCount;
                int v = sideStart + k * 4;
                vertices[v] = corners[k];
                vertices[v + 1] = corners[k] + up;
                vertices[v + 2] = corners[next] + up;
                vertices[v + 3] = corners[next];

                // (k 아래, k 위, k+1 위), (k 아래, k+1 위, k+1 아래): 바깥에서 볼 때 시계 방향.
                triangles[t++] = v;
                triangles[t++] = v + 1;
                triangles[t++] = v + 2;
                triangles[t++] = v;
                triangles[t++] = v + 2;
                triangles[t++] = v + 3;
            }

            var mesh = new Mesh { name = "HexPrism" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
