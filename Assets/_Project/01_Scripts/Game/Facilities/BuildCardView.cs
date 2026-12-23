using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Economy;
using Hexpanse.Game.Economy;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 건설 목록의 카드 한 장. 이름, 지은 개수, 비용을 보여 주고 모자란 비용은 색으로 구분한다. 지금 살 수 있으면 테두리가 빛난다.
    /// 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public sealed class BuildCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _countText;
        [SerializeField] private TMP_Text _costText;
        [SerializeField] private CanvasGroup _iconGroup;
        [SerializeField] private FrameGlow _frameGlow;
        [SerializeField] private Color _availableNameColor = Color.white;
        [SerializeField] private Color _unavailableNameColor = Color.white;
        [SerializeField] private Color _missingCostColor = Color.red;
        [SerializeField, Range(0f, 1f)] private float _unavailableIconAlpha = 0.5f;

        private readonly List<bool> _shownAffordable = new();
        private double _money;
        private IReadOnlyList<MaterialAmount> _materials;

        public void ShowName(string name, int count)
        {
            _nameText.text = name;
            _countText.text = count > 0 ? $"x{count}" : string.Empty;
        }

        public void ShowAvailable(bool isAvailable)
        {
            _nameText.color = isAvailable ? _availableNameColor : _unavailableNameColor;
            _iconGroup.alpha = isAvailable ? 1f : _unavailableIconAlpha;
            _frameGlow.gameObject.SetActive(isAvailable);
        }

        /// <summary>비용 대신 아직 살 수 없는 이유를 보여 준다.</summary>
        public void ShowRequirement(string requirement)
        {
            _materials = null;
            _costText.text = requirement;
        }

        public void ShowCost(double money, IReadOnlyList<MaterialAmount> materials, NationEconomy economy)
        {
            _money = money;
            _materials = materials;
            _shownAffordable.Clear();
            RefreshAffordability(economy);
        }

        // 보유량이 바뀔 때마다 불리므로 모자란 비용이 달라졌을 때만 글자를 다시 만든다.
        public void RefreshAffordability(NationEconomy economy)
        {
            if (_materials == null || !UpdateAffordable(economy))
            {
                return;
            }

            string moneyLine = Colorize($"돈 {EconomyNumberFormat.FormatAmountCeiling(_money)}", _shownAffordable[0]);
            IEnumerable<string> materials = _materials.Select((material, index) =>
                Colorize(MaterialFormat.FormatAmount(material.Kind, material.Amount), _shownAffordable[index + 1]));
            _costText.text = _materials.Count == 0 ? moneyLine : $"{moneyLine}\n{string.Join("  ", materials)}";
        }

        private bool UpdateAffordable(NationEconomy economy)
        {
            bool isChanged = _shownAffordable.Count != _materials.Count + 1;
            if (isChanged)
            {
                _shownAffordable.Clear();
                _shownAffordable.AddRange(Enumerable.Repeat(false, _materials.Count + 1));
            }

            for (int i = 0; i < _shownAffordable.Count; i++)
            {
                bool isAffordable = i == 0
                    ? economy.CanSpend(_money)
                    : _materials[i - 1].Amount <= economy.Materials.GetAmount(_materials[i - 1].Kind);
                isChanged |= isAffordable != _shownAffordable[i];
                _shownAffordable[i] = isAffordable;
            }

            return isChanged;
        }

        private string Colorize(string text, bool isAffordable)
        {
            return isAffordable ? text : $"<color=#{ColorUtility.ToHtmlStringRGB(_missingCostColor)}>{text}</color>";
        }
    }
}
