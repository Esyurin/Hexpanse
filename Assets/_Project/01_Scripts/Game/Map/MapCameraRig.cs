using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 지면 위 피벗을 고정 피치로 내려다보는 카메라 리그 (ADR-003).
    /// </summary>
    public sealed class MapCameraRig : MonoBehaviour
    {
        [SerializeField, Range(20f, 85f)] private float _pitch = 55f;
        [SerializeField, Min(1f)] private float _startDistance = 16f;

        private Vector3 _pivot;
        private float _distance;

        public void ResetView()
        {
            _pivot = Vector3.zero;
            _distance = _startDistance;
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
