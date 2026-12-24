using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 타이틀 화면. 서버를 깨우고 저장된 세션을 복원한 뒤 게임 시작 버튼을 보여 준다. 세션이 없으면 버튼이 로그인 화면을 켠다.
    /// </summary>
    public sealed class ConnectionScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _connectionPanel;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _otherAccountButton;
        [SerializeField] private LoginScreen _loginScreen;

        private void ShowFailure(AuthFailure failure)
        {
            _statusText.text = AuthMessages.For(failure);
            _retryButton.gameObject.SetActive(true);
        }

        private void ShowLogin(string email)
        {
            _connectionPanel.SetActive(false);
            _loginScreen.Show(email);
        }

        private void ShowStart()
        {
            // 플레이 중에 쫓겨난 플레이어에게는 안내가 있는 로그인 화면을 바로 보여 준다 (Auth EC-009).
            if (AuthServices.HasExpiryNotice)
            {
                ShowLogin(AuthServices.Session.LastEmail);
                return;
            }

            _statusText.text = string.Empty;
            _startButton.gameObject.SetActive(true);
            _otherAccountButton.gameObject.SetActive(AuthServices.Session.IsLoggedIn);
        }

        private void StartGame()
        {
            if (AuthServices.Session.IsLoggedIn)
            {
                SceneManager.LoadScene(SceneNames.Game);
                return;
            }

            ShowLogin(AuthServices.Session.LastEmail);
        }

        private async UniTaskVoid ConnectAsync()
        {
            _retryButton.gameObject.SetActive(false);
            _statusText.text = AuthMessages.Connecting;

            bool isAwake = await AuthServices.WakeUp.WaitUntilAwakeAsync(destroyCancellationToken);
            if (!isAwake)
            {
                ShowFailure(AuthFailure.ConnectionFailed);
                return;
            }

            if (!AuthServices.Session.HasStoredSession)
            {
                ShowStart();
                return;
            }

            AuthFailure failure = await AuthServices.Session.RestoreAsync(AuthServices.StartupRetry, destroyCancellationToken);
            switch (failure)
            {
                case AuthFailure.None:
                case AuthFailure.SessionRejected:
                    ShowStart();
                    break;
                default:
                    ShowFailure(failure);
                    break;
            }
        }

        private void Start()
        {
            if (AuthServices.CanEnterGame)
            {
                SceneManager.LoadScene(SceneNames.Game);
                return;
            }

            _retryButton.onClick.AddListener(() => ConnectAsync().Forget());
            _startButton.onClick.AddListener(StartGame);
            // 새로 로그인할 때까지 저장된 세션을 지우지 않는다. 다시 열면 원래 계정으로 시작할 수 있다.
            _otherAccountButton.onClick.AddListener(() => ShowLogin(string.Empty));
            ConnectAsync().Forget();
        }
    }
}
