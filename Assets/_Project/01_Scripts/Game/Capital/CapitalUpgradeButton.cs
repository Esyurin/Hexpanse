using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Economy;
using Hexpanse.Game.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hexpanse.Game.Capital
{
    /// <summary>
    /// 수도 레벨과 다음 비용을 보여 주고, 누르면 업그레이드한다. 수도 타일의 클릭은 인구를 늘리는 데 쓴다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class CapitalUpgradeButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _upgradableLabelColor = Color.white;
        [SerializeField] private Color _unavailableLabelColor = Color.white;

        private Button _button;
        private NationEconomy _economy;
        private NationCapital _capital;
        private EconomyTicker _economyTicker;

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

        public void Bind(NationEconomy economy, NationCapital capital, EconomyTicker economyTicker)
        {
            _economy = economy;
            _capital = capital;
            _economyTicker = economyTicker;

            RefreshLabel();
            RefreshInteractable();
            _economy.MoneyChanged += OnMoneyChanged;
            _economy.Materials.Changed += RefreshInteractable;
            _capital.LevelChanged += OnLevelChanged;
        }

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClicked);
        }

        private void OnClicked()
        {
            // 새 배율은 업그레이드한 순간부터 적용한다.
            _economyTicker.ApplyElapsed();
            _capital.TryUpgrade();
        }

        private void RefreshInteractable()
        {
            bool canUpgrade = _capital.CanUpgrade;
            _button.interactable = canUpgrade;
            _label.color = canUpgrade ? _upgradableLabelColor : _unavailableLabelColor;
        }

        // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
        private void RefreshLabel()
        {
            // 철까지 쓰면 두 비용만으로 버튼 폭이 찬다.
            string cost = MaterialFormat.FormatCost(_capital.NextCost, MaterialKind.Iron, _capital.NextIronCost);
            string costLine = _capital.NextIronCost > 0d ? cost : $"업그레이드 {cost}";
            _label.text = $"<size=85%>수도 {_capital.Level}레벨</size>\n<size=65%>{costLine}</size>";
        }

        private void OnMoneyChanged(double money)
        {
            RefreshInteractable();
        }

        private void OnLevelChanged(int level)
        {
            RefreshLabel();
            RefreshInteractable();
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_capital != null)
            {
                _economy.MoneyChanged -= OnMoneyChanged;
                _economy.Materials.Changed -= RefreshInteractable;
                _capital.LevelChanged -= OnLevelChanged;
            }
        }
    }
}
