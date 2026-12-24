using System;
using Hexpanse.Domain.Map;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 마우스 입력을 읽어 카메라 리그에 드래그 이동·휠 줌을 전달하고, 타일 클릭을 알린다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MapPointerInput : MonoBehaviour
    {
        [SerializeField] private MapCameraRig _cameraRig;
        [SerializeField] private HexMapView _mapView;
        [SerializeField, Min(0f)] private float _dragThreshold = 8f;

        private Camera _camera;
        private bool _isPressing;
        private bool _isDragging;
        private Vector2 _pressPosition;
        private Vector2 _lastPosition;

        /// <summary>지도 안의 타일을 클릭했을 때 그 좌표를 알린다.</summary>
        public event Action<HexCoord> TileClicked;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        // Input System 콜백 안에서는 정확하지 않으므로 Update에서만 부른다.
        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        /// <summary>마우스가 가리키는 타일을 찾는다. 지도 밖이거나 UI 위면 false. Update에서만 부른다.</summary>
        public bool TryGetPointedTile(out HexCoord coord)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || IsPointerOverUi())
            {
                coord = default;
                return false;
            }

            return _mapView.TryPickTile(_camera.ScreenPointToRay(mouse.position.ReadValue()), out coord);
        }

        private void EndPress()
        {
            _isPressing = false;
            _isDragging = false;
        }

        private void HandleClick(Vector2 screenPosition)
        {
            if (_mapView.TryPickTile(_camera.ScreenPointToRay(screenPosition), out HexCoord coord))
            {
                TileClicked?.Invoke(coord);
            }
        }

        private void UpdateDrag(Mouse mouse)
        {
            if (!_isPressing)
            {
                if (!mouse.leftButton.wasPressedThisFrame || IsPointerOverUi())
                {
                    return;
                }

                _pressPosition = mouse.position.ReadValue();
                _lastPosition = _pressPosition;
                _isPressing = true;
                _isDragging = false;
                // 같은 프레임에 이미 뗀 짧은 클릭을 놓치지 않도록 종료하지 않고 이어 간다.
            }

            Vector2 position = mouse.position.ReadValue();
            if (!_isDragging && Vector2.Distance(_pressPosition, position) >= _dragThreshold)
            {
                _isDragging = true;
            }

            // 드래그 판정 뒤에 처리해야 이동과 뗌이 같은 프레임에 온 드래그가 클릭이 되지 않는다 (EC-001).
            // 뗌 신호 없이 눌리지 않은 상태로 보고되면 클릭 없이 끝난다 (EC-010).
            if (!mouse.leftButton.isPressed)
            {
                bool isClick = mouse.leftButton.wasReleasedThisFrame && !_isDragging;
                EndPress();
                if (isClick)
                {
                    HandleClick(position);
                }

                return;
            }

            if (_isDragging)
            {
                _cameraRig.Pan(_lastPosition, position);
                _lastPosition = position;
            }
        }

        private void UpdateZoom(Mouse mouse)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll == 0f || IsPointerOverUi())
            {
                return;
            }

            _cameraRig.Zoom(scroll);
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            UpdateDrag(mouse);
            UpdateZoom(mouse);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                EndPress();
            }
        }
    }
}
