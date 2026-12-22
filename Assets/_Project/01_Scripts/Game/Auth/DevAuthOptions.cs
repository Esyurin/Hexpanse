#if UNITY_EDITOR
using UnityEditor;

namespace Hexpanse.Game.Auth
{
    /// <summary>
    /// 에디터에서만 쓰는 인증 옵션. 값은 이 컴퓨터에만 저장되고 빌드에는 들어가지 않는다 (Auth FR-017).
    /// </summary>
    public static class DevAuthOptions
    {
        private const string SkipLoginMenuPath = "Hexpanse/로그인 생략";
        private const string SkipLoginPrefsKey = "Hexpanse.SkipLogin";
        private const string UseLocalServerMenuPath = "Hexpanse/로컬 서버 사용";
        private const string UseLocalServerPrefsKey = "Hexpanse.UseLocalServer";

        public static bool ShouldSkipLogin => EditorPrefs.GetBool(SkipLoginPrefsKey, false);
        public static bool ShouldUseLocalServer => EditorPrefs.GetBool(UseLocalServerPrefsKey, false);

        [MenuItem(SkipLoginMenuPath)]
        private static void ToggleSkipLogin()
        {
            EditorPrefs.SetBool(SkipLoginPrefsKey, !ShouldSkipLogin);
        }

        [MenuItem(SkipLoginMenuPath, true)]
        private static bool ValidateSkipLogin()
        {
            Menu.SetChecked(SkipLoginMenuPath, ShouldSkipLogin);
            return true;
        }

        [MenuItem(UseLocalServerMenuPath)]
        private static void ToggleUseLocalServer()
        {
            EditorPrefs.SetBool(UseLocalServerPrefsKey, !ShouldUseLocalServer);
        }

        [MenuItem(UseLocalServerMenuPath, true)]
        private static bool ValidateUseLocalServer()
        {
            Menu.SetChecked(UseLocalServerMenuPath, ShouldUseLocalServer);
            return true;
        }
    }
}
#endif
