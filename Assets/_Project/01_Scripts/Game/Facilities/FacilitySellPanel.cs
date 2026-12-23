using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 클릭한 시설의 이름과 돌려받을 비용을 보여 주고 판다. 배치 안내와 같은 자리를 쓰므로 배치 모드에서는 닫는다.
    /// </summary>
    public sealed class FacilitySellPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _refundText;
        [SerializeField] private Button _sellButton;
        [SerializeField] private Button _closeButton;

        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private EconomyTicker _economyTicker;
        private HexCoord _coord;

        public void Bind(NationFacilities facilities, FacilityPlacement placement, EconomyTicker economyTicker)
        {
            _facilities = facilities;
            _placement = placement;
            _economyTicker = economyTicker;
            _sellButton.onClick.AddListener(OnSellClicked);
            _closeButton.onClick.AddListener(Hide);
            Hide();
            _facilities.FacilityPlaced += OnFacilityChanged;
            _facilities.FacilityRemoved += OnFacilityChanged;
            _placement.Changed += Hide;
        }

        /// <summary>그 타일에 시설이 있으면 보여 주고, 없으면 닫는다.</summary>
        public void Show(HexCoord coord)
        {
            if (!_facilities.TryGetFacility(coord, out FacilityKind kind))
            {
                Hide();
                return;
            }

            // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
            _coord = coord;
            _nameText.text = $"{FacilityNames.GetName(kind)} 판매";
            _refundText.text = $"환급 돈 {MaterialFormat.FormatRefund(_facilities.GetRefund(kind), _facilities.GetMaterialRefunds(kind))}";
            _content.SetActive(true);
        }

        public void Hide()
        {
            _content.SetActive(false);
        }

        private void OnSellClicked()
        {
            // 줄어든 효과는 판 순간부터 적용한다.
            _economyTicker.ApplyElapsed();
            _facilities.TrySell(_coord);
        }

        // 환급액은 같은 종류의 수로 정해지고, 보고 있던 시설이 팔리거나 빼앗길 수 있다.
        private void OnFacilityChanged(HexCoord coord)
        {
            if (_content.activeSelf)
            {
                Show(_coord);
            }
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_facilities != null)
            {
                _facilities.FacilityPlaced -= OnFacilityChanged;
                _facilities.FacilityRemoved -= OnFacilityChanged;
                _placement.Changed -= Hide;
            }
        }
    }
}
