using System.Collections.Generic;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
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
        [SerializeField] private TileBatchRenderer _tileBatches;

        [Header("Layout")]
        [SerializeField, Min(0.1f)] private float _tileSize = 1f;
        [SerializeField, Min(0.01f)] private float _tileHeight = 0.3f;
        [SerializeField, Range(0.5f, 1f)] private float _tileDrawScale = 0.95f;

        [Header("Base Materials")]
        [SerializeField] private Material _defaultMaterial;
        [SerializeField] private Material _expandableMaterial;
        [SerializeField] private Material _ownedMaterial;
        [SerializeField] private Material _placeableMaterial;
        [SerializeField] private Material _sameFacilityMaterial;

        [Header("Terrain Materials")]
        [SerializeField] private Material[] _mountainMaterials;
        [SerializeField] private Material[] _riverMaterials;

        [Header("Icons")]
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private Sprite _capitalIcon;
        [SerializeField] private Sprite _woodIcon;
        [SerializeField] private Sprite _stoneIcon;
        [SerializeField] private Sprite _goldIcon;
        [SerializeField] private Sprite _farmIcon;
        [SerializeField] private Sprite _templeIcon;
        [SerializeField] private Sprite _marketIcon;
        [SerializeField] private Sprite _mineIcon;

        private readonly Dictionary<HexCoord, HexTileView> _tiles = new();
        private readonly HashSet<HexCoord> _highlighted = new();
        private HexWorld _world;
        private TerritoryExpansion _expansion;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private Mesh _tileMesh;
        private TerrainMeshes _terrainMeshes;
        private FacilityKind? _highlightedFacilityKind;

        public float TileSize => _tileSize;

        // 시작 시 한 번만 호출된다. 초기 그리기는 조회로 한다 (HexMap ADR-003).
        public void Bind(HexWorld world, TerritoryExpansion expansion, NationFacilities facilities, FacilityPlacement placement)
        {
            _world = world;
            _expansion = expansion;
            _facilities = facilities;
            _placement = placement;
            _tileMesh = HexPrismMesh.Create(_tileSize * _tileDrawScale, _tileHeight);
            _terrainMeshes = new TerrainMeshes(_tileSize, _tileDrawScale, _tileHeight);

            _highlighted.Clear();
            _highlighted.UnionWith(GetTilesToHighlight());

            foreach (HexCoord coord in HexCoord.Range(HexCoord.Zero, world.Radius))
            {
                CreateTile(coord);
            }

            expansion.ClaimableTilesChanged += RefreshHighlights;
            placement.Changed += RefreshHighlights;
            facilities.FacilityPlaced += OnFacilityPlaced;
            world.TileClaimed += OnTileClaimed;
            world.RingAdded += OnRingAdded;
        }

        public HexTileView GetTileView(HexCoord coord)
        {
            return _tiles[coord];
        }

        /// <summary>그 종류의 시설이 있는 타일을 강조한다. null이면 강조를 끈다.</summary>
        public void HighlightFacilities(FacilityKind? kind)
        {
            if (kind == _highlightedFacilityKind)
            {
                return;
            }

            _highlightedFacilityKind = kind;
            foreach (PlacedFacility facility in _facilities.GetPlacedFacilities())
            {
                RefreshBaseMaterial(facility.Coord);
            }
        }

        // 광선이 가리키는 타일 윗면의 좌표를 구한다. 지도 밖이면 false를 돌려준다 (ADR-002).
        public bool TryPickTile(Ray ray, out HexCoord coord)
        {
            var top = new Plane(Vector3.up, new Vector3(0f, _tileHeight, 0f));
            if (!top.Raycast(ray, out float enter))
            {
                coord = default;
                return false;
            }

            coord = HexLayout.FromWorld(ray.GetPoint(enter), _tileSize);
            return _world.TryGetTile(coord, out _);
        }

        private void CreateTile(HexCoord coord)
        {
            // Map 오브젝트가 원점·회전 0·스케일 1이라는 씬 구성 계약을 전제로 한다.
            HexTileView tile = Instantiate(_tilePrefab, HexLayout.ToWorld(coord, _tileSize), Quaternion.identity, transform);
            tile.name = $"Tile {coord}";
            tile.Initialize(coord, _tileMesh, _cameraTransform.rotation, _tileBatches);
            tile.SetIcon(GetIcon(coord));
            tile.SetBaseMaterial(GetBaseMaterial(coord));
            ShowTerrain(tile);
            _tiles.Add(coord, tile);
            _tileBatches.Register(tile);
        }

        private void ShowTerrain(HexTileView tile)
        {
            // 산은 자원의 글자를 가리고 보너스도 없으므로 자원 타일에는 그리지 않는다. 강은 이어져 보이게 그린다.
            _world.TryGetTile(tile.Coord, out ResourceTier tier);
            switch (_world.GetTerrain(tile.Coord))
            {
                case TerrainKind.Mountain when tier == ResourceTier.None:
                    tile.SetTerrain(_terrainMeshes.GetMountain(tile.Coord), _mountainMaterials);
                    break;
                case TerrainKind.River:
                    tile.SetTerrain(_terrainMeshes.GetRiver(_world, tile.Coord), _riverMaterials);
                    break;
            }
        }

        private void RefreshBaseMaterial(HexCoord coord)
        {
            _tiles[coord].SetBaseMaterial(GetBaseMaterial(coord));
        }

        // 버튼에 마우스를 둔 채 자동으로 놓으면 새 시설의 타일도 강조해야 한다.
        private void OnFacilityPlaced(HexCoord coord)
        {
            _tiles[coord].SetIcon(GetIcon(coord));
            RefreshBaseMaterial(coord);
        }

        // 배치 모드에서는 놓을 수 있는 타일만, 평소에는 지금 얻을 수 있는 타일만 강조한다 (Facility Spec 5.3).
        private IReadOnlyCollection<HexCoord> GetTilesToHighlight()
        {
            return _placement.SelectedKind.HasValue ? _facilities.GetPlaceableTiles() : _expansion.GetClaimableTiles();
        }

        // 강조할 타일을 도메인에 다시 조회해 강조가 바뀐 타일만 갱신한다 (Expansion FR-007).
        private void RefreshHighlights()
        {
            IReadOnlyCollection<HexCoord> tilesToHighlight = GetTilesToHighlight();
            var changed = new HashSet<HexCoord>(_highlighted);
            changed.SymmetricExceptWith(tilesToHighlight);

            // GetBaseMaterial이 이 집합을 읽으므로 타일을 갱신하기 전에 바꾼다.
            _highlighted.Clear();
            _highlighted.UnionWith(tilesToHighlight);

            foreach (HexCoord coord in changed)
            {
                RefreshBaseMaterial(coord);
            }
        }

        // 강조는 같은 획득에서 오는 확장 상태 알림이 갱신한다.
        private void OnTileClaimed(HexCoord coord)
        {
            RefreshBaseMaterial(coord);
        }

        // 새 링의 타일만 만든다. 강조 갱신이 새 타일을 찾을 수 있도록 먼저 만든다 (FR-010).
        private void OnRingAdded(int newRadius, IReadOnlyList<HexCoord> ring)
        {
            foreach (HexCoord coord in ring)
            {
                CreateTile(coord);
            }

            RefreshHighlights();
        }

        private Material GetBaseMaterial(HexCoord coord)
        {
            bool isHighlighted = _highlighted.Contains(coord);
            if (_world.IsOwned(coord))
            {
                if (_highlightedFacilityKind.HasValue
                    && _facilities.TryGetFacility(coord, out FacilityKind kind)
                    && kind == _highlightedFacilityKind)
                {
                    return _sameFacilityMaterial;
                }

                return isHighlighted ? _placeableMaterial : _ownedMaterial;
            }

            return isHighlighted ? _expandableMaterial : _defaultMaterial;
        }

        // 수도, 시설, 자원은 한 타일에 함께 있을 수 없다. 아무것도 없으면 null을 돌려준다.
        private Sprite GetIcon(HexCoord coord)
        {
            if (_world.IsCapital(coord))
            {
                return _capitalIcon;
            }

            if (_facilities.TryGetFacility(coord, out FacilityKind kind))
            {
                return kind switch
                {
                    FacilityKind.Farm => _farmIcon,
                    FacilityKind.Temple => _templeIcon,
                    FacilityKind.Market => _marketIcon,
                    FacilityKind.Mine => _mineIcon,
                    _ => null,
                };
            }

            _world.TryGetTile(coord, out ResourceTier tier);
            return tier switch
            {
                ResourceTier.Tier1 => _woodIcon,
                ResourceTier.Tier2 => _stoneIcon,
                ResourceTier.Tier3 => _goldIcon,
                _ => null,
            };
        }

        private void OnDestroy()
        {
            // 시작이 예외로 중단되면 도메인 없이 파괴될 수 있다.
            if (_world != null)
            {
                _expansion.ClaimableTilesChanged -= RefreshHighlights;
                _placement.Changed -= RefreshHighlights;
                _facilities.FacilityPlaced -= OnFacilityPlaced;
                _world.TileClaimed -= OnTileClaimed;
                _world.RingAdded -= OnRingAdded;
            }

            if (_tileMesh != null)
            {
                Destroy(_tileMesh);
                _terrainMeshes.Destroy();
            }
        }
    }
}
