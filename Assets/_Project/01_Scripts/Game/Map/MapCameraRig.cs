using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 지면 위 피벗을 고정 피치로 내려다보는 직교 카메라 리그 (ADR-003).
    /// 피벗은 지도 경계 원 안으로, 줌(화면 세로 절반에 담기는 길이)은 [최소, 최대] 안으로 제한한다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MapCameraRig : MonoBehaviour
    {
        // 가까운 쪽 지면이 카메라 뒤로 가지 않게 두는 여유 거리. 직교 투영이라 화면에는 영향이 없다.
        private const float DistanceMargin = 2f;

        private const float FocusArrivalDistance = 0.01f;

        private static readonly float s_sqrt3 = Mathf.Sqrt(3f);
        private static readonly Plane s_ground = new(Vector3.up, Vector3.zero);

        [SerializeField, Range(45f, 85f)] private float _pitch = 55f;
        [SerializeField, Min(1f)] private float _startViewHalfHeight = 8f;
        [SerializeField, Min(0.1f)] private float _minViewHalfHeight = 3f;
        [SerializeField, Min(1.01f)] private float _zoomStepFactor = 1.15f;
        [SerializeField, Min(0.01f)] private float _focusSmoothSeconds = 0.18f;

        private Camera _camera;
        private Vector3 _pivot;
        private float _viewHalfHeight;
        private float _boundaryRadius;
        private float _maxViewHalfHeight;
        private Vector3? _focusTarget;
        private Vector3 _focusVelocity;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        public void ResetView()
        {
            _focusTarget = null;
            _pivot = Vector3.zero;
            _viewHalfHeight = _startViewHalfHeight;
            Apply();
        }

        // 한계만 다시 계산한다. 현재 피벗·줌은 새 한계 안으로 제한만 한다 (FR-017).
        public void SetMapRadius(int radius, float tileSize)
        {
            _boundaryRadius = radius * s_sqrt3 * tileSize;
            _maxViewHalfHeight = CalculateMaxViewHalfHeight(_boundaryRadius + tileSize);
            ClampAndApply();
        }

        /// <summary>지면의 그 자리가 화면 가운데에 오게 부드럽게 옮긴다. 줌은 유지하고, 드래그하면 멈춘다.</summary>
        public void FocusOn(Vector3 groundPosition)
        {
            // 옮기는 중에 목표만 바뀌면 속도를 이어 간다.
            if (_focusTarget == null)
            {
                _focusVelocity = Vector3.zero;
            }

            // 경계 밖을 목표로 두면 제한된 피벗이 닿지 못해 이동이 끝나지 않는다.
            _focusTarget = Vector3.ClampMagnitude(new Vector3(groundPosition.x, 0f, groundPosition.z), _boundaryRadius);
        }

        /// <summary>화면에 보이는 지면의 범위. Rect의 x는 월드 x, y는 월드 z다.</summary>
        public Rect GetGroundView()
        {
            // 기울여 내려다보므로 지면의 세로가 화면보다 길게 담긴다.
            var halfSize = new Vector2(_viewHalfHeight * _camera.aspect, _viewHalfHeight / Mathf.Sin(_pitch * Mathf.Deg2Rad));
            return new Rect(new Vector2(_pivot.x, _pivot.z) - halfSize, halfSize * 2f);
        }

        public void Pan(Vector2 screenFrom, Vector2 screenTo)
        {
            if (!TryProjectToGround(screenFrom, out Vector3 groundFrom))
            {
                return;
            }

            if (!TryProjectToGround(screenTo, out Vector3 groundTo))
            {
                return;
            }

            _focusTarget = null;
            _pivot += groundFrom - groundTo;
            ClampAndApply();
        }

        // 휠 값은 브라우저마다 크기가 달라 방향만 쓴다.
        public void Zoom(float scrollDelta)
        {
            if (scrollDelta == 0f)
            {
                return;
            }

            _viewHalfHeight = scrollDelta > 0f ? _viewHalfHeight / _zoomStepFactor : _viewHalfHeight * _zoomStepFactor;
            ClampAndApply();
        }

        // 피벗을 중심으로 반지름 enclosingRadius인 구가 화면에 들어오는 줌. 세로로 긴 화면에서는 가로에 맞춘다.
        private float CalculateMaxViewHalfHeight(float enclosingRadius)
        {
            return enclosingRadius / Mathf.Min(1f, _camera.aspect);
        }

        private bool TryProjectToGround(Vector2 screenPoint, out Vector3 groundPoint)
        {
            Ray ray = _camera.ScreenPointToRay(screenPoint);
            if (s_ground.Raycast(ray, out float enter))
            {
                groundPoint = ray.GetPoint(enter);
                return true;
            }

            groundPoint = default;
            return false;
        }

        private void ClampAndApply()
        {
            _pivot = Vector3.ClampMagnitude(_pivot, _boundaryRadius);
            _viewHalfHeight = Mathf.Clamp(_viewHalfHeight, _minViewHalfHeight, _maxViewHalfHeight);
            Apply();
        }

        private void Apply()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, 0f, 0f);
            Vector3 position = _pivot - rotation * Vector3.forward * (_viewHalfHeight + DistanceMargin);
            transform.SetPositionAndRotation(position, rotation);
            _camera.orthographicSize = _viewHalfHeight;
        }

        private void Update()
        {
            if (_focusTarget is not Vector3 target)
            {
                return;
            }

            _pivot = Vector3.SmoothDamp(_pivot, target, ref _focusVelocity, _focusSmoothSeconds);
            if ((_pivot - target).sqrMagnitude < FocusArrivalDistance * FocusArrivalDistance)
            {
                _pivot = target;
                _focusTarget = null;
            }

            ClampAndApply();
        }
    }
}
