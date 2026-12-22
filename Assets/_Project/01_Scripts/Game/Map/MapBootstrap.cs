using System.Collections.Generic;
using Hexpanse.Domain.Map;
using UnityEngine;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 시작 담당. 시드와 기획 데이터로 지도 도메인을 만들고 뷰와 카메라를 초기화한다.
    /// 서버 연동 전에는 고정 시드와 HexMapSpec 5.2 기본값을 쓴다 (FR-018).
    /// </summary>
    public sealed class MapBootstrap : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private MapCameraRig _cameraRig;
        [SerializeField] private MapPointerInput _pointerInput;
        [SerializeField] private int _seed = 12345;
        [SerializeField, Min(1)] private int _startRadius = 4;
        [SerializeField]
        private List<ResourceSpawnRuleSettings> _spawnRules = new()
        {
            new ResourceSpawnRuleSettings(1, 1, ResourceTier.Tier1, 0.15, 1),
            new ResourceSpawnRuleSettings(2, 3, ResourceTier.Tier1, 0.15, 0),
            new ResourceSpawnRuleSettings(3, 3, ResourceTier.Tier2, 0.10, 0),
            new ResourceSpawnRuleSettings(4, 0, ResourceTier.Tier1, 0.14, 0),
            new ResourceSpawnRuleSettings(4, 0, ResourceTier.Tier2, 0.10, 0),
            new ResourceSpawnRuleSettings(4, 0, ResourceTier.Tier3, 0.05, 0),
        };

        private HexWorld _world;

        // 시드·기획 데이터의 공급원. 서버 연동 때 이 메서드와 시드 출처만 바꾼다.
        private MapConfig CreateConfig()
        {
            var rules = new List<ResourceSpawnRule>(_spawnRules.Count);
            foreach (ResourceSpawnRuleSettings settings in _spawnRules)
            {
                rules.Add(settings.ToRule());
            }

            return new MapConfig(_startRadius, rules);
        }

        // 임시 연결 (FR-012). HEX-3에서 인구 조건 판정 뒤로 옮긴다.
        // 확장 가능 여부는 도메인이 판정하고, 화면은 도메인 이벤트로 갱신된다.
        private void OnTileClicked(HexCoord coord)
        {
            _world.TryClaim(coord);
        }

        // 이동·줌 한계만 넓히고 카메라 위치와 줌은 유지한다 (FR-017).
        private void OnRingAdded(int newRadius, IReadOnlyList<HexCoord> ring)
        {
            _cameraRig.SetMapRadius(newRadius, _mapView.TileSize);
        }

        private void Start()
        {
            MapConfig config = CreateConfig();
            _world = HexWorld.CreateNew(_seed, config);
            _mapView.Bind(_world);
            _cameraRig.ResetView();
            _cameraRig.SetMapRadius(_world.Radius, _mapView.TileSize);
            _world.RingAdded += OnRingAdded;
            _pointerInput.TileClicked += OnTileClicked;
        }

        private void OnDestroy()
        {
            _pointerInput.TileClicked -= OnTileClicked;

            // 시작이 예외로 중단되면 도메인 없이 파괴될 수 있다.
            if (_world != null)
            {
                _world.RingAdded -= OnRingAdded;
            }
        }
    }
}
