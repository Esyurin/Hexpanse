using Hexpanse.Domain.Facilities;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 자동 배치 설정을 보여 주고 바꾼다 (Facility FR-012).
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class AutoPlaceToggle : MonoBehaviour
    {
        public void Bind(FacilityPlacement placement)
        {
            Toggle toggle = GetComponent<Toggle>();
            toggle.SetIsOnWithoutNotify(placement.IsAutoPlaceEnabled);
            toggle.onValueChanged.AddListener(placement.SetAutoPlaceEnabled);
        }
    }
}
