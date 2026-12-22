using System;
using System.Collections.Generic;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Auth;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Expansion;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        [SerializeField] private EconomyHudView _economyHud;
        [SerializeField] private ExpansionHudView _expansionHud;
        [SerializeField] private EconomyTicker _economyTicker;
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
        [SerializeField, Header("Economy")] private double _populationPerClick = 1d;
        [SerializeField] private double _incomePerPopulation = 0.02d;
        [SerializeField, Header("Expansion")] private double _expansionBase = 20d;
        [SerializeField] private double _expansionExponent = 1.9d;
        [SerializeField, Header("Saved Data (Dev)")] private int _savedRadius;
        [SerializeField] private List<Vector2Int> _savedOwned = new(); // x = q, y = r
        [SerializeField] private double _savedPopulation;
        [SerializeField] private double _savedMoney;

        private HexWorld _world;
        private NationEconomy _economy;
        private TerritoryExpansion _expansion;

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

        // 경제 수치의 공급원. 서버 연동 때 이 메서드만 바꾼다 (Economy FR-005).
        private EconomyConfig CreateEconomyConfig()
        {
            return new EconomyConfig(_populationPerClick, _incomePerPopulation);
        }

        // 확장 기준 인구 수치의 공급원. 기획 데이터 연동 때 이 메서드만 바꾼다 (Expansion FR-002).
        private ExpansionConfig CreateExpansionConfig()
        {
            return new ExpansionConfig(_expansionBase, _expansionExponent);
        }

        // 개발용 저장 데이터 입력이 비어 있으면 새 게임, 있으면 복원으로 만든다 (FR-019).
        // HEX-4에서 저장 데이터 입력을 서버에서 받은 데이터로 바꾼다.
        private bool TryCreateWorld(MapConfig config, out HexWorld world)
        {
            // 한쪽만 채운 입력은 실수이므로 복원으로 넘겨 도메인이 거부하게 한다.
            if (_savedRadius == 0 && _savedOwned.Count == 0)
            {
                world = HexWorld.CreateNew(_seed, config);
                return true;
            }

            var owned = new List<HexCoord>(_savedOwned.Count);
            foreach (Vector2Int coord in _savedOwned)
            {
                owned.Add(new HexCoord(coord.x, coord.y));
            }

            try
            {
                world = HexWorld.Restore(_seed, _savedRadius, owned, config);
                return true;
            }
            catch (ArgumentException exception)
            {
                // 새 게임으로 대신 시작하지 않는다 (EC-011).
                Debug.LogError($"저장 데이터로 시작할 수 없다: {exception.Message}", this);
                world = null;
                return false;
            }
        }

        // 개발용 시작 인구와 돈으로 경제를 만든다. 지도 저장 데이터와 따로 적용하며, 0이면 새 게임과 같다.
        // HEX-4에서 시작 인구와 돈을 서버에서 받은 데이터로 바꾼다.
        private bool TryCreateEconomy(HexWorld world, EconomyConfig config, out NationEconomy economy)
        {
            try
            {
                economy = new NationEconomy(world, config, _savedPopulation, _savedMoney);
                return true;
            }
            catch (ArgumentException exception)
            {
                // 0으로 대신 시작하지 않는다 (Economy EC-005).
                Debug.LogError($"저장 데이터로 시작할 수 없다: {exception.Message}", this);
                economy = null;
                return false;
            }
        }

        private void OnTileClicked(HexCoord coord)
        {
            // 인구가 바뀌기 전에 그때까지의 수입을 이전 인구로 반영한다 (Economy EC-002).
            _economyTicker.ApplyElapsed();

            // 획득보다 먼저 처리해야 획득한 그 클릭으로 인구가 늘지 않는다 (Economy EC-001).
            if (_economy.TryClickTile(coord))
            {
                return;
            }

            // 인구 조건과 확장 가능 여부는 도메인이 판정하고, 화면은 도메인 이벤트로 갱신된다.
            // 조건을 채우지 못한 클릭은 아무 일도 일으키지 않는다 (Expansion FR-005).
            _expansion.TryExpand(coord);
        }

        // 이동·줌 한계만 넓히고 카메라 위치와 줌은 유지한다 (FR-017).
        private void OnRingAdded(int newRadius, IReadOnlyList<HexCoord> ring)
        {
            _cameraRig.SetMapRadius(newRadius, _mapView.TileSize);
        }

        private void Start()
        {
            if (!AuthServices.CanEnterGame)
            {
                // 씬은 이번 프레임이 끝난 뒤에 바뀌므로 그 사이의 입력을 막는다 (Auth FR-005).
                _pointerInput.enabled = false;
                SceneManager.LoadScene(SceneNames.Login);
                return;
            }

            MapConfig config = CreateConfig();
            if (!TryCreateWorld(config, out _world))
            {
                // 도메인이 없는 동안 클릭과 카메라 조작을 막는다.
                _pointerInput.enabled = false;
                return;
            }

            EconomyConfig economyConfig = CreateEconomyConfig();
            if (!TryCreateEconomy(_world, economyConfig, out _economy))
            {
                _pointerInput.enabled = false;
                return;
            }

            _expansion = new TerritoryExpansion(_world, _economy, CreateExpansionConfig());

            _mapView.Bind(_world, _expansion);
            _cameraRig.ResetView();
            _cameraRig.SetMapRadius(_world.Radius, _mapView.TileSize);
            _economyHud.Bind(_economy);
            _expansionHud.Bind(_expansion);
            _economyTicker.Bind(_economy);
            _world.RingAdded += OnRingAdded;
            _pointerInput.TileClicked += OnTileClicked;
        }

        private void OnDestroy()
        {
            _pointerInput.TileClicked -= OnTileClicked;

            // 저장 데이터가 거부되거나 시작이 예외로 중단되면 도메인 없이 파괴될 수 있다.
            if (_world != null)
            {
                _world.RingAdded -= OnRingAdded;
            }
        }
    }
}
