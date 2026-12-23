using UnityEngine;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 테두리 위에 얹은 빛을 천천히 밝혔다 어둡게 한다. 켜져 있는 동안만 움직인다.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FrameGlow : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _minAlpha = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _maxAlpha = 1f;
        [SerializeField, Min(0.1f)] private float _pulseSeconds = 1.6f;

        private CanvasRenderer _renderer;

        private void Awake()
        {
            _renderer = GetComponent<CanvasRenderer>();
        }

        // Image의 색을 바꾸면 메시를 매번 다시 만들므로 렌더러의 알파만 바꾼다. 같은 시각을 써서 모든 카드가 함께 빛난다.
        private void LateUpdate()
        {
            float phase = Time.unscaledTime / _pulseSeconds * 2f * Mathf.PI;
            _renderer.SetAlpha(Mathf.Lerp(_minAlpha, _maxAlpha, 0.5f + (0.5f * Mathf.Sin(phase))));
        }
    }
}
