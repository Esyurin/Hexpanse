using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 플레이 중에 세션이 끝나면 안내를 남기고 로그인 씬으로 보낸다 (Auth EC-009).
    /// </summary>
    public sealed class SessionExpiryHandler : MonoBehaviour
    {
        private static void ReturnToLogin()
        {
            AuthServices.LeaveExpiryNotice();
            SceneManager.LoadScene(SceneNames.Login);
        }

        private void OnEnable()
        {
            AuthServices.Session.Expired += ReturnToLogin;
        }

        // 세션은 씬보다 오래 살아 있다.
        private void OnDisable()
        {
            AuthServices.Session.Expired -= ReturnToLogin;
        }
    }
}
