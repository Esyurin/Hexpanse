using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 배치 모드 동안 놓을 시설의 이름과 자동 배치, 취소 버튼을 보여 준다 (Facility Spec 5.5).
    /// </summary>
    public sealed class FacilityPlacementPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _selectedText;
        [SerializeField] private Button _autoPlaceButton;
        [SerializeField] private Button _cancelButton;

        private FacilityPlacement _placement;
        private EconomyTicker _economyTicker;

        public void Bind(FacilityPlacement placement, EconomyTicker economyTicker)
        {
            _placement = placement;
            _economyTicker = economyTicker;
            _autoPlaceButton.onClick.AddListener(OnAutoPlaceClicked);
            _cancelButton.onClick.AddListener(_placement.Cancel);
            ShowPlacement();
            _placement.Changed += ShowPlacement;
        }

        private void OnAutoPlaceClicked()
        {
            // 새 효과는 배치한 순간부터 적용한다 (Facility EC-005).
            _economyTicker.ApplyElapsed();
            _placement.TryPlaceAutomatically();
        }

        private void ShowPlacement()
        {
            if (_placement.SelectedKind is not FacilityKind kind)
            {
                _content.SetActive(false);
                return;
            }

            // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
            _selectedText.text = $"{FacilityNames.GetName(kind)} 배치";
            _content.SetActive(true);
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_placement != null)
            {
                _placement.Changed -= ShowPlacement;
            }
        }
    }
}
