using Cysharp.Threading.Tasks;
using Hexpanse.Game.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hexpanse.Game.PlayerData
{
    /// <summary>
    /// 한 번 더 확인한 뒤 진행을 모두 지우고 새 지도에서 다시 시작한다. 되돌릴 수 없다.
    /// </summary>
    public sealed class ResetProgressPanel : MonoBehaviour
    {
        // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
        private const string ConfirmText = "모든 진행이 사라지고 새 지도에서 시작합니다.\n되돌릴 수 없습니다.";
        private const string ResettingText = "초기화 중";
        private const string FailureText = "초기화하지 못했습니다. 진행은 그대로입니다.";

        [SerializeField] private PlayerAutoSave _autoSave;
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private GameObject _buttons;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _cancelButton;

        private void Show(string message, bool hasButtons)
        {
            _messageText.text = message;
            _buttons.SetActive(hasButtons);
            _content.SetActive(true);
        }

        private async UniTaskVoid ResetAsync()
        {
            Show(ResettingText, false);

            // 세션이 끝나거나 씬이 끝나면 취소되어 여기서 끝난다.
            if (await _autoSave.ResetProgressAsync())
            {
                SceneManager.LoadScene(SceneNames.Game);
                return;
            }

            Show(FailureText, true);
        }

        private void Awake()
        {
            _openButton.onClick.AddListener(() => Show(ConfirmText, true));
            _confirmButton.onClick.AddListener(() => ResetAsync().Forget());
            _cancelButton.onClick.AddListener(() => _content.SetActive(false));
        }
    }
}
