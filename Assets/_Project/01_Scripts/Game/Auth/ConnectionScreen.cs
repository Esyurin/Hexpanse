using Cysharp.Threading.Tasks;
using Hexpanse.Network;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 로그인 씬의 시작 담당. 서버가 응답할 때까지 연결 화면을 보여 주고, 응답하면 로그인 화면을 켠다.
    /// </summary>
    public sealed class ConnectionScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _connectionPanel;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private GameObject _loginPanel;

        private async UniTaskVoid ConnectAsync()
        {
            _retryButton.gameObject.SetActive(false);
            _statusText.text = AuthMessages.Connecting;

            bool isAwake = await AuthServices.WakeUp.WaitUntilAwakeAsync(destroyCancellationToken);
            if (!isAwake)
            {
                _statusText.text = AuthMessages.For(AuthFailure.ConnectionFailed);
                _retryButton.gameObject.SetActive(true);
                return;
            }

            _connectionPanel.SetActive(false);
            _loginPanel.SetActive(true);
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
