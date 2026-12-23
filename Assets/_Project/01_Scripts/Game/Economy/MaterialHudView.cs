using Hexpanse.Domain.Economy;
using TMPro;
using UnityEngine;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 자원 한 종류의 보유량과 초당 생산을 화면 상단에 표시한다.
    /// </summary>
    public sealed class MaterialHudView : MonoBehaviour
    {
        [SerializeField] private MaterialKind _kind;
        [SerializeField] private TMP_Text _amountText;
        [SerializeField] private TMP_Text _outputText;

        private NationMaterials _materials;

        public void Bind(NationMaterials materials)
        {
            _materials = materials;
            Refresh();
            _materials.Changed += Refresh;
        }

        private void Refresh()
        {
            _amountText.text = EconomyNumberFormat.FormatAmount(_materials.GetAmount(_kind));
            _outputText.text = $"+{EconomyNumberFormat.FormatRateTrimmed(_materials.GetOutputPerSecond(_kind))}/초";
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
