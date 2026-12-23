using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Festivals;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Capital;
using Hexpanse.Game.Expansion;
using Hexpanse.Game.Festivals;
using Hexpanse.Game.Map;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 수도와 축제, 건설 버튼, 내 타일, 다른 국가의 타일, 산과 강, 영향력을 받는 타일에 마우스를 올리면 설명을 보여 준다. 건설 버튼이면 같은 종류의 시설이 있는 타일도 강조한다.
    /// </summary>
    public sealed class FacilityTooltipView : MonoBehaviour
    {
        [SerializeField] private MapPointerInput _pointerInput;
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private Camera _camera;
        [SerializeField] private CapitalUpgradeButton _capitalButton;
        [SerializeField] private FestivalButton _festivalButton;
        [SerializeField] private List<FacilityBuyButton> _buyButtons;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;

        [Header("Layout (Canvas Units)")]
        [SerializeField, Min(0f)] private float _buttonGap = 12f;
        [SerializeField, Min(0f)] private float _tileGap = 60f;
        [SerializeField, Min(0f)] private float _screenMargin = 16f;

        private HexWorld _world;
        private NationCapital _capital;
        private NationFestival _festival;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private TerritoryInfluence _influence;
        private TerritoryDefense _defense;
        private RectTransform _canvasRect;

        public void Bind(
            HexWorld world, NationCapital capital, NationFestival festival, NationFacilities facilities, FacilityPlacement placement,
            TerritoryInfluence influence, TerritoryDefense defense)
        {
            _world = world;
            _capital = capital;
            _festival = festival;
            _facilities = facilities;
            _placement = placement;
            _influence = influence;
            _defense = defense;
        }

        private void Awake()
        {
            _canvasRect = (RectTransform)GetComponentInParent<Canvas>().transform;
            _panel.gameObject.SetActive(false);
        }

        private FacilityBuyButton FindHoveredButton()
        {
            foreach (FacilityBuyButton button in _buyButtons)
            {
                if (button.IsHovered)
                {
                    return button;
                }
            }

            return null;
        }

        // 주인이 있는 타일은 주는 영향력을, 주인이 바뀔 수 있는 타일은 쌓인 영향도를 알린다. 둘 다 아니면 빈 글자다.
        private string FormatInfluence(HexCoord coord)
        {
            bool isOwned = _world.IsOwned(coord);
            string influence = isOwned || _world.GetRival(coord).HasValue ? InfluenceFormat.FormatOwned(_influence.GetInfluence(coord)) : string.Empty;
            string contest = isOwned ? FormatDefended(coord) : FormatInfluenced(coord);
            return string.Join("\n", new[] { influence, contest }.Where(line => line.Length > 0));
        }

        // 막아 내고 있는 내 타일은 쌓인 영향도가 있을 때만 알린다.
        private string FormatDefended(HexCoord coord)
        {
            double holdSeconds = _influence.GetHoldSeconds(coord);
            if (holdSeconds > 0d)
            {
                return InfluenceFormat.FormatHeld(holdSeconds);
            }

            double progress = _influence.GetProgress(coord);
            if (_influence.IsAtRisk(coord))
            {
                return InfluenceFormat.FormatAttacked(
                    progress, _influence.GetRemainingSeconds(coord), _defense.GetClickCount(coord), _defense.RequiredClicks);
            }

            return progress > 0d ? InfluenceFormat.FormatRetreating(progress) : string.Empty;
        }

        private string FormatInfluenced(HexCoord coord)
        {
            return _influence.IsContested(coord)
                ? InfluenceFormat.FormatInfluenced(
                    _influence.GetProgress(coord), _influence.GetEffectiveInfluence(coord), _influence.GetRemainingSeconds(coord))
                : string.Empty;
        }

        private string GetTileTitle(HexCoord coord, ResourceTier tier, TerrainKind terrain)
        {
            if (_world.IsCapital(coord))
            {
                return "수도";
            }

            if (_world.GetRival(coord) is int rival)
            {
                return _world.IsRivalCapital(coord) ? $"{RivalNames.GetName(rival)} 수도" : RivalNames.GetName(rival);
            }

            if (tier != ResourceTier.None)
            {
                return "자원";
            }

            string terrainName = TerrainFormat.GetName(terrain);
            return terrainName.Length > 0 ? terrainName : "평지";
        }

        // 놓인 시설이 있으면 시설을, 없으면 지형과 영향력을 설명한다.
        private bool TryShowTile(HexCoord coord)
        {
            if (_facilities.TryGetFacility(coord, out FacilityKind kind))
            {
                string facilityBody = _facilities.IsSuspended(coord)
                    ? FacilityTooltipFormat.SuspendedText
                    : FacilityTooltipFormat.FormatPlaced(
                        _facilities.GetStats(kind), _facilities.CalculateOutput(kind, coord), _facilities.CalculateMaterialOutput(kind, coord));
                Show(FacilityNames.GetName(kind), $"{facilityBody}\n{FormatInfluence(coord)}");
                return true;
            }

            // 자원 타일과 다른 국가의 타일에는 시설을 지을 수 없으므로 지형의 보너스도 없다.
            _world.TryGetTile(coord, out ResourceTier tier);
            TerrainKind terrain = _world.GetTerrain(coord);
            IEnumerable<string> rules = tier == ResourceTier.None && !_world.IsCapital(coord) && !_world.GetRival(coord).HasValue
                ? _facilities.GetFavoringStats(terrain).Select(TerrainFormat.FormatTerrainRule)
                : Enumerable.Empty<string>();
            string body = string.Join("\n", rules.Append(FormatInfluence(coord)).Where(line => line.Length > 0));
            if (body.Length == 0)
            {
                return false;
            }

            Show(GetTileTitle(coord, tier, terrain), body);
            return true;
        }

        private void Show(string title, string body)
        {
            _panel.gameObject.SetActive(true);

            // 같은 글자를 다시 넣으면 TextMeshPro가 메시를 새로 만들지 않는다.
            _titleText.text = title;
            _bodyText.text = body;

            // 크기를 알아야 화면 안에 놓을 수 있다.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_panel);
        }

        // 버튼이 화면 오른쪽에 세로로 놓이므로 다른 버튼을 가리지 않게 왼쪽에 놓는다.
        private void PlaceBesideButton(Component button)
        {
            var buttonRect = (RectTransform)button.transform;
            Vector2 buttonLeft = _canvasRect.InverseTransformPoint(buttonRect.TransformPoint(new Vector2(buttonRect.rect.xMin, buttonRect.rect.center.y)));
            SetCenter(buttonLeft - new Vector2(_buttonGap + (_panel.rect.width * 0.5f), 0f));
        }

        // 오른쪽에 놓고, 넘치면 왼쪽에 놓는다.
        private void PlaceBesideTile(HexCoord coord)
        {
            Vector2 tile = _canvasRect.InverseTransformPoint(_camera.WorldToScreenPoint(_mapView.GetTileView(coord).transform.position));
            float offset = _tileGap + (_panel.rect.width * 0.5f);
            bool overflows = tile.x + offset + (_panel.rect.width * 0.5f) > _canvasRect.rect.xMax - _screenMargin;
            SetCenter(tile + new Vector2(overflows ? -offset : offset, 0f));
        }

        private void SetCenter(Vector2 center)
        {
            Rect canvas = _canvasRect.rect;
            Vector2 margin = (_panel.rect.size * 0.5f) + new Vector2(_screenMargin, _screenMargin);
            _panel.localPosition = new Vector3(
                Mathf.Clamp(center.x, canvas.xMin + margin.x, canvas.xMax - margin.x),
                Mathf.Clamp(center.y, canvas.yMin + margin.y, canvas.yMax - margin.y));
        }

        private void Update()
        {
            // 저장 데이터가 거부되면 연결 없이 남는다.
            if (_facilities == null)
            {
                return;
            }

            // 효과와 비용은 마우스를 올려 둔 동안에도 바뀌므로 매번 다시 묻는다.
            FacilityBuyButton button = FindHoveredButton();
            _mapView.HighlightFacilities(button != null ? button.Kind : null);
            if (button != null)
            {
                FacilityKind buyKind = button.Kind;
                Show(FacilityNames.GetName(buyKind), FacilityTooltipFormat.FormatPurchase(
                    _facilities.GetStats(buyKind), _facilities.GetBaseOutput(buyKind), _facilities.GetNextCost(buyKind),
                    _facilities.GetNextMaterialCosts(buyKind)));
                PlaceBesideButton(button);
                return;
            }

            if (_capitalButton.IsHovered)
            {
                Show("수도", CapitalTooltipFormat.Format(
                    _capital.PopulationBonus, _facilities.GetUnlockedAt(_capital.Level + 1), _capital.NextCost, _capital.GetNextMaterialCosts()));
                PlaceBesideButton(_capitalButton);
                return;
            }

            if (_festivalButton.IsHovered)
            {
                Show("축제", FestivalFormat.FormatTooltip(_festival.PopulationBonus, _festival.DurationSeconds, _festival.GetNextCosts()));
                PlaceBesideButton(_festivalButton);
                return;
            }

            // 배치 모드에서는 놓을 자리의 미리보기가 나오므로 타일의 설명은 띄우지 않는다.
            if (!_placement.SelectedKind.HasValue && _pointerInput.TryGetPointedTile(out HexCoord coord) && TryShowTile(coord))
            {
                PlaceBesideTile(coord);
                return;
            }

            _panel.gameObject.SetActive(false);
        }
    }
}
