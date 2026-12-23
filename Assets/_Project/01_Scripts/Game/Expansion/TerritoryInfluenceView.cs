using System.Collections.Generic;
using Hexpanse.Domain.Expansion;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Map;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 영향력의 시간을 흘려보내고, 영향도만큼 내 영토의 색을 빈 타일의 가운데부터 채워 보여 준다.
    /// </summary>
    public sealed class TerritoryInfluenceView : MonoBehaviour
    {
        // RenderMeshInstanced가 한 번에 받는 최대 수.
        private const int MaxInstancesPerCall = 1023;

        [SerializeField] private HexMapView _mapView;
        [SerializeField] private EconomyTicker _economyTicker;
        [SerializeField] private Material _fillMaterial;
        [SerializeField, Min(1f)] private float _fillHeightScale = 1.2f; // 밑의 타일과 물보다 위에 보이게 한다.
        [SerializeField, Range(0f, 1f)] private float _minVisibleProgress = 0.02f; // 이보다 작으면 점처럼 보인다.

        private readonly List<TileInfluence> _tiles = new();
        private readonly List<Matrix4x4> _matrices = new();
        private TerritoryInfluence _influence;

        public void Bind(TerritoryInfluence influence)
        {
            _influence = influence;
        }

        private void Draw()
        {
            _influence.CopyTo(_tiles);
            _matrices.Clear();
            var bounds = new Bounds(transform.position, Vector3.one);
            foreach (TileInfluence tile in _tiles)
            {
                if (tile.Progress < _minVisibleProgress)
                {
                    continue;
                }

                Transform tileTransform = _mapView.GetTileView(tile.Coord).transform;
                // 채운 넓이의 비율이 영향도와 같다.
                float width = Mathf.Sqrt((float)tile.Progress);
                _matrices.Add(tileTransform.localToWorldMatrix * Matrix4x4.Scale(new Vector3(width, _fillHeightScale, width)));
                bounds.Encapsulate(tileTransform.position);
            }

            if (_matrices.Count == 0)
            {
                return;
            }

            bounds.Expand(_mapView.TileSize * 4f);
            var renderParams = new RenderParams(_fillMaterial)
            {
                worldBounds = bounds,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
            };

            for (int start = 0; start < _matrices.Count; start += MaxInstancesPerCall)
            {
                int count = Mathf.Min(MaxInstancesPerCall, _matrices.Count - start);
                Graphics.RenderMeshInstanced(renderParams, _mapView.TileMesh, 0, _matrices, count, start);
            }
        }

        private void LateUpdate()
        {
            // 저장 데이터가 거부되면 연결 없이 남는다.
            if (_influence == null)
            {
                return;
            }

            // 영토가 늘기 전의 시간을 이전 수입으로 반영한다. deltaTime은 상한이 있어 탭이 뒤에 있던 동안에는 영향도가 오르지 않는다.
            _economyTicker.ApplyElapsed();
            _influence.Advance(Time.deltaTime);
            Draw();
        }
    }
}
