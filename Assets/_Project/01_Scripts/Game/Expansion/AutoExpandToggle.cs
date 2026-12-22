using Hexpanse.Domain.Expansion;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 자동 확장 설정을 보여 주고 바꾼다 (AutoExpand FR-009).
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class AutoExpandToggle : MonoBehaviour
    {
        public void Bind(AutoExpansion autoExpansion)
        {
            Toggle toggle = GetComponent<Toggle>();
            toggle.SetIsOnWithoutNotify(autoExpansion.IsEnabled);
            toggle.onValueChanged.AddListener(autoExpansion.SetEnabled);
        }
    }
}
