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
        [SerializeField] private Material _highlightedMaterial;
        [SerializeField] private Material[] _rivalMaterials; // 국가의 번호 순서
        [SerializeField] private Material _rebelMaterial;

        [Header("Border Materials")]
        [SerializeField] private Material _ownedBorderMaterial;
        [SerializeField] private Material[] _rivalBorderMaterials; // 국가의 번호 순서
        [SerializeField] private Material _rebelBorderMaterial;

        [Header("Terrain Materials")]
        [SerializeField] private Material[] _mountainMaterials;
        [SerializeField] private Material _riverMaterial;

        [Header("Icons")]
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private Sprite _capitalIcon;
        [SerializeField] private Sprite _woodIcon;
        [SerializeField] private Sprite _stoneIcon;
        [SerializeField] private Sprite _goldIcon;
        [SerializeField] private Sprite[] _facilityIcons; // FacilityKind 순서

        private readonly Dictionary<HexCoord, HexTileView> _tiles = new();
        private readonly HashSet<HexCoord> _highlighted = new();
        private HexWorld _world;
        private TerritoryExpansion _expansion;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private Mesh _tileMesh;
        private TerrainMeshes _terrainMeshes;
        private RiverMaterials _riverMaterials;
        private TerritoryBorders _borders;
        private FacilityKind? _highlightedFacilityKind;
        private HexCoord? _rebellingTile;
        private HexCoord? _highlightedTile;

        public float TileSize => _tileSize;
        public Mesh TileMesh => _tileMesh;

        /// <summary>다른 국가의 영토를 그리는 머티리얼. 국가의 번호 순서다.</summary>
        public IReadOnlyList<Material> RivalMaterials => _rivalMaterials;

        public Material RebelMaterial => _rebelMaterial;

        // 시작 시 한 번만 호출된다. 초기 그리기는 조회로 한다 (HexMap ADR-003).
        public void Bind(HexWorld world, TerritoryExpansion expansion, NationFacilities facilities, FacilityPlacement placement)
        {
            _world = world;
            _expansion = expansion;
            _facilities = facilities;
            _placement = placement;
            _tileMesh = HexPrismMesh.Create(_tileSize * _tileDrawScale, _tileHeight);
            _riverMaterials = new RiverMaterials(_riverMaterial);
            _terrainMeshes = new TerrainMeshes(_tileSize, _tileDrawScale, _tileHeight);
            _borders = new TerritoryBorders(world, _ownedBorderMaterial, _rivalBorderMaterials, _rebelBorderMaterial, _tileSize, _tileHeight);

            _highlighted.Clear();
            _highlighted.UnionWith(GetTilesToHighlight());

            foreach (HexCoord coord in HexCoord.Range(HexCoord.Zero, world.Radius))
            {
                CreateTile(coord);
            }

            expansion.ClaimableTilesChanged += RefreshHighlights;
            placement.Changed += RefreshHighlights;
            facilities.FacilityPlaced += RefreshTile;
            facilities.FacilityRemoved += RefreshTile;
            world.TileClaimed += OnTileClaimed;
            world.TileLost += OnTileLost;
            world.RivalTileClaimed += OnRivalTileClaimed;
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

        /// <summary>반란이 일어난 내 타일을 반란군의 색으로 보여 준다. null이면 끈다.</summary>
        public void ShowRebellion(HexCoord? rebellingTile)
        {
            ChangeMarkedTile(ref _rebellingTile, rebellingTile);
        }

        /// <summary>주인과 상관없이 타일 하나를 강조한다. null이면 끈다.</summary>
        public void HighlightTile(HexCoord? tile)
        {
            ChangeMarkedTile(ref _highlightedTile, tile);
        }

        // 광선이 가리키는 타일 윗면의 좌표를 구한다. 지도 밖이면 false를 돌려준다 (ADR-002).
        public bool TryPickTile(Ray ray, out HexCoord coord)
        {
            // 저장 데이터를 받기 전에는 지도가 없다.
            var top = new Plane(Vector3.up, new Vector3(0f, _tileHeight, 0f));
            if (_world == null || !top.Raycast(ray, out float enter))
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
            _borders.Refresh(tile);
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
                    tile.SetMountain(_terrainMeshes.GetMountain(tile.Coord), _mountainMaterials);
                    break;
                case TerrainKind.River:
                    tile.SetRiver(_terrainMeshes.GetRiver(_world, tile.Coord), _riverMaterials);
                    break;
            }
        }

        private void ChangeMarkedTile(ref HexCoord? markedTile, HexCoord? newTile)
        {
            if (newTile == markedTile)
            {
                return;
            }

            HexCoord? previous = markedTile;
            markedTile = newTile;
            if (previous is HexCoord ended)
            {
                RefreshBaseMaterial(ended);
            }

            if (newTile is HexCoord started)
            {
                RefreshBaseMaterial(started);
            }
        }

        private void RefreshBaseMaterial(HexCoord coord)
        {
            _tiles[coord].SetBaseMaterial(GetBaseMaterial(coord));
        }

        // 다른 국가는 지도에 아직 없는 타일도 얻는다. 그 타일은 링이 추가될 때 그 색으로 만들어진다.
        private void OnRivalTileClaimed(HexCoord coord)
        {
            if (_tiles.ContainsKey(coord))
            {
                RefreshBaseMaterial(coord);
            }

            RefreshBorders(coord);
        }

        private void OnTileLost(HexCoord coord)
        {
            RefreshTile(coord);
            RefreshBorders(coord);
        }

        // 주인이 바뀌면 이웃한 타일의 국경선도 생기거나 없어진다. 지도 밖의 타일은 만들어질 때 그린다.
        private void RefreshBorders(HexCoord coord)
        {
            foreach (HexCoord affected in HexCoord.Range(coord, 1))
            {
                if (_tiles.TryGetValue(affected, out HexTileView tile))
                {
                    _borders.Refresh(tile);
                }
            }
        }

        // 버튼에 마우스를 둔 채 자동으로 놓으면 새 시설의 타일도 강조해야 한다.
        private void RefreshTile(HexCoord coord)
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
            RefreshBorders(coord);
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
            if (coord == _highlightedTile)
            {
                return _highlightedMaterial;
            }

            bool isHighlighted = _highlighted.Contains(coord);
            if (_world.IsOwned(coord))
            {
                if (coord == _rebellingTile)
                {
                    return _rebelMaterial;
                }

                if (_highlightedFacilityKind.HasValue
                    && _facilities.TryGetFacility(coord, out FacilityKind kind)
                    && kind == _highlightedFacilityKind)
                {
                    return _sameFacilityMaterial;
                }

                return isHighlighted ? _placeableMaterial : _ownedMaterial;
            }

            if (_world.GetRival(coord) is int rival)
            {
                return rival == HexWorld.Rebels ? _rebelMaterial : _rivalMaterials[rival % _rivalMaterials.Length];
            }

            return isHighlighted ? _expandableMaterial : _defaultMaterial;
        }

        // 수도, 시설, 자원은 한 타일에 함께 있을 수 없다. 아무것도 없으면 null을 돌려준다.
        private Sprite GetIcon(HexCoord coord)
        {
            if (_world.IsCapital(coord) || _world.IsRivalCapital(coord))
            {
                return _capitalIcon;
            }

            if (_facilities.TryGetFacility(coord, out FacilityKind kind))
            {
                return _facilityIcons[(int)kind];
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
                _facilities.FacilityPlaced -= RefreshTile;
                _facilities.FacilityRemoved -= RefreshTile;
                _world.TileClaimed -= OnTileClaimed;
                _world.TileLost -= OnTileLost;
                _world.RivalTileClaimed -= OnRivalTileClaimed;
                _world.RingAdded -= OnRingAdded;
            }

            if (_tileMesh != null)
            {
                Destroy(_tileMesh);
                _terrainMeshes.Destroy();
                _riverMaterials.Destroy();
                _borders.Destroy();
            }
        }
    }
}
