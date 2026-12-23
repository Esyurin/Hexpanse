using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 시설 한 종류의 이름과 다음 비용을 보여 주고, 누르면 구매한다 (Facility FR-016).
    /// 비용과 살 수 있는지는 도메인 조회만 쓴다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class FacilityBuyButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private FacilityKind _kind;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _purchasableLabelColor = Color.white;
        [SerializeField] private Color _unavailableLabelColor = Color.white;

        private Button _button;
        private HexWorld _world;
        private NationEconomy _economy;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private EconomyTicker _economyTicker;

        public FacilityKind Kind => _kind;

        /// <summary>마우스가 버튼 위에 있는지. 누를 수 없는 버튼에서도 참이 된다.</summary>
        public bool IsHovered { get; private set; }

        public void OnPointerEnter(PointerEventData eventData)
        {
            IsHovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            IsHovered = false;
        }

        public void Bind(
            HexWorld world, NationEconomy economy, NationFacilities facilities, FacilityPlacement placement, EconomyTicker economyTicker)
        {
            _world = world;
            _economy = economy;
            _facilities = facilities;
            _placement = placement;
            _economyTicker = economyTicker;

            RefreshLabel();
            RefreshInteractable();
            _economy.MoneyChanged += OnMoneyChanged;
            _world.TileClaimed += OnTileClaimed;
            _facilities.FacilityPlaced += OnFacilityPlaced;
        }

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClicked);
        }

        private void OnClicked()
        {
            // 자동 배치로 바로 놓일 수 있으므로 그때까지의 시간을 이전 효과로 반영한다 (Facility EC-005).
            _economyTicker.ApplyElapsed();
            _placement.TryPurchase(_kind);
        }

        private void RefreshInteractable()
        {
            bool canPurchase = _facilities.CanPurchase(_kind);
            _button.interactable = canPurchase;
            _label.color = canPurchase ? _purchasableLabelColor : _unavailableLabelColor;
        }

        private void RefreshLabel()
        {
            _label.text = $"{FacilityNames.GetName(_kind)} {EconomyNumberFormat.FormatAmountCeiling(_facilities.GetNextCost(_kind))}";
        }

        private void OnMoneyChanged(double money)
        {
            RefreshInteractable();
        }

        private void OnTileClaimed(HexCoord coord)
        {
            RefreshInteractable();
        }

        private void OnFacilityPlaced(HexCoord coord)
        {
            RefreshLabel();
            RefreshInteractable();
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_facilities != null)
            {
                _economy.MoneyChanged -= OnMoneyChanged;
                _world.TileClaimed -= OnTileClaimed;
                _facilities.FacilityPlaced -= OnFacilityPlaced;
            }
        }
    }
}
