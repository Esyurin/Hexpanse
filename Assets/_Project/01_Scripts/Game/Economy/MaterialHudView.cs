using Hexpanse.Domain.Economy;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 자원 한 종류의 보유량과 초당 생산을 화면 왼쪽에 표시한다. 가진 적 없는 자원은 흐리게 둔다.
    /// </summary>
    public sealed class MaterialHudView : MonoBehaviour
    {
        [SerializeField] private MaterialKind _kind;
        [SerializeField] private TMP_Text _amountText;
        [SerializeField] private TMP_Text _outputText;
        [SerializeField] private CanvasGroup _group;
        [SerializeField, Range(0f, 1f)] private float _unusedAlpha = 0.45f;

        private NationMaterials _materials;

        public void Bind(NationMaterials materials)
        {
            _materials = materials;
            Refresh();
            _materials.Changed += Refresh;
        }

        private void Refresh()
        {
            double amount = _materials.GetAmount(_kind);
            double outputPerSecond = _materials.GetOutputPerSecond(_kind);
            _amountText.text = EconomyNumberFormat.FormatAmount(amount);
            _outputText.text = $"+{EconomyNumberFormat.FormatRateTrimmed(outputPerSecond)}/초";
            _group.alpha = amount > 0d || outputPerSecond > 0d ? 1f : _unusedAlpha;
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_materials != null)
            {
                _materials.Changed -= Refresh;
            }
        }
    }
}
