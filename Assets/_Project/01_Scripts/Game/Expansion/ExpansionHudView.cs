using Hexpanse.Domain.Expansion;
using Hexpanse.Game.Economy;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 다음 확장까지 남은 인구나 확장 가능 문구를 화면 상단에 표시한다. 조건과 남은 인구는 도메인 조회만 쓴다 (FR-009).
    /// </summary>
    public sealed class ExpansionHudView : MonoBehaviour
    {
        // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
        private const string ReadyText = "확장 가능";
        private const string RemainingLabel = "다음 확장까지";

        [SerializeField] private TMP_Text _expansionText;
        [SerializeField] private Color _readyColor = Color.white;
        [SerializeField] private Color _remainingColor = Color.white;

        private TerritoryExpansion _expansion;

        public void Bind(TerritoryExpansion expansion)
        {
            _expansion = expansion;
            ShowExpansion();
            _expansion.Changed += ShowExpansion;
        }

        private void ShowExpansion()
        {
            if (_expansion.CanExpand)
            {
                _expansionText.text = ReadyText;
                _expansionText.color = _readyColor;
                return;
            }

            string remaining = EconomyNumberFormat.FormatAmountCeiling(_expansion.RemainingPopulation);
            _expansionText.text = $"{RemainingLabel} {remaining}";
            _expansionText.color = _remainingColor;
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_expansion != null)
            {
                _expansion.Changed -= ShowExpansion;
            }
        }
    }
}
