using System;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 자동 옵션 하나를 보여 주고 바꾼다. 필요한 특수 시설이 없으면 누를 수 없고 그 시설의 이름을 보여 준다.
    /// 시설을 빼앗겨도 설정은 남아 있어 다시 지으면 이어서 쓴다.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class AutomationToggle : MonoBehaviour
    {
        [SerializeField] private FacilityKind _requiredKind;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _unlockedColor = Color.white;
        [SerializeField] private Color _lockedColor = Color.gray;

        private Toggle _toggle;
        private string _optionName;
        private NationFacilities _facilities;
        private Func<bool> _isEnabled;

        /// <summary>이 옵션을 쓰는 데 필요한 특수 시설.</summary>
        public FacilityKind RequiredKind => _requiredKind;

        public void Bind(NationFacilities facilities, Func<bool> isEnabled, Action<bool> setEnabled)
        {
            _toggle = GetComponent<Toggle>();
            _optionName = _label.text;
            _facilities = facilities;
            _isEnabled = isEnabled;
            Refresh();
            _toggle.onValueChanged.AddListener(isOn => setEnabled(isOn));
            _facilities.FacilityPlaced += OnFacilityChanged;
            _facilities.FacilityRemoved += OnFacilityChanged;
        }

        private void Refresh()
        {
            // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
            bool isUnlocked = _facilities.HasFacility(_requiredKind);
            _toggle.interactable = isUnlocked;
            _toggle.SetIsOnWithoutNotify(isUnlocked && _isEnabled());
            _label.text = isUnlocked ? _optionName : $"<size=85%>{_optionName}</size>\n<size=65%>{FacilityNames.GetName(_requiredKind)} 필요</size>";
            _label.color = isUnlocked ? _unlockedColor : _lockedColor;
        }

        private void OnFacilityChanged(HexCoord coord)
        {
            Refresh();
        }

        private void OnDestroy()
        {
            // 저장 데이터가 거부되면 연결 없이 파괴될 수 있다.
            if (_facilities != null)
            {
                _facilities.FacilityPlaced -= OnFacilityChanged;
                _facilities.FacilityRemoved -= OnFacilityChanged;
            }
        }
    }
}
