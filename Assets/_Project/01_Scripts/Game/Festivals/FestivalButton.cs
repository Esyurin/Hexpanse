using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Festivals;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Facilities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hexpanse.Game.Festivals
{
    /// <summary>
    /// 축제의 다음 비용을 보여 주고, 누르면 연다. 열려 있는 동안에는 남은 시간을 보여 준다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class FestivalButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private BuildCardView _card;

        private Button _button;
        private NationEconomy _economy;
        private NationCapital _capital;
        private NationFestival _festival;
        private EconomyTicker _economyTicker;
        private bool _wasActive;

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

        public void Bind(NationEconomy economy, NationCapital capital, NationFestival festival, EconomyTicker economyTicker)
        {
            _economy = economy;
            _capital = capital;
            _festival = festival;
            _economyTicker = economyTicker;

            Refresh();
            _economy.Materials.Changed += RefreshInteractable;
            _capital.LevelChanged += OnCapitalLevelChanged;
            _festival.Started += Refresh;
        }

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClicked);
        }

        private void OnClicked()
        {
            // 늘어난 인구는 축제를 연 순간부터 적용한다.
            _economyTicker.ApplyElapsed();
            _festival.TryStart();
        }

        private void RefreshInteractable()
        {
            bool canStart = _festival.CanStart;
            _button.interactable = canStart;
            _card.ShowAvailable(canStart);
            _card.RefreshAffordability(_economy);
        }

        // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
        private void RefreshCard()
        {
            _card.ShowName("축제", _festival.HeldCount);
            if (_festival.IsActive)
            {
                _card.ShowRequirement(FestivalFormat.FormatActive(_festival.PopulationBonus, _festival.RemainingSeconds));
                return;
            }

            if (!_festival.IsUnlocked)
            {
                _card.ShowRequirement($"수도 {_festival.UnlockLevel}레벨 필요");
                return;
            }

            _card.ShowCost(0d, _festival.GetNextCosts(), _economy);
        }

        private void Refresh()
        {
            _wasActive = _festival.IsActive;
            RefreshCard();
            RefreshInteractable();
        }

        private void OnCapitalLevelChanged(int level)
        {
            Refresh();
        }

        // 남은 시간은 계속 줄어들고, 끝난 직후에는 다시 비용을 보여 줘야 한다.
        private void Update()
        {
            // 저장 데이터가 거부되면 연결 없이 남는다.
            if (_festival != null && _wasActive)
            {
                Refresh();
            }
        }

        private void OnDestroy()
        {
            if (_festival != null)
            {
                _economy.Materials.Changed -= RefreshInteractable;
                _capital.LevelChanged -= OnCapitalLevelChanged;
                _festival.Started -= Refresh;
            }
        }
    }
}
