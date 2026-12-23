using System.Collections.Generic;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 타일 위에 얹는 산과 강의 메시를 만든다. 같은 모양은 한 번만 만들어 함께 쓴다.
    /// </summary>
    public sealed class TerrainMeshes
    {
        private const int PeakSideCount = 6;
        private const int LakeSideCount = 12;

        // 윗면과 같은 높이에서 깜빡이지 않게 띄운다.
        private const float WaterOffset = 0.012f;
        private const float WaterHalfWidth = 0.2f;
        private const float LakeRadius = 0.36f;

        // 눈이 덮이기 시작하는 높이의 비율.
        private const float SnowLine = 0.62f;

        // 아이콘이 가운데에 서므로 봉우리는 뒤쪽 가장자리에 둔다. x, z는 중심에서의 위치, y는 높이, w는 밑면 반지름이다.
        private static readonly Vector4[] s_peaks =
        {
            new(-0.08f, 0.62f, 0.5f, 0.34f),
            new(-0.5f, 0.44f, 0.3f, 0.27f),
            new(0.4f, 0.48f, 0.36f, 0.29f),
        };

        private readonly Dictionary<int, Mesh> _riverMeshByMask = new();
        private readonly float _tileSize;
        private readonly float _tileDrawScale;
        private readonly float _tileHeight;
        private Mesh _mountainMesh;

        public TerrainMeshes(float tileSize, float tileDrawScale, float tileHeight)
        {
            _tileSize = tileSize;
            _tileDrawScale = tileDrawScale;
            _tileHeight = tileHeight;
        }

        /// <summary>산의 메시. 0번 서브메시는 바위, 1번은 눈이다.</summary>
        public Mesh GetMountain()
        {
            return _mountainMesh != null ? _mountainMesh : _mountainMesh = CreateMountain();
        }

        /// <summary>강의 메시. 이웃한 강이 있는 방향으로 물길을 잇고, 하나도 없으면 연못이 된다.</summary>
        public Mesh GetRiver(HexWorld world, HexCoord coord)
        {
            int mask = 0;
            for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
            {
                if (world.GetTerrain(coord.Neighbor(direction)) == TerrainKind.River)
                {
                    mask |= 1 << direction;
                }
            }

            if (!_riverMeshByMask.TryGetValue(mask, out Mesh mesh))
            {
                mesh = CreateRiver(mask);
                _riverMeshByMask.Add(mask, mesh);
            }

            return mesh;
        }

        public void Destroy()
        {
            foreach (Mesh mesh in _riverMeshByMask.Values)
            {
                Object.Destroy(mesh);
            }

            _riverMeshByMask.Clear();
            Object.Destroy(_mountainMesh);
        }

        private Mesh CreateMountain()
        {
            var vertices = new List<Vector3>();
            var rockTriangles = new List<int>();
            var snowTriangles = new List<int>();
            foreach (Vector4 peak in s_peaks)
            {
                Vector3 bottom = new Vector3(peak.x, 0f, peak.z) * _tileSize + Vector3.up * _tileHeight;
                Vector3 top = bottom + Vector3.up * (peak.y * _tileSize);
                for (int side = 0; side < PeakSideCount; side++)
                {
                    Vector3 from = bottom + GetRim(side, PeakSideCount, peak.w * _tileSize);
                    Vector3 to = bottom + GetRim(side + 1, PeakSideCount, peak.w * _tileSize);
                    Vector3 snowFrom = Vector3.Lerp(from, top, SnowLine);
                    Vector3 snowTo = Vector3.Lerp(to, top, SnowLine);
                    AddTriangle(vertices, rockTriangles, from, snowTo, snowFrom);
                    AddTriangle(vertices, rockTriangles, from, to, snowTo);
                    AddTriangle(vertices, snowTriangles, snowFrom, snowTo, top);
                }
            }

            var mesh = new Mesh { name = "Mountain", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(rockTriangles, 0);
            mesh.SetTriangles(snowTriangles, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private Mesh CreateRiver(int mask)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 center = Vector3.up * (_tileHeight + WaterOffset);
            float centerRadius = (mask == 0 ? LakeRadius : WaterHalfWidth) * _tileSize;
            for (int side = 0; side < LakeSideCount; side++)
            {
                AddTriangle(vertices, triangles, center, center + GetRim(side, LakeSideCount, centerRadius), center + GetRim(side + 1, LakeSideCount, centerRadius));
            }

            for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
            {
                if ((mask & (1 << direction)) == 0)
                {
                    continue;
                }

                // 타일 사이의 틈을 넘지 않게 그려진 변까지만 잇는다.
                Vector3 toEdge = HexLayout.ToWorld(HexCoord.Direction(direction), _tileSize) * (0.5f * _tileDrawScale);
                Vector3 side = Vector3.Cross(Vector3.up, toEdge).normalized * (WaterHalfWidth * _tileSize);
                AddTriangle(vertices, triangles, center - side, center - side + toEdge, center + side + toEdge);
                AddTriangle(vertices, triangles, center - side, center + side + toEdge, center + side);
            }

            var mesh = new Mesh { name = $"River {mask}" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // index가 커지면 위에서 볼 때 시계 방향으로 돈다.
        private static Vector3 GetRim(int index, int count, float radius)
        {
            float angle = -2f * Mathf.PI * index / count;
            return new Vector3(radius * Mathf.Cos(angle), 0f, radius * Mathf.Sin(angle));
        }

        // 면마다 꼭짓점을 따로 둬 노멀을 분리한다.
        private static void AddTriangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            for (int i = 0; i < 3; i++)
            {
                triangles.Add(vertices.Count + i);
            }

            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }
    }
}
