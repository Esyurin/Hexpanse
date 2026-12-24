using System.Collections.Generic;
using Hexpanse.Domain.Map;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 지도 전체의 영토와 지금 보고 있는 범위를 작게 보여 주고, 누르거나 끌면 그 자리로 카메라를 옮긴다.
    /// </summary>
    public sealed class MinimapView : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private const int TextureSize = 256;
        private const int NoTile = -1;

        [SerializeField] private RawImage _mapImage;
        [SerializeField] private RectTransform _viewFrame;
        [SerializeField] private MapCameraRig _cameraRig;
        [SerializeField] private Color _emptyColor = Color.green;
        [SerializeField] private Color _ownedColor = Color.blue;
        [SerializeField] private Color _capitalColor = Color.white;
        [SerializeField] private Color[] _rivalColors; // 국가의 번호 순서
        [SerializeField] private Color _rebelColor = Color.yellow;

        private readonly Color32[] _pixels = new Color32[TextureSize * TextureSize];
        private readonly int[] _tileIndexByPixel = new int[TextureSize * TextureSize];
        private HexWorld _world;
        private float _tileSize;
        private MinimapLayout _layout;
        private IReadOnlyList<HexCoord> _coords;
        private Color32[] _tileColors;
        private Texture2D _texture;
        private bool _isDirty;

        public void Bind(HexWorld world, float tileSize)
        {
            _world = world;
            _tileSize = tileSize;
            _texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false) { name = "Minimap", wrapMode = TextureWrapMode.Clamp };
            _mapImage.texture = _texture;
            LayOutTiles();
            _world.TileClaimed += OnOwnerChanged;
            _world.TileLost += OnOwnerChanged;
            _world.RivalTileClaimed += OnOwnerChanged;
            _world.RingAdded += OnRingAdded;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            FocusOnPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            FocusOnPointer(eventData);
        }

        private void FocusOnPointer(PointerEventData eventData)
        {
            RectTransform map = _mapImage.rectTransform;
            if (_layout == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(map, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                return;
            }

            _cameraRig.FocusOn(_layout.ToGround(Rect.PointToNormalized(map.rect, local)));
        }

        // 픽셀마다 어느 타일인지는 지도의 크기가 바뀔 때만 다시 구한다.
        private void LayOutTiles()
        {
            _layout = new MinimapLayout(_world.Radius, _tileSize);
            _coords = HexCoord.Range(HexCoord.Zero, _world.Radius);
            _tileColors = new Color32[_coords.Count];
            var indexByCoord = new Dictionary<HexCoord, int>(_coords.Count);
            for (int i = 0; i < _coords.Count; i++)
            {
                indexByCoord.Add(_coords[i], i);
            }

            for (int i = 0; i < _tileIndexByPixel.Length; i++)
            {
                var pixelCenter = new Vector2((i % TextureSize) + 0.5f, (i / TextureSize) + 0.5f);
                HexCoord coord = _layout.ToCoord(pixelCenter / TextureSize);
                _tileIndexByPixel[i] = indexByCoord.TryGetValue(coord, out int index) ? index : NoTile;
            }

            _isDirty = true;
        }

        private void Paint()
        {
            _isDirty = false;
            for (int i = 0; i < _coords.Count; i++)
            {
                _tileColors[i] = GetColor(_coords[i]);
            }

            for (int i = 0; i < _pixels.Length; i++)
            {
                int index = _tileIndexByPixel[i];
                _pixels[i] = index == NoTile ? default : _tileColors[index];
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        private Color GetColor(HexCoord coord)
        {
            if (_world.IsCapital(coord) || _world.IsRivalCapital(coord))
            {
                return _capitalColor;
            }

            if (_world.IsOwned(coord))
            {
                return _ownedColor;
            }

            return _world.GetRival(coord) switch
            {
                null => _emptyColor,
                HexWorld.Rebels => _rebelColor,
                int rival => _rivalColors[rival % _rivalColors.Length],
            };
        }

        private void ShowView()
        {
            Rect view = _cameraRig.GetGroundView();
            _viewFrame.anchorMin = _layout.ToNormalized(new Vector3(view.xMin, 0f, view.yMin));
            _viewFrame.anchorMax = _layout.ToNormalized(new Vector3(view.xMax, 0f, view.yMax));
        }

        private void OnOwnerChanged(HexCoord coord)
        {
            _isDirty = true;
        }

        private void OnRingAdded(int newRadius, IReadOnlyList<HexCoord> ring)
        {
            LayOutTiles();
        }

        // 카메라가 움직인 뒤에 그려야 보고 있는 범위가 한 프레임 늦지 않는다.
        private void LateUpdate()
        {
            // 저장 데이터가 거부되면 연결 없이 남는다.
            if (_world == null)
            {
                return;
            }

            if (_isDirty)
            {
                Paint();
            }

            ShowView();
        }

        private void OnDestroy()
        {
            if (_world == null)
            {
                return;
            }

            _world.TileClaimed -= OnOwnerChanged;
            _world.TileLost -= OnOwnerChanged;
            _world.RivalTileClaimed -= OnOwnerChanged;
            _world.RingAdded -= OnRingAdded;
            Destroy(_texture);
        }
    }
}
