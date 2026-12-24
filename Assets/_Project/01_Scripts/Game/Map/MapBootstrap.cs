using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hexpanse.Domain.Achievements;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Festivals;
using Hexpanse.Domain.Map;
using Hexpanse.Domain.Rivals;
using Hexpanse.Game.Achievements;
using Hexpanse.Game.Auth;
using Hexpanse.Game.Capital;
using Hexpanse.Game.Development;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Events;
using Hexpanse.Game.Expansion;
using Hexpanse.Game.Facilities;
using Hexpanse.Game.Festivals;
using Hexpanse.Game.PlayerData;
using Hexpanse.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 시작 담당. 기획 데이터와 유저 데이터를 차례로 불러와 도메인을 복원하고 뷰와 카메라를 연결한다 (DesignData ADR-002).
    /// 씬의 기획 수치와 저장 데이터는 에디터에서 로그인을 생략했을 때만 쓴다.
    /// </summary>
    public sealed class MapBootstrap : MonoBehaviour
    {
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private MapCameraRig _cameraRig;
        [SerializeField] private MapPointerInput _pointerInput;
        [SerializeField] private MinimapView _minimap;
        [SerializeField] private EconomyHudView _economyHud;
        [SerializeField] private List<MaterialHudView> _materialHuds;
        [SerializeField] private ExpansionHudView _expansionHud;
        [SerializeField] private TerritoryEffectsView _territoryEffects;
        [SerializeField] private TerritoryInfluenceView _influenceView;
        [SerializeField] private TerritoryRiskView _riskView;
        [SerializeField] private TerritoryLossNotice _lossNotice;
        [SerializeField] private MilestoneBanner _milestoneBanner;
        [SerializeField] private DevelopmentLabelsView _developmentLabels;
        [SerializeField] private CapitalUpgradeButton _capitalUpgradeButton;
        [SerializeField] private FestivalButton _festivalButton;
        [SerializeField] private List<FacilityBuyButton> _facilityBuyButtons;
        [SerializeField] private FacilityPlacementPanel _placementPanel;
        [SerializeField] private FacilitySellPanel _sellPanel;
        [SerializeField] private ReinforcePanel _reinforcePanel;
        [SerializeField] private List<AutomationToggle> _automationToggles;
        [SerializeField] private FacilityPreviewView _facilityPreview;
        [SerializeField] private FacilityTooltipView _facilityTooltip;
        [SerializeField] private PopulationClickView _populationClick;
        [SerializeField] private TileEventsView _tileEventsView;
        [SerializeField] private AchievementsPanel _achievementsPanel;
        [SerializeField] private AchievementNotice _achievementNotice;
        [SerializeField] private GameSpeedButton _speedButton;
        [SerializeField] private EconomyTicker _economyTicker;
        [SerializeField] private PlayerLoadScreen _loadScreen;
        [SerializeField] private PlayerAutoSave _autoSave;
        [SerializeField] private OfflineIncomePopup _offlineIncomePopup;
        [SerializeField, Header("Dev (Login Skipped)")] private int _seed = 12345;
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
        [SerializeField, Header("Terrain")] private double _mountainThreshold = 0.68d;
        [SerializeField] private double _riverHalfWidth = 0.06d;
        [SerializeField, Header("Economy")] private double _populationPerClick = 1d;
        [SerializeField] private double _incomePerPopulation = 0.02d;
        [SerializeField, Header("Expansion")] private double _expansionBase = 20d;
        [SerializeField] private double _expansionExponent = 1.9d;
        [SerializeField] private List<int> _milestoneTiles = new() { 25, 50, 100 };
        [SerializeField, Header("Influence")] private double _influenceClaimSeconds = 60d;
        [SerializeField] private double _influenceGrowthBase = 2.267933155264d;
        [SerializeField] private double _influencePerTile = 1d;
        [SerializeField] private double _influenceFacilityBonus = 0.5d;
        [SerializeField] private double _influenceCapitalLevelBonus = 0.05d;
        [SerializeField] private double _influenceCapitalBonusMax = 0.5d;
        [SerializeField] private double _influenceDefenseRate = 1d;
        [SerializeField] private double _influenceNeutralBonusRate = 0.25d;
        [SerializeField] private double _influenceNeutralBonusMax = 0.5d;
        [SerializeField, Header("Rivals"), Min(0)] private int _rivalCount = 2;
        [SerializeField] private int _rivalDistance = 8;
        [SerializeField] private double _rivalClaimSeconds = 30d;
        [SerializeField] private int _rivalMaxTiles = 90;
        [SerializeField] private double _rivalInfluencePerTile = 1.2d;
        [SerializeField, Header("Defense")] private int _defenseClickCount = 100;
        [SerializeField] private double _defenseHoldSeconds = 300d;
        [SerializeField]
        private List<MaterialAmountSettings> _reinforceCosts = new()
        {
            new MaterialAmountSettings(MaterialKind.Wood, 100d),
            new MaterialAmountSettings(MaterialKind.Stone, 100d),
            new MaterialAmountSettings(MaterialKind.Iron, 200d),
        };
        [SerializeField, Header("Development")]
        private List<ResourceLevelSettings> _resourceLevels = new()
        {
            new ResourceLevelSettings(ResourceTier.Tier1, 1, 80d, 1d),
            new ResourceLevelSettings(ResourceTier.Tier1, 2, 320d, 3d),
            new ResourceLevelSettings(ResourceTier.Tier1, 3, 1280d, 9d),
            new ResourceLevelSettings(ResourceTier.Tier2, 1, 320d, 4d),
            new ResourceLevelSettings(ResourceTier.Tier2, 2, 1280d, 12d),
            new ResourceLevelSettings(ResourceTier.Tier2, 3, 5120d, 36d),
            new ResourceLevelSettings(ResourceTier.Tier3, 1, 1200d, 15d),
            new ResourceLevelSettings(ResourceTier.Tier3, 2, 4800d, 45d),
            new ResourceLevelSettings(ResourceTier.Tier3, 3, 19200d, 135d),
        };
        [SerializeField, Header("Capital")] private double _capitalBaseCost = 150d;
        [SerializeField] private double _capitalCostRate = 2.5d;
        [SerializeField] private double _capitalPopulationBonus = 0.1d;
        [SerializeField]
        private List<CapitalMaterialCostSettings> _capitalMaterialCosts = new()
        {
            new CapitalMaterialCostSettings(MaterialKind.Wheat, 2, 20d, 1.5d),
            new CapitalMaterialCostSettings(MaterialKind.Wood, 3, 20d, 1.5d),
            new CapitalMaterialCostSettings(MaterialKind.Stone, 4, 30d, 1.5d),
            new CapitalMaterialCostSettings(MaterialKind.Iron, 5, 30d, 1.5d),
            new CapitalMaterialCostSettings(MaterialKind.Fish, 6, 60d, 1.5d),
            new CapitalMaterialCostSettings(MaterialKind.Leather, 7, 90d, 1.5d),
            new CapitalMaterialCostSettings(MaterialKind.Tools, 8, 120d, 1.5d),
            new CapitalMaterialCostSettings(MaterialKind.Knowledge, 9, 60d, 1.5d),
        };
        [SerializeField, Header("Festival")] private int _festivalUnlockLevel = 6;
        [SerializeField] private double _festivalDurationSeconds = 300d;
        [SerializeField] private double _festivalPopulationBonus = 0.5d;
        [SerializeField]
        private List<MaterialAmountSettings> _festivalCosts = new()
        {
            new MaterialAmountSettings(MaterialKind.Wheat, 1000d),
            new MaterialAmountSettings(MaterialKind.Fish, 600d),
            new MaterialAmountSettings(MaterialKind.Leather, 300d),
        };
        [SerializeField] private double _festivalCostRate = 1.5d;
        [SerializeField, Header("Facilities")] private double _facilityRefundRate = 0.5d;
        [SerializeField]
        private List<FacilitySettings> _facilitySettings = new()
        {
            new FacilitySettings(FacilityKind.Farm, 100d, 1.5d, 1d, 0.25d, 1, 1d, 0.5d),
            new FacilitySettings(FacilityKind.Lumberyard, 150d, 1.5d, 0d, 0.25d, 2, 1d, 0d,
                new MaterialAmountSettings(MaterialKind.Wheat, 20d)),
            new FacilitySettings(FacilityKind.Temple, 200d, 1.5d, 1d, 2d, 2, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Wood, 30d)),
            new FacilitySettings(FacilityKind.Quarry, 300d, 1.5d, 0d, 0d, 3, 1d, 1d,
                new MaterialAmountSettings(MaterialKind.Wheat, 30d), new MaterialAmountSettings(MaterialKind.Wood, 30d)),
            new FacilitySettings(FacilityKind.Market, 400d, 1.5d, 0.25d, 0.05d, 3, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Wood, 40d), new MaterialAmountSettings(MaterialKind.Stone, 20d)),
            new FacilitySettings(FacilityKind.Mine, 600d, 1.5d, 0.5d, 0d, 4, 1d, 1d,
                new MaterialAmountSettings(MaterialKind.Stone, 60d)),
            new FacilitySettings(FacilityKind.Fishery, 900d, 1.5d, 5d, 0d, 5, 1d, 0.5d,
                new MaterialAmountSettings(MaterialKind.Wood, 60d), new MaterialAmountSettings(MaterialKind.Iron, 20d)),
            new FacilitySettings(FacilityKind.Ranch, 1800d, 1.5d, 3d, 0.25d, 6, 1d, 0d,
                new MaterialAmountSettings(MaterialKind.Wheat, 200d), new MaterialAmountSettings(MaterialKind.Fish, 60d)),
            new FacilitySettings(FacilityKind.Smithy, 3500d, 1.5d, 0.05d, 0.25d, 7, 1d, 0d,
                new MaterialAmountSettings(MaterialKind.Stone, 200d), new MaterialAmountSettings(MaterialKind.Iron, 100d)),
            new FacilitySettings(FacilityKind.Library, 7500d, 1.5d, 5d, 0.25d, 8, 1d, 0d,
                new MaterialAmountSettings(MaterialKind.Leather, 120d), new MaterialAmountSettings(MaterialKind.Tools, 80d)),
            new FacilitySettings(FacilityKind.Fortress, 12000d, 1d, 2d, 1d, 6, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Wood, 150d), new MaterialAmountSettings(MaterialKind.Stone, 150d),
                new MaterialAmountSettings(MaterialKind.Iron, 80d)),
            new FacilitySettings(FacilityKind.Lighthouse, 40000d, 1d, 1d, 3d, 8, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Wood, 300d), new MaterialAmountSettings(MaterialKind.Tools, 60d)),
            new FacilitySettings(FacilityKind.Pyramid, 150000d, 1d, 0.5d, 0d, 10, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Stone, 600d), new MaterialAmountSettings(MaterialKind.Knowledge, 100d)),
            new FacilitySettings(FacilityKind.Sphinx, 20000d, 1d, 1d, 2d, 7, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Wheat, 300d), new MaterialAmountSettings(MaterialKind.Stone, 200d),
                new MaterialAmountSettings(MaterialKind.Iron, 100d)),
            new FacilitySettings(FacilityKind.Outpost, 1000d, 1d, 0d, 0d, 3, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Wheat, 40d), new MaterialAmountSettings(MaterialKind.Stone, 20d)),
            new FacilitySettings(FacilityKind.SurveyOffice, 2000d, 1d, 0d, 0d, 4, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Wheat, 60d), new MaterialAmountSettings(MaterialKind.Wood, 60d),
                new MaterialAmountSettings(MaterialKind.Stone, 60d)),
            new FacilitySettings(FacilityKind.Workshop, 4000d, 1d, 0d, 0d, 5, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Wheat, 100d), new MaterialAmountSettings(MaterialKind.Iron, 40d)),
            new FacilitySettings(FacilityKind.ConstructionOffice, 8000d, 1d, 0d, 0d, 6, 0d, 0d,
                new MaterialAmountSettings(MaterialKind.Wheat, 150d), new MaterialAmountSettings(MaterialKind.Wood, 150d),
                new MaterialAmountSettings(MaterialKind.Iron, 80d)),
        };
        [SerializeField, Header("Tile Events")] private double _eventIntervalSeconds = 60d;
        [SerializeField] private double _eventDurationSeconds = 30d;
        [SerializeField] private double _eventRewardSeconds = 20d;
        [SerializeField] private double _eventRewardMinimum = 20d;
        [SerializeField] private double _eventStormChance = 0.35d;
        [SerializeField] private int _eventStormFacilityCount = 3;
        [SerializeField] private double _eventRebellionChance = 0.15d;
        [SerializeField] private int _eventRebellionMinimumTiles = 10;
        [SerializeField] private double _rebelExpandSeconds = 60d;
        [SerializeField, Header("Offline Income")] private double _offlineMaxHours = 8d;
        [SerializeField] private double _offlineEfficiency = 1d;
        [SerializeField, Header("Achievements")] private List<AchievementGoalSettings> _achievementGoals = new();
        [SerializeField, Header("Saved Data (Dev)")] private int _savedRadius;
        [SerializeField] private List<Vector2Int> _savedOwned = new(); // x = q, y = r
        [SerializeField] private double _savedPopulation;
        [SerializeField] private double _savedMoney;
        [SerializeField] private List<MaterialAmountSettings> _savedMaterials = new();
        [SerializeField, Min(0)] private int _savedCapitalLevel; // 0이면 레벨이 없는 저장 데이터
        [SerializeField] private List<Vector3Int> _savedDeveloped = new(); // x = q, y = r, z = 단계
        [SerializeField] private List<Vector3Int> _savedFacilities = new(); // x = q, y = r, z = FacilityKind
        [SerializeField] private bool _savedAutoPlace;
        [SerializeField] private bool _savedAutoExpand;
        [SerializeField] private bool _savedAutoDevelop;
        [SerializeField] private bool _savedAutoConstruct;
        [SerializeField, Min(0)] private int _savedOfflineSeconds;

        private GameDesignData _designData;
        private HexWorld _world;
        private NationEconomy _economy;
        private TerritoryExpansion _expansion;
        private ResourceDevelopment _development;
        private NationCapital _capital;
        private NationFestival _festival;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private AutoExpansion _autoExpansion;
        private AutoDevelopment _autoDevelopment;
        private AutoConstruction _autoConstruction;
        private RivalNations _rivals;
        private TerritoryInfluence _influence;
        private TerritoryDefense _defense;
        private TileEvents _tileEvents;
        private RebelForces _rebels;
        private NationAchievements _achievements;

        private MapConfig CreateDevMapConfig()
        {
            var rules = new List<ResourceSpawnRule>(_spawnRules.Count);
            foreach (ResourceSpawnRuleSettings settings in _spawnRules)
            {
                rules.Add(settings.ToRule());
            }

            return new MapConfig(_startRadius, rules, new TerrainConfig(_mountainThreshold, _riverHalfWidth));
        }

        private DevelopmentConfig CreateDevDevelopmentConfig()
        {
            return new DevelopmentConfig(_resourceLevels.Select(settings => settings.ToLevel()));
        }

        // 로그인을 생략했을 때만 쓴다. 실제 로그인에서 받지 못한 수치를 대신하지 않는다 (DesignData FR-006).
        private GameDesignData CreateDevDesignData()
        {
            return new GameDesignData(
                CreateDevMapConfig(),
                new EconomyConfig(_populationPerClick, _incomePerPopulation),
                new ExpansionConfig(_expansionBase, _expansionExponent),
                new InfluenceConfig(
                    _influenceClaimSeconds, _influenceGrowthBase, _influencePerTile, _influenceFacilityBonus, _influenceCapitalLevelBonus,
                    _influenceCapitalBonusMax, _influenceDefenseRate, _rivalInfluencePerTile,
                    _influenceNeutralBonusRate, _influenceNeutralBonusMax),
                new RivalConfig(_rivalCount, _rivalDistance, _rivalClaimSeconds, _rivalMaxTiles),
                new DefenseConfig(_defenseClickCount, _defenseHoldSeconds, _reinforceCosts.ConvertAll(settings => settings.ToAmount())),
                CreateDevDevelopmentConfig(),
                new CapitalConfig(
                    _capitalBaseCost, _capitalCostRate, _capitalPopulationBonus,
                    _capitalMaterialCosts.ConvertAll(settings => settings.ToCost())),
                new FestivalConfig(
                    _festivalUnlockLevel, _festivalDurationSeconds, _festivalPopulationBonus, _festivalCosts.ConvertAll(settings => settings.ToAmount()),
                    _festivalCostRate),
                new FacilityConfig(_facilitySettings.Select(settings => settings.ToStats()), _facilityRefundRate),
                new TileEventConfig(
                    _eventIntervalSeconds, _eventDurationSeconds, _eventRewardSeconds, _eventRewardMinimum, _eventStormChance,
                    _eventStormFacilityCount, new RebellionConfig(_eventRebellionChance, _eventRebellionMinimumTiles, _rebelExpandSeconds)),
                new OfflineIncomeConfig(_offlineMaxHours, _offlineEfficiency),
                new MilestoneConfig(_milestoneTiles),
                new AchievementConfig(_achievementGoals.Select(settings => settings.ToGoals())));
        }

        // 개발용 저장 데이터 입력이 비어 있으면 새 게임의 상태로 시작한다 (HexMapView FR-019).
        private PlayerSaveData CreateDevSaveData()
        {
            List<DevelopedTile> developedTiles = _savedDeveloped.ConvertAll(tile => new DevelopedTile(new HexCoord(tile.x, tile.y), tile.z));
            List<PlacedFacility> placedFacilities = _savedFacilities.ConvertAll(
                facility => new PlacedFacility(new HexCoord(facility.x, facility.y), (FacilityKind)facility.z));

            MaterialAmount[] savedMaterials = _savedMaterials.Select(material => material.ToAmount()).ToArray();
            int? capitalLevel = _savedCapitalLevel == 0 ? null : _savedCapitalLevel;

            // 한쪽만 채운 입력은 실수이므로 그대로 넘겨 도메인이 거부하게 한다.
            if (_savedRadius == 0 && _savedOwned.Count == 0)
            {
                return new PlayerSaveData(
                    _seed, _startRadius, new[] { HexCoord.Zero }, _savedPopulation, _savedMoney, savedMaterials, capitalLevel,
                    developedTiles, placedFacilities, Array.Empty<TileInfluence>(), Array.Empty<RivalTerritory>(), Array.Empty<HexCoord>(), default,
                    Array.Empty<AchievementRecord>(), _savedAutoPlace, _savedAutoExpand, _savedAutoDevelop, _savedAutoConstruct);
            }

            var ownedTiles = new List<HexCoord>(_savedOwned.Count);
            foreach (Vector2Int coord in _savedOwned)
            {
                ownedTiles.Add(new HexCoord(coord.x, coord.y));
            }

            return new PlayerSaveData(
                _seed, _savedRadius, ownedTiles, _savedPopulation, _savedMoney, savedMaterials, capitalLevel,
                developedTiles, placedFacilities, Array.Empty<TileInfluence>(), Array.Empty<RivalTerritory>(), Array.Empty<HexCoord>(), default,
                Array.Empty<AchievementRecord>(), _savedAutoPlace, _savedAutoExpand, _savedAutoDevelop, _savedAutoConstruct);
        }

        private bool TryRestore(PlayerSaveData saveData)
        {
            try
            {
                HexWorld world = HexWorld.Restore(saveData.Seed, saveData.Radius, saveData.OwnedTiles, _designData.Map);
                _economy = new NationEconomy(world, _designData.Economy, saveData.Population, saveData.Money, new NationMaterials(saveData.Materials.ToArray()));
                _development = new ResourceDevelopment(world, _economy, _designData.Development, saveData.DevelopedTiles);
                int capitalLevel = saveData.CapitalLevel ?? _designData.Facilities.GetRequiredCapitalLevel(saveData.PlacedFacilities);
                _capital = new NationCapital(_economy, _designData.Capital, capitalLevel);
                _festival = new NationFestival(_economy, _capital, _designData.Festival, saveData.Festival);
                _facilities = new NationFacilities(world, _economy, _development, _capital, _designData.Facilities, saveData.PlacedFacilities);
                _placement = new FacilityPlacement(
                    _facilities, new FacilitySiteSelector(world, _development, _facilities), count => UnityEngine.Random.Range(0, count),
                    () => _facilities.HasFacility(FacilityKind.SurveyOffice), saveData.IsAutoPlaceEnabled);
                _expansion = new TerritoryExpansion(world, _economy, _designData.Expansion);
                _autoExpansion = new AutoExpansion(
                    world, _economy, _expansion, count => UnityEngine.Random.Range(0, count), () => _facilities.HasFacility(FacilityKind.Outpost),
                    saveData.IsAutoExpandEnabled);
                _autoDevelopment = new AutoDevelopment(
                    world, _economy, _development, _placement, () => _facilities.HasFacility(FacilityKind.Workshop), saveData.IsAutoDevelopEnabled);
                _autoConstruction = new AutoConstruction(
                    world, _economy, _capital, _facilities, _placement, () => _facilities.HasFacility(FacilityKind.ConstructionOffice),
                    saveData.IsAutoConstructEnabled);
                _rivals = new RivalNations(world, _designData.Rivals, saveData.Rivals, count => UnityEngine.Random.Range(0, count));
                world.AddRebelTiles(saveData.RebelTiles);
                _influence = new TerritoryInfluence(world, _designData.Influence, _facilities, _capital, saveData.InfluencedTiles);
                _defense = new TerritoryDefense(world, _influence, _economy.Materials, _designData.Defense);
                _tileEvents = new TileEvents(
                    world, _economy, _facilities, _designData.TileEvents, count => UnityEngine.Random.Range(0, count), () => UnityEngine.Random.value);
                _rebels = new RebelForces(
                    world, _influence, _tileEvents, _designData.TileEvents.Rebellion, count => UnityEngine.Random.Range(0, count));
                _achievements = new NationAchievements(
                    _designData.Achievements, saveData.Achievements, world, _economy, _development, _capital, _facilities, _festival, _defense, _tileEvents);
                _world = world;
                return true;
            }
            catch (Exception exception) when (exception is ArgumentException or OverflowException)
            {
                // 새 게임으로 대신 시작하지 않는다 (PlayerData FR-004).
                Debug.LogError($"저장 데이터로 시작할 수 없다: {exception.Message}", this);
                return false;
            }
        }

        private void OnTileClicked(HexCoord coord)
        {
            // 인구, 개발 수입, 시설 효과가 바뀌기 전에 그때까지의 시간을 이전 값으로 반영한다 (Economy EC-002, Facility EC-005).
            _economyTicker.ApplyElapsed();

            // 배치 모드의 클릭은 놓지 못해도 개발, 인구, 확장으로 넘어가지 않는다 (Facility Spec 5.3).
            if (_placement.SelectedKind.HasValue)
            {
                _placement.TryPlace(coord);
                return;
            }

            // 빼앗기고 있는 타일의 클릭은 다른 일이 함께 일어나도 방어로 센다.
            bool isDefending = _defense.TryClick(coord);
            if (isDefending)
            {
                ShowDefense(coord);
            }

            // 지켜야 하는 타일에서는 판매보다 방어를 먼저 안내한다.
            _reinforcePanel.Show(coord);
            if (_reinforcePanel.IsShown)
            {
                _sellPanel.Hide();
            }

            // 사건은 곧 사라지므로 개발과 인구보다 먼저 해결한다.
            TileEventKind? eventKind = _tileEvents.ActiveKind;
            if (eventKind.HasValue && _tileEvents.TryResolve(coord, out TileEventReward reward))
            {
                _populationClick.ShowText(TileEventFormat.FormatResult(eventKind.Value, reward));
                return;
            }

            // 개발할 수 있는 자원 타일이면 인구보다 개발이 먼저다 (ResourceDevelopment FR-006).
            if (_development.TryDevelop(coord))
            {
                return;
            }

            // 시설을 클릭하면 인구가 늘면서 판매 안내도 열리고, 다른 타일을 클릭하면 닫힌다.
            if (!_reinforcePanel.IsShown)
            {
                _sellPanel.Show(coord);
            }

            // 획득보다 먼저 처리해야 획득한 그 클릭으로 인구가 늘지 않는다 (Economy EC-001).
            if (_economy.TryClickTile(coord))
            {
                // 지키는 동안에는 늘어난 인구 대신 방어한 수를 보여 준다.
                if (!isDefending)
                {
                    _populationClick.ShowGain(_economy.PopulationPerClick);
                }

                return;
            }

            // 인구 조건과 확장 가능 여부는 도메인이 판정하고, 화면은 도메인 이벤트로 갱신된다.
            // 조건을 채우지 못한 클릭은 아무 일도 일으키지 않는다 (Expansion FR-005).
            if (_expansion.TryExpand(coord))
            {
                FocusOnTile(coord);
            }
        }

        private void ShowDefense(HexCoord coord)
        {
            if (_influence.GetHoldSeconds(coord) > 0d)
            {
                _populationClick.ShowText("방어 완료");
                return;
            }

            _populationClick.ShowText(InfluenceFormat.FormatDefense(_defense.GetClickCount(coord), _defense.RequiredClicks));
        }

        // 자원을 쓰고 저장하기 전에 나가면 자원만 되돌아오거나 고정이 사라지므로 기다리지 않는다.
        private void OnDefended(HexCoord coord)
        {
            _autoSave.RequestImmediateSave();
        }

        // 자동 확장과 자동 건설은 짧은 간격으로 이어지므로 따라가지 않는다. 직접 확장하거나 시설을 놓았을 때만 옮긴다.
        private void FocusOnTile(HexCoord coord)
        {
            _cameraRig.FocusOn(_mapView.GetTileView(coord).transform.position);
        }

        private void OnFacilityPlaced(HexCoord coord)
        {
            if (!_autoConstruction.IsBuilding)
            {
                FocusOnTile(coord);
            }
        }

        // 이동·줌 한계만 넓히고 카메라 위치와 줌은 유지한다 (FR-017).
        private void OnRingAdded(int newRadius, IReadOnlyList<HexCoord> ring)
        {
            _cameraRig.SetMapRadius(newRadius, _mapView.TileSize);
        }

        private void GrantOfflineIncome(int offlineSeconds)
        {
            var income = new OfflineIncome(_designData.OfflineIncome, offlineSeconds, _economy.IncomePerSecond);

            // 처음 접속한 계정이 시작하자마자 저장하지 않게 한다 (OfflineIncome EC-001).
            if (income.Money <= 0d)
            {
                return;
            }

            _economy.Earn(income.Money);
            _autoSave.RequestImmediateSave();

            // 팝업은 결과만 알린다. 닫지 않고 나가도 받은 돈은 그대로다 (OfflineIncome ADR-001).
            if (income.ShouldAnnounce)
            {
                _offlineIncomePopup.Show(income, _designData.OfflineIncome.MaxHours);
            }
        }

        private void BindAutomationToggle(AutomationToggle toggle)
        {
            switch (toggle.RequiredKind)
            {
                case FacilityKind.Outpost:
                    toggle.Bind(_facilities, () => _autoExpansion.IsEnabled, _autoExpansion.SetEnabled);
                    break;
                case FacilityKind.SurveyOffice:
                    toggle.Bind(_facilities, () => _placement.IsAutoPlaceEnabled, _placement.SetAutoPlaceEnabled);
                    break;
                case FacilityKind.Workshop:
                    toggle.Bind(_facilities, () => _autoDevelopment.IsEnabled, isOn => ChangeAfterElapsed(() => _autoDevelopment.SetEnabled(isOn)));
                    break;
                case FacilityKind.ConstructionOffice:
                    toggle.Bind(_facilities, () => _autoConstruction.IsEnabled, isOn => ChangeAfterElapsed(() => _autoConstruction.SetEnabled(isOn)));
                    break;
            }
        }

        // 켜자마자 돈을 쓰고 수입이 바뀔 수 있으므로 그때까지의 시간을 이전 수입으로 반영한다.
        private void ChangeAfterElapsed(Action change)
        {
            _economyTicker.ApplyElapsed();
            change();
        }

        private void BeginGame(int offlineSeconds)
        {
            GameSpeed speed = GameSpeedButton.LoadSpeed();

            // 지도와 글자가 카메라 각도를 읽으므로 먼저 맞춘다.
            _cameraRig.ResetView();
            _cameraRig.SetMapRadius(_world.Radius, _mapView.TileSize);
            _mapView.Bind(_world, _expansion, _facilities, _placement);
            _minimap.Bind(_world, _mapView.TileSize);
            var milestones = new TerritoryMilestones(_world, _designData.Milestones);
            _territoryEffects.Bind(_world, _expansion, _placement, milestones);
            _influenceView.Bind(_influence, _rivals, _rebels, speed);
            _riskView.Bind(_influence);
            _lossNotice.Bind(new TerritoryLosses(_world));
            _milestoneBanner.Bind(milestones);
            _economyHud.Bind(_economy);
            foreach (MaterialHudView materialHud in _materialHuds)
            {
                materialHud.Bind(_economy.Materials);
            }

            _expansionHud.Bind(_expansion);
            _developmentLabels.Bind(_world, _economy, _development);
            _capitalUpgradeButton.Bind(_economy, _capital, _economyTicker);
            _festivalButton.Bind(_economy, _capital, _festival, _economyTicker);
            foreach (FacilityBuyButton buyButton in _facilityBuyButtons)
            {
                buyButton.Bind(_world, _economy, _capital, _facilities, _placement, _economyTicker);
            }

            _economyTicker.Bind(_economy, speed);
            _speedButton.Bind(speed, _economyTicker);
            _placementPanel.Bind(_placement, _economyTicker);
            _sellPanel.Bind(_facilities, _placement, _economyTicker);
            _reinforcePanel.Bind(_influence, _defense, _placement, _economyTicker);
            foreach (AutomationToggle toggle in _automationToggles)
            {
                BindAutomationToggle(toggle);
            }

            _facilityPreview.Bind(_facilities, _placement);
            _facilityTooltip.Bind(_world, _capital, _festival, _facilities, _placement, _influence, _defense);
            _populationClick.Bind(_world);
            _tileEventsView.Bind(_tileEvents);
            _achievementsPanel.Bind(_achievements);
            _achievementNotice.Bind(_achievements);
            _world.RingAdded += OnRingAdded;
            _facilities.FacilityPlaced += OnFacilityPlaced;
            _festival.Started += _autoSave.RequestImmediateSave;
            _defense.Defended += OnDefended;
            _pointerInput.TileClicked += OnTileClicked;

            if (!AuthServices.IsLoginSkipped)
            {
                var saver = new PlayerDataSaver(
                    AuthServices.Session, new RealtimeClock(),
                    () => PlayerSaveData.Capture(
                        _world, _economy, _development, _capital, _facilities, _influence, _rivals, _festival, _achievements, _placement, _autoExpansion,
                        _autoDevelopment, _autoConstruction));
                _autoSave.Bind(_world, _economy, _development, _capital, _facilities, _placement, _autoExpansion, _autoDevelopment, _autoConstruction, saver);
            }

            _pointerInput.enabled = true;
            _loadScreen.Hide();

            // 저장된 상태의 수입으로 계산하도록 확장보다 먼저 지급한다 (OfflineIncome FR-004).
            GrantOfflineIncome(offlineSeconds);

            // 화면과 저장이 획득과 개발 알림을 받을 수 있게 된 뒤에 요청한다 (AutoExpand ADR-001).
            _autoExpansion.ExpandWhileReady();
            _autoDevelopment.DevelopWhileReady();
            _autoConstruction.BuildWhileReady();
        }

        private async UniTaskVoid LoadAndBeginAsync(CancellationToken cancellationToken)
        {
            PlayerSaveData saveData;
            int offlineSeconds;
            if (AuthServices.IsLoginSkipped)
            {
                _designData = CreateDevDesignData();
                saveData = CreateDevSaveData();
                offlineSeconds = _savedOfflineSeconds;
            }
            else
            {
                _loadScreen.ShowLoading();
                DesignLoadResult designResult = await AuthServices.DesignDataLoader.LoadAsync(cancellationToken);
                switch (designResult.Status)
                {
                    case DesignLoadStatus.Unavailable:
                        _loadScreen.ShowDesignUnavailable();
                        return;
                    case DesignLoadStatus.Unreadable:
                        Debug.LogError($"기획 데이터를 쓸 수 없다: {designResult.Error}", this);
                        _loadScreen.ShowDesignUnreadable();
                        return;
                }

                _designData = designResult.Data;
                PlayerLoadResult result = await new PlayerDataLoader(AuthServices.Session, AuthServices.StartupRetry).LoadAsync(cancellationToken);
                switch (result.Status)
                {
                    case PlayerLoadStatus.SessionEnded:
                        // 로그인 씬으로 보내는 일은 SessionExpiryHandler가 한다.
                        return;
                    case PlayerLoadStatus.Unavailable:
                        _loadScreen.ShowUnavailable();
                        return;
                    case PlayerLoadStatus.Unreadable:
                        _loadScreen.ShowUnreadable();
                        return;
                }

                saveData = result.SaveData;
                offlineSeconds = result.OfflineSeconds;
            }

            if (!TryRestore(saveData))
            {
                _loadScreen.ShowUnreadable();
                return;
            }

            BeginGame(offlineSeconds);
        }

        private void BeginLoading()
        {
            LoadAndBeginAsync(destroyCancellationToken).Forget();
        }

        private void Start()
        {
            // 도메인이 없는 동안 클릭과 카메라 조작을 막는다.
            _pointerInput.enabled = false;
            if (!AuthServices.CanEnterGame)
            {
                SceneManager.LoadScene(SceneNames.Login);
                return;
            }

            _loadScreen.RetryRequested += BeginLoading;
            BeginLoading();
        }

        private void OnDestroy()
        {
            _loadScreen.RetryRequested -= BeginLoading;
            _pointerInput.TileClicked -= OnTileClicked;

            // 저장 데이터가 거부되거나 시작이 예외로 중단되면 도메인 없이 파괴될 수 있다.
            if (_world != null)
            {
                _world.RingAdded -= OnRingAdded;
                _facilities.FacilityPlaced -= OnFacilityPlaced;
                _festival.Started -= _autoSave.RequestImmediateSave;
                _defense.Defended -= OnDefended;
            }
        }
    }
}
