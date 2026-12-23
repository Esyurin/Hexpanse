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
        // 윗면과 같은 높이에서 깜빡이지 않게 띄운다.
        private const float WaterOffset = 0.012f;

        private readonly Dictionary<int, Mesh> _riverMeshByMask = new();
        private readonly Mesh[] _mountainMeshes = new Mesh[MountainMesh.VariantCount];
        private readonly float _tileSize;
        private readonly float _tileDrawScale;
        private readonly float _tileHeight;

        public TerrainMeshes(float tileSize, float tileDrawScale, float tileHeight)
        {
            _tileSize = tileSize;
            _tileDrawScale = tileDrawScale;
            _tileHeight = tileHeight;
        }

        /// <summary>산의 메시. 이웃한 산끼리 모양이 겹치지 않게 좌표로 고른다.</summary>
        public Mesh GetMountain(HexCoord coord)
        {
            // 여섯 이웃은 모두 Q - R이 1이나 2만큼 달라 나머지가 다르다.
            int variant = (((coord.Q - coord.R) % MountainMesh.VariantCount) + MountainMesh.VariantCount) % MountainMesh.VariantCount;
            if (_mountainMeshes[variant] == null)
            {
                _mountainMeshes[variant] = MountainMesh.Create(variant, _tileSize, _tileHeight);
            }

            return _mountainMeshes[variant];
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
            foreach (Mesh mesh in _mountainMeshes)
            {
                Object.Destroy(mesh);
            }
        }

        // 타일 윗면을 덮는다. 물길의 모양은 이어진 방향을 받은 River 셰이더가 그린다.
        private Mesh CreateRiver(int mask)
        {
            var vertices = new List<Vector3>();
            var edgeDistances = new List<Vector2>();
            HexPrismMesh.AddTop(vertices, edgeDistances, _tileSize * _tileDrawScale, _tileHeight + WaterOffset);

            var shapes = new List<Vector4>();
            for (int i = 0; i < vertices.Count; i++)
            {
                shapes.Add(new Vector4(mask, vertices[i].x / _tileSize, vertices[i].z / _tileSize, edgeDistances[i].x));
            }

            var mesh = new Mesh { name = $"River {mask}" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, shapes);
            mesh.SetTriangles(HexPrismMesh.GetSequentialTriangles(vertices.Count), 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
