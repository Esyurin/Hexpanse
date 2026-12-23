using System.Collections.Generic;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Capital;
using Hexpanse.Game.Map;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 수도와 건설 버튼, 놓인 시설에 마우스를 올리면 설명을 보여 준다. 건설 버튼이면 같은 종류의 시설이 있는 타일도 강조한다.
    /// </summary>
    public sealed class FacilityTooltipView : MonoBehaviour
    {
        [SerializeField] private MapPointerInput _pointerInput;
        [SerializeField] private HexMapView _mapView;
        [SerializeField] private Camera _camera;
        [SerializeField] private CapitalUpgradeButton _capitalButton;
        [SerializeField] private List<FacilityBuyButton> _buyButtons;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;

        [Header("Layout (Canvas Units)")]
        [SerializeField, Min(0f)] private float _buttonGap = 12f;
        [SerializeField, Min(0f)] private float _tileGap = 60f;
        [SerializeField, Min(0f)] private float _screenMargin = 16f;

        private NationCapital _capital;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private RectTransform _canvasRect;

        public void Bind(NationCapital capital, NationFacilities facilities, FacilityPlacement placement)
        {
            _capital = capital;
            _facilities = facilities;
            _placement = placement;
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

        // 배치 모드에서는 놓을 자리의 미리보기가 나오므로 놓인 시설의 설명은 띄우지 않는다.
        private bool TryGetPointedFacility(out HexCoord coord, out FacilityKind kind)
        {
            kind = default;
            coord = default;
            return !_placement.SelectedKind.HasValue
                && _pointerInput.TryGetPointedTile(out coord)
                && _facilities.TryGetFacility(coord, out kind);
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

        private void PlaceAboveButton(Component button)
        {
            var buttonRect = (RectTransform)button.transform;
            Vector2 buttonTop = _canvasRect.InverseTransformPoint(buttonRect.TransformPoint(new Vector2(buttonRect.rect.center.x, buttonRect.rect.yMax)));
            SetCenter(buttonTop + new Vector2(0f, _buttonGap + (_panel.rect.height * 0.5f)));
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
                    _facilities.GetNextWheatCost(buyKind)));
                PlaceAboveButton(button);
                return;
            }

            if (_capitalButton.IsHovered)
            {
                Show("수도", CapitalTooltipFormat.Format(_capital.PopulationBonus, _facilities.GetUnlockedAt(_capital.Level + 1), _capital.NextCost, _capital.NextIronCost));
                PlaceAboveButton(_capitalButton);
                return;
            }

            if (TryGetPointedFacility(out HexCoord coord, out FacilityKind kind))
            {
                Show(FacilityNames.GetName(kind), FacilityTooltipFormat.FormatPlaced(
                    _facilities.GetStats(kind), _facilities.CalculateOutput(kind, coord), _facilities.CalculateMaterialOutput(kind, coord)));
                PlaceBesideTile(coord);
                return;
            }

            _panel.gameObject.SetActive(false);
        }
    }
}
