using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 로그인 씬의 시작 담당. 서버를 깨우고 저장된 세션으로 자동 로그인하며, 세션이 없으면 로그인 화면을 켠다.
    /// </summary>
    public sealed class ConnectionScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _connectionPanel;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private GameObject _loginPanel;

        private void ShowFailure(AuthFailure failure)
        {
            _statusText.text = AuthMessages.For(failure);
            _retryButton.gameObject.SetActive(true);
        }

        private void ShowLogin()
        {
            _connectionPanel.SetActive(false);
            _loginPanel.SetActive(true);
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
                ShowLogin();
                return;
            }

            AuthFailure failure = await AuthServices.Session.RestoreAsync(AuthServices.StartupRetry, destroyCancellationToken);
            switch (failure)
            {
                case AuthFailure.None:
                    SceneManager.LoadScene(SceneNames.Game);
                    break;
                case AuthFailure.SessionRejected:
                    ShowLogin();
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
            ConnectAsync().Forget();
        }
    }
}
