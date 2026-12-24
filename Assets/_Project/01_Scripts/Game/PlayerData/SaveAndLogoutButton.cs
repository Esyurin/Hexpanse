using Cysharp.Threading.Tasks;
using Hexpanse.Game.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexpanse.Game.PlayerData
{
    /// <summary>
    /// 최신 상태를 저장한 뒤 로그아웃하는 버튼. 저장하지 못하면 유저가 고르게 한다 (PlayerData FR-008).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class SaveAndLogoutButton : MonoBehaviour
    {
        // 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
        private const string SavingText = "저장 중";
        private const string FailureText = "저장하지 못했습니다.";

        [SerializeField] private PlayerAutoSave _autoSave;
        [SerializeField] private GameObject _savingScreen;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private GameObject _failureButtons;
        [SerializeField] private Button _retryButton;

        private async UniTaskVoid SaveAndLogOutAsync()
        {
            _statusText.text = SavingText;
            _failureButtons.SetActive(false);
            _savingScreen.SetActive(true);

            // 세션이 끝나거나 씬이 끝나면 취소되어 여기서 끝난다.
            if (await _autoSave.SaveFinalAsync())
            {
                LogoutButton.LogOut();
                return;
            }

            _statusText.text = FailureText;
            _failureButtons.SetActive(true);
        }

        private void Awake()
        {
            var button = GetComponent<Button>();
            button.onClick.AddListener(() =>
            {
                // 화면을 덮어도 선택된 버튼은 Enter 키로 눌린다.
                button.interactable = false;
                SaveAndLogOutAsync().Forget();
            });
            _retryButton.onClick.AddListener(() => SaveAndLogOutAsync().Forget());
        }
    }
}
