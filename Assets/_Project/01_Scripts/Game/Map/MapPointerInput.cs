using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 마우스 입력을 읽어 카메라 리그에 드래그 이동·휠 줌을 전달한다.
    /// </summary>
    public sealed class MapPointerInput : MonoBehaviour
    {
        [SerializeField] private MapCameraRig _cameraRig;
        [SerializeField, Min(0f)] private float _dragThreshold = 8f;

        private bool _isPressing;
        private bool _isDragging;
        private Vector2 _pressPosition;
        private Vector2 _lastPosition;

        // Input System 콜백 안에서는 정확하지 않으므로 Update에서만 부른다.
        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private void EndPress()
        {
            _isPressing = false;
            _isDragging = false;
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
                return;
            }

            // 창 밖에서 떼어 뗌 신호 없이 눌리지 않은 상태로 보고되는 경우도 여기서 끝난다 (EC-010).
            if (!mouse.leftButton.isPressed)
            {
                EndPress();
                return;
            }

            Vector2 position = mouse.position.ReadValue();
            if (!_isDragging && Vector2.Distance(_pressPosition, position) >= _dragThreshold)
            {
                _isDragging = true;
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
