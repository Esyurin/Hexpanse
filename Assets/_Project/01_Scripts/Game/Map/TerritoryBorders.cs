using System.Collections.Generic;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 나라마다 영토의 바깥 변에 국경선을 두른다. 같은 모양의 메시는 한 번만 만들어 함께 쓴다.
    /// </summary>
    public sealed class TerritoryBorders
    {
        private readonly Dictionary<int, Mesh> _meshByMask = new();
        private readonly HexWorld _world;
        private readonly Material _ownedMaterial;
        private readonly Material[] _rivalMaterials;
        private readonly Material _rebelMaterial;
        private readonly float _tileSize;
        private readonly float _tileHeight;

        /// <param name="rivalMaterials">국가의 번호 순서.</param>
        public TerritoryBorders(
            HexWorld world, Material ownedMaterial, Material[] rivalMaterials, Material rebelMaterial, float tileSize, float tileHeight)
        {
            _world = world;
            _ownedMaterial = ownedMaterial;
            _rivalMaterials = rivalMaterials;
            _rebelMaterial = rebelMaterial;
            _tileSize = tileSize;
            _tileHeight = tileHeight;
        }

        /// <summary>지금 주인에 맞는 국경선을 타일에 얹는다. 주인이나 이웃의 주인이 바뀌면 다시 부른다.</summary>
        public void Refresh(HexTileView tile)
        {
            bool isOwned = _world.IsOwned(tile.Coord);
            int? rival = _world.GetRival(tile.Coord);
            int mask = 0;
            for (int direction = 0; direction < HexCoord.DirectionCount && (isOwned || rival.HasValue); direction++)
            {
                HexCoord neighbor = tile.Coord.Neighbor(direction);
                if (_world.IsOwned(neighbor) != isOwned || _world.GetRival(neighbor) != rival)
                {
                    mask |= 1 << direction;
                }
            }

            if (mask == 0)
            {
                tile.SetBorder(null, null);
                return;
            }

            tile.SetBorder(GetMesh(mask), GetMaterial(rival));
        }

        public void Destroy()
        {
            foreach (Mesh mesh in _meshByMask.Values)
            {
                Object.Destroy(mesh);
            }

            _meshByMask.Clear();
        }

        private Material GetMaterial(int? rival)
        {
            return rival switch
            {
                null => _ownedMaterial,
                HexWorld.Rebels => _rebelMaterial,
                int number => _rivalMaterials[number % _rivalMaterials.Length],
            };
        }

        private Mesh GetMesh(int mask)
        {
            if (!_meshByMask.TryGetValue(mask, out Mesh mesh))
            {
                mesh = TerritoryBorderMesh.Create(mask, _tileSize, _tileHeight);
                _meshByMask.Add(mask, mesh);
            }

            return mesh;
        }
    }
}
