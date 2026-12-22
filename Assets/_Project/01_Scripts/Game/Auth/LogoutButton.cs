using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 저장하지 않고 바로 로그아웃하는 버튼. 게임 상태는 씬과 함께 사라진다 (Auth ADR-001).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class LogoutButton : MonoBehaviour
    {
        public static void LogOut()
        {
            AuthServices.Session.LogOut();
            SceneManager.LoadScene(SceneNames.Login);
        }

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(LogOut);
        }
    }
}
