using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 로그인과 회원가입 화면. 입력을 확인해 요청하고, 성공하면 게임 씬을 연다.
    /// </summary>
    public sealed class LoginScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _formGroup;
        [SerializeField] private TMP_InputField _emailInput;
        [SerializeField] private TMP_InputField _passwordInput;
        [SerializeField] private Button _passwordVisibilityButton;
        [SerializeField] private TMP_Text _passwordVisibilityLabel;
        [SerializeField, FormerlySerializedAs("_loginButton")] private Button _submitButton;
        [SerializeField] private TMP_Text _submitLabel;
        [SerializeField] private Button _switchModeButton;
        [SerializeField] private TMP_Text _switchModeLabel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _messageText;

        private bool _isSignUpMode;
        private bool _isSubmitting;

        /// <summary>화면을 켠다. 이메일을 알면 채워 둔다 (Auth FR-018).</summary>
        /// <param name="email">채울 이메일. 비워 두려면 빈 글자</param>
        public void Show(string email)
        {
            _emailInput.text = email;
            gameObject.SetActive(true);
        }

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

        private void SetSignUpMode(bool isSignUpMode)
        {
            _isSignUpMode = isSignUpMode;
            string currentMode = isSignUpMode ? AuthMessages.SignUp : AuthMessages.Login;
            _titleText.text = currentMode;
            _submitLabel.text = currentMode;
            _switchModeLabel.text = isSignUpMode ? AuthMessages.Login : AuthMessages.SignUp;
        }

        private void SwitchMode()
        {
            SetSignUpMode(!_isSignUpMode);
            _messageText.text = string.Empty;
            _emailInput.ActivateInputField();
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

        private void ShowFailure(string message)
        {
            SetSubmitting(false);
            _messageText.text = message;
            _passwordInput.ActivateInputField();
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

            ShowFailure(AuthMessages.For(failure));
        }

        private async UniTaskVoid SignUpAsync(string email, string password)
        {
            SetSubmitting(true);
            _messageText.text = AuthMessages.Connecting;

            SignUpResult result = await AuthServices.Session.SignUpAsync(email, password, destroyCancellationToken);
            if (result.Failure == AuthFailure.None)
            {
                SceneManager.LoadScene(SceneNames.Game);
                return;
            }

            if (result.IsRegistered)
            {
                // 다시 가입하면 이미 가입한 이메일이 되므로 로그인으로 바꾼다 (EC-003).
                SetSignUpMode(false);
                ShowFailure(AuthMessages.RegisteredButNotLoggedIn);
                return;
            }

            ShowFailure(AuthMessages.For(result.Failure));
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
            CredentialIssue issue = _isSignUpMode ? CredentialRules.CheckSignUp(email, password) : CredentialRules.CheckLogin(email, password);
            if (issue != CredentialIssue.None)
            {
                _messageText.text = AuthMessages.For(issue);
                // Enter로 제출하면 입력 칸이 비활성화되므로 다시 활성화한다.
                TMP_InputField invalidInput = issue is CredentialIssue.PasswordMissing or CredentialIssue.PasswordTooShort ? _passwordInput : _emailInput;
                invalidInput.ActivateInputField();
                return;
            }

            if (_isSignUpMode)
            {
                SignUpAsync(email, password).Forget();
            }
            else
            {
                LoginAsync(email, password).Forget();
            }
        }

        private void Start()
        {
            _emailInput.onValidateInput = FilterCharacter;
            _passwordInput.onValidateInput = FilterCharacter;
            _passwordVisibilityButton.onClick.AddListener(TogglePasswordVisibility);
            _submitButton.onClick.AddListener(Submit);
            _switchModeButton.onClick.AddListener(SwitchMode);
            _emailInput.onSubmit.AddListener(_ => Submit());
            _passwordInput.onSubmit.AddListener(_ => Submit());

            _messageText.text = AuthServices.TakeExpiryNotice() ? AuthMessages.SessionExpired : string.Empty;
            TMP_InputField firstInput = string.IsNullOrEmpty(_emailInput.text) ? _emailInput : _passwordInput;
            firstInput.ActivateInputField();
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
