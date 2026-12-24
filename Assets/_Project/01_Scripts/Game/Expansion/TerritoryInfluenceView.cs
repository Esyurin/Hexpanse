using System.Collections.Generic;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;
using Hexpanse.Domain.Rivals;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Map;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 다른 국가, 반란군, 영향력의 시간을 흘려보내고, 영향도만큼 새 주인의 색을 타일의 가운데부터 채워 보여 준다.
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
        private RivalNations _rivals;
        private RebelForces _rebels;
        private GameSpeed _speed;

        public void Bind(TerritoryInfluence influence, RivalNations rivals, RebelForces rebels, GameSpeed speed)
        {
            _influence = influence;
            _rivals = rivals;
            _rebels = rebels;
            _speed = speed;
        }

        private void DrawAll()
        {
            _influence.CopyTo(_tiles);
            Draw(_fillMaterial, null);
            Draw(_mapView.RebelMaterial, HexWorld.Rebels);
            for (int rival = 0; rival < _mapView.RivalMaterials.Count; rival++)
            {
                Draw(_mapView.RivalMaterials[rival], rival);
            }
        }

        // attacker는 타일을 빼앗고 있는 국가의 번호다. 내가 얻고 있는 타일이면 null이다.
        private void Draw(Material material, int? attacker)
        {
            _matrices.Clear();
            var bounds = new Bounds(transform.position, Vector3.one);
            foreach (TileInfluence tile in _tiles)
            {
                if (tile.Progress < _minVisibleProgress || _influence.GetAttacker(tile.Coord) != attacker)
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
            var renderParams = new RenderParams(material)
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
            double seconds = _speed.Scale(Time.deltaTime);
            _rivals.Advance(seconds);
            _rebels.Advance(seconds);
            _influence.Advance(seconds);
            DrawAll();
        }
    }
}
