using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 건설 목록의 탭 하나. 고르면 그 카테고리의 카드만 보여 주고 목록을 맨 위로 올린다. 하나만 고르는 일은 ToggleGroup이 맡는다.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public sealed class BuildTab : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _selectedColor = Color.white;
        [SerializeField] private Color _unselectedColor = Color.gray;

        private Toggle _toggle;

        private void Awake()
        {
            _toggle = GetComponent<Toggle>();
            _toggle.onValueChanged.AddListener(OnToggled);
        }

        // 카드가 Awake에서 준비를 마친 뒤에 숨긴다.
        private void Start()
        {
            Show(_toggle.isOn);
        }

        private void OnToggled(bool isOn)
        {
            Show(isOn);
            if (isOn)
            {
                _scroll.StopMovement();
                _scroll.verticalNormalizedPosition = 1f;
            }
        }

        private void Show(bool isSelected)
        {
            _content.SetActive(isSelected);
            _label.color = isSelected ? _selectedColor : _unselectedColor;
        }
    }
}
