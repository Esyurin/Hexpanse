using System.Collections.Generic;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 마우스를 올린 타일을 살짝 띄우고, 벗어나면 제자리로 내린다.
    /// </summary>
    public sealed class TileHoverView : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private MapPointerInput _pointerInput;
        [SerializeField, Min(0f)] private float _hoverHeight = 0.15f;
        [SerializeField, Min(0.01f)] private float _riseSeconds = 0.1f;

        // 떠 있거나 내려오는 중인 타일.
        private readonly List<HexTileView> _liftedTiles = new();

        private HexTileView FindPointedTile()
        {
            return _pointerInput.TryGetPointedTile(out HexCoord coord) ? _mapView.GetTileView(coord) : null;
        }

        private void Update()
        {
            HexTileView pointedTile = FindPointedTile();
            if (pointedTile != null && !_liftedTiles.Contains(pointedTile))
            {
                _liftedTiles.Add(pointedTile);
            }

            float step = _hoverHeight / _riseSeconds * Time.deltaTime;
            for (int i = _liftedTiles.Count - 1; i >= 0; i--)
            {
                HexTileView tile = _liftedTiles[i];
                bool isPointed = tile == pointedTile;
                tile.HoverLift = Mathf.MoveTowards(tile.HoverLift, isPointed ? _hoverHeight : 0f, step);
                if (!isPointed && tile.HoverLift == 0f)
                {
                    _liftedTiles.RemoveAt(i);
                }
            }
        }
    }
}
