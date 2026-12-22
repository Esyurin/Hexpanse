using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 로그인 화면. 입력을 확인해 로그인을 요청하고, 성공하면 게임 씬을 연다.
    /// </summary>
    public sealed class LoginScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _formGroup;
        [SerializeField] private TMP_InputField _emailInput;
        [SerializeField] private TMP_InputField _passwordInput;
        [SerializeField] private Button _passwordVisibilityButton;
        [SerializeField] private TMP_Text _passwordVisibilityLabel;
        [SerializeField] private Button _loginButton;
        [SerializeField] private TMP_Text _messageText;

        private bool _isSubmitting;

        private static char FilterCharacter(string text, int characterIndex, char addedCharacter)
        {
            return CredentialRules.IsAllowedCharacter(addedCharacter) ? addedCharacter : '\0';
        }

        private void TogglePasswordVisibility()
        {
            bool isHidden = _passwordInput.contentType == TMP_InputField.ContentType.Password;
            _passwordInput.contentType = isHidden ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            _passwordVisibilityLabel.text = isHidden ? AuthMessages.HidePassword : AuthMessages.ShowPassword;
            _passwordInput.ForceLabelUpdate();
        }

        private void SetSubmitting(bool isSubmitting)
        {
            _isSubmitting = isSubmitting;
            _formGroup.interactable = !isSubmitting;
            if (isSubmitting)
            {
                // CanvasGroup을 잠가도 선택은 풀리지 않아 키보드 입력이 들어온다.
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private async UniTaskVoid LoginAsync(string email, string password)
        {
            SetSubmitting(true);
            _messageText.text = AuthMessages.Connecting;

            AuthFailure failure = await AuthServices.Session.LoginAsync(email, password, destroyCancellationToken);
            if (failure == AuthFailure.None)
            {
                SceneManager.LoadScene(SceneNames.Game);
                return;
            }

            SetSubmitting(false);
            _messageText.text = AuthMessages.For(failure);
            _passwordInput.ActivateInputField();
        }

        private void Submit()
        {
            // Enter 한 번에 제출 이벤트가 두 번 올 수 있다 (EC-001).
            if (_isSubmitting)
            {
                return;
            }

            string email = CredentialRules.NormalizeEmail(_emailInput.text);
            string password = _passwordInput.text;
            CredentialIssue issue = CredentialRules.CheckLogin(email, password);
            if (issue != CredentialIssue.None)
            {
                _messageText.text = AuthMessages.For(issue);
                // Enter로 제출하면 입력 칸이 비활성화되므로 다시 활성화한다.
                TMP_InputField invalidInput = issue == CredentialIssue.PasswordMissing ? _passwordInput : _emailInput;
                invalidInput.ActivateInputField();
                return;
            }

            LoginAsync(email, password).Forget();
        }

        private void Start()
        {
            if (AuthServices.CanEnterGame)
            {
                SceneManager.LoadScene(SceneNames.Game);
                return;
            }

            _emailInput.onValidateInput = FilterCharacter;
            _passwordInput.onValidateInput = FilterCharacter;
            _passwordVisibilityButton.onClick.AddListener(TogglePasswordVisibility);
            _loginButton.onClick.AddListener(Submit);
            _emailInput.onSubmit.AddListener(_ => Submit());
            _passwordInput.onSubmit.AddListener(_ => Submit());

            _messageText.text = string.Empty;
            _emailInput.ActivateInputField();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame)
            {
                return;
            }

            if (_emailInput.isFocused)
            {
                _passwordInput.ActivateInputField();
            }
            else if (_passwordInput.isFocused)
            {
                _emailInput.ActivateInputField();
            }
        }
    }
}
