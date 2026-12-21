using System.Collections.Generic;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 지도 도메인 상태를 타일 오브젝트로 그린다. 판정은 도메인 조회 결과만 쓴다 (ADR-001, NFR-001).
    /// </summary>
    public sealed class HexMapView : MonoBehaviour
    {
        [SerializeField] private HexTileView _tilePrefab;

        [Header("Layout")]
        [SerializeField, Min(0.1f)] private float _tileSize = 1f;
        [SerializeField, Min(0.01f)] private float _tileHeight = 0.3f;
        [SerializeField, Range(0.5f, 1f)] private float _tileDrawScale = 0.95f;

        [Header("Base Materials")]
        [SerializeField] private Material _defaultMaterial;
        [SerializeField] private Material _expandableMaterial;
        [SerializeField] private Material _ownedMaterial;

        [Header("Marker Materials")]
        [SerializeField] private Material _capitalMarkerMaterial;
        [SerializeField] private Material _tier1MarkerMaterial;
        [SerializeField] private Material _tier2MarkerMaterial;
        [SerializeField] private Material _tier3MarkerMaterial;

        private readonly HashSet<HexCoord> _expandable = new();
        private HexWorld _world;
        private Mesh _tileMesh;

        public float TileSize => _tileSize;

        // 시작 시 한 번만 호출된다. 초기 그리기는 조회로 한다 (HexMap ADR-003).
        public void Bind(HexWorld world)
        {
            _world = world;
            _tileMesh = HexPrismMesh.Create(_tileSize * _tileDrawScale, _tileHeight);

            _expandable.Clear();
            _expandable.UnionWith(world.GetExpandableTiles());

            foreach (HexCoord coord in HexCoord.Range(HexCoord.Zero, world.Radius))
            {
                CreateTile(coord);
            }
        }

        private void CreateTile(HexCoord coord)
        {
            // Map 오브젝트가 원점·회전 0·스케일 1이라는 씬 구성 계약을 전제로 한다.
            HexTileView tile = Instantiate(_tilePrefab, HexLayout.ToWorld(coord, _tileSize), Quaternion.identity, transform);
            tile.name = $"Tile {coord}";
            tile.Initialize(coord, _tileMesh, GetMarkerMaterial(coord));
            tile.SetBaseMaterial(GetBaseMaterial(coord));
        }

        private Material GetBaseMaterial(HexCoord coord)
        {
            if (_world.IsOwned(coord))
            {
                return _ownedMaterial;
            }

            return _expandable.Contains(coord) ? _expandableMaterial : _defaultMaterial;
        }

        private Material GetMarkerMaterial(HexCoord coord)
        {
            if (_world.IsCapital(coord))
            {
                return _capitalMarkerMaterial;
            }

            _world.TryGetTile(coord, out ResourceTier tier);
            return tier switch
            {
                ResourceTier.Tier1 => _tier1MarkerMaterial,
                ResourceTier.Tier2 => _tier2MarkerMaterial,
                ResourceTier.Tier3 => _tier3MarkerMaterial,
                _ => null,
            };
        }

        private void OnDestroy()
        {
            if (_tileMesh != null)
            {
                Destroy(_tileMesh);
            }
        }
    }
}
