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
        private const int MaterialsBeforeBreak = 2;
        private const int MaterialsPerRow = 3;

        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _countText;
        [SerializeField] private TMP_Text _costText;
        [SerializeField] private CanvasGroup _iconGroup;
        [SerializeField] private FrameGlow _frameGlow;
        [SerializeField] private Color _availableNameColor = Color.white;
        [SerializeField] private Color _unavailableNameColor = Color.white;
        [SerializeField] private Color _missingCostColor = Color.red;
        [SerializeField, Range(0f, 1f)] private float _unavailableIconAlpha = 0.5f;
        [SerializeField, Min(1f)] private float _gridFontSize = 16f;
        [SerializeField, Min(1f)] private float _gridColumnWidth = 72f;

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

        /// <summary>돈을 쓰지 않으면 0을 넘긴다. 그러면 자원만 보여 준다.</summary>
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

            string[] materials = _materials.Select((material, index) =>
                Colorize(MaterialFormat.FormatAmount(material.Kind, material.Amount), _shownAffordable[index + 1])).ToArray();

            // 자원만 쓰는 비용은 한 줄에 다 들어가지 않으므로 돈의 자리에 앞의 자원을 나눠 쓴다.
            int firstLineCount = _money > 0d ? 0 : MaterialsBeforeBreak;
            string firstLine = _money > 0d
                ? Colorize($"돈 {EconomyNumberFormat.FormatAmountCeiling(_money)}", _shownAffordable[0])
                : string.Join("  ", materials.Take(firstLineCount));
            string secondLine = materials.Length > MaterialsPerRow
                ? FormatGrid(materials)
                : string.Join("  ", materials.Skip(firstLineCount));
            _costText.text = secondLine.Length == 0 ? firstLine : $"{firstLine}\n{secondLine}";
        }

        // 한 줄에 다 들어가지 않는 자원은 글자를 줄이고 열을 맞춰 여러 줄로 쓴다.
        private string FormatGrid(IReadOnlyList<string> materials)
        {
            IEnumerable<string> cells = materials.Select((material, index) =>
            {
                int column = index % MaterialsPerRow;
                string lineBreak = column == 0 && index > 0 ? "\n" : string.Empty;
                return $"{lineBreak}<pos={column * _gridColumnWidth}>{material}";
            });
            return $"<size={_gridFontSize}>{string.Concat(cells)}</size>";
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
