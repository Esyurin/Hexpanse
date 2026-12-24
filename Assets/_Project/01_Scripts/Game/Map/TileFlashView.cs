using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 타일 하나를 잠시 깜빡여 눈에 띄게 한다. 다른 타일을 깜빡이면 이전 타일은 바로 멈춘다.
    /// </summary>
    public sealed class TileFlashView : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField, Min(1)] private int _flashCount = 5;
        [SerializeField, Min(0.1f)] private float _flashSeconds = 0.7f;
        [SerializeField, Range(0.1f, 0.9f)] private float _litRatio = 0.65f;

        private HexCoord _coord;
        private float _elapsedSeconds;

        public void Flash(HexCoord coord)
        {
            _coord = coord;
            _elapsedSeconds = 0f;
            _mapView.HighlightTile(coord);
            enabled = true;
        }

        private void Awake()
        {
            enabled = false;
        }

        private void Update()
        {
            _elapsedSeconds += Time.deltaTime;
            float flashes = _elapsedSeconds / _flashSeconds;
            if (flashes >= _flashCount)
            {
                _mapView.HighlightTile(null);
                enabled = false;
                return;
            }

            bool isLit = Mathf.Repeat(flashes, 1f) < _litRatio;
            _mapView.HighlightTile(isLit ? _coord : null);
        }
    }
}
