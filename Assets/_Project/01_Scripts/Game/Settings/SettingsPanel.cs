using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.Settings
{
    /// <summary>
    /// 설정 창을 열고 닫는다. 창이 떠 있는 동안 뒤의 조작은 막히고 게임은 계속된다.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;

        private void Awake()
        {
            _openButton.onClick.AddListener(() => _content.SetActive(true));
            _closeButton.onClick.AddListener(() => _content.SetActive(false));
        }
    }
}
