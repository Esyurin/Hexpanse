using System.Linq;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 클릭한 타일이 빼앗기고 있으면 자원을 써서 바로 지키는 버튼을 보여 준다. 판매, 배치 안내와 같은 자리를 쓰므로 배치 모드에서는 닫는다.
    /// </summary>
    public sealed class ReinforcePanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _costText;
        [SerializeField] private Button _reinforceButton;
        [SerializeField] private Button _closeButton;

        private TerritoryInfluence _influence;
        private TerritoryDefense _defense;
        private FacilityPlacement _placement;
        private EconomyTicker _economyTicker;
        private HexCoord _coord;

        public bool IsShown => _content.activeSelf;

        public void Bind(TerritoryInfluence influence, TerritoryDefense defense, FacilityPlacement placement, EconomyTicker economyTicker)
        {
            _influence = influence;
            _defense = defense;
            _placement = placement;
            _economyTicker = economyTicker;
            _reinforceButton.onClick.AddListener(OnReinforceClicked);
            _closeButton.onClick.AddListener(Hide);
            _placement.Changed += Hide;

            // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
            _costText.text = string.Join(", ", _defense.ReinforceCosts.Select(cost => MaterialFormat.FormatAmount(cost.Kind, cost.Amount)));
            Hide();
        }

        /// <summary>그 타일이 빼앗기고 있으면 보여 주고, 아니면 닫는다.</summary>
        public void Show(HexCoord coord)
        {
            _coord = coord;
            _content.SetActive(_influence.IsAtRisk(coord));
            _reinforceButton.interactable = _defense.CanReinforce(coord);
        }

        public void Hide()
        {
            _content.SetActive(false);
        }

        private void OnReinforceClicked()
        {
            // 그때까지 만든 자원도 쓸 수 있게 한다.
            _economyTicker.ApplyElapsed();
            _defense.TryReinforce(_coord);
        }

        // 자원은 계속 바뀌고, 보고 있던 타일을 지켜 내거나 빼앗길 수 있다.
        private void Update()
        {
            if (IsShown)
            {
                Show(_coord);
            }
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_placement != null)
            {
                _placement.Changed -= Hide;
            }
        }
    }
}
