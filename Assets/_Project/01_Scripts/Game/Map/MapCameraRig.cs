using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 지면 위 피벗을 고정 피치로 내려다보는 카메라 리그 (ADR-003).
    /// 피벗은 지도 경계 원 안으로, 거리는 [최소, 최대] 안으로 제한한다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MapCameraRig : MonoBehaviour
    {
        private static readonly float s_sqrt3 = Mathf.Sqrt(3f);
        private static readonly Plane s_ground = new(Vector3.up, Vector3.zero);

        [SerializeField, Range(20f, 85f)] private float _pitch = 55f;
        [SerializeField, Min(1f)] private float _startDistance = 16f;
        [SerializeField, Min(0.1f)] private float _minDistance = 5f;
        [SerializeField, Min(1.01f)] private float _zoomStepFactor = 1.15f;

        private Camera _camera;
        private Vector3 _pivot;
        private float _distance;
        private float _boundaryRadius;
        private float _maxDistance;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        public void ResetView()
        {
            _pivot = Vector3.zero;
            _distance = _startDistance;
            Apply();
        }

        // 한계만 다시 계산한다. 현재 피벗·거리는 새 한계 안으로 제한만 한다 (FR-017).
        public void SetMapRadius(int radius, float tileSize)
        {
            _boundaryRadius = radius * s_sqrt3 * tileSize;
            _maxDistance = CalculateMaxDistance(_boundaryRadius + tileSize);
            ClampAndApply();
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

            _distance = scrollDelta > 0f ? _distance / _zoomStepFactor : _distance * _zoomStepFactor;
            ClampAndApply();
        }

        // 피벗을 중심으로 반지름 enclosingRadius인 구가 화면에 들어오는 거리.
        private float CalculateMaxDistance(float enclosingRadius)
        {
            float verticalHalf = _camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float horizontalHalf = Mathf.Atan(Mathf.Tan(verticalHalf) * _camera.aspect);
            return enclosingRadius / Mathf.Sin(Mathf.Min(verticalHalf, horizontalHalf));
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
            _distance = Mathf.Clamp(_distance, _minDistance, _maxDistance);
            Apply();
        }

        private void Apply()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, 0f, 0f);
            Vector3 position = _pivot - rotation * Vector3.forward * _distance;
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
