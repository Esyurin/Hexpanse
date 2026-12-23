using Hexpanse.Domain.Development;
using Hexpanse.Game.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Development
{
    /// <summary>
    /// 자동 강화 설정을 보여 주고 바꾼다.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class AutoDevelopToggle : MonoBehaviour
    {
        private AutoDevelopment _autoDevelopment;
        private EconomyTicker _economyTicker;

        public void Bind(AutoDevelopment autoDevelopment, EconomyTicker economyTicker)
        {
            _autoDevelopment = autoDevelopment;
            _economyTicker = economyTicker;
            Toggle toggle = GetComponent<Toggle>();
            toggle.SetIsOnWithoutNotify(autoDevelopment.IsEnabled);
            toggle.onValueChanged.AddListener(OnToggled);
        }

        private void OnToggled(bool isOn)
        {
            // 켜자마자 개발될 수 있으므로 그때까지의 시간을 이전 수입으로 반영한다.
            _economyTicker.ApplyElapsed();
            _autoDevelopment.SetEnabled(isOn);
        }
    }
}
