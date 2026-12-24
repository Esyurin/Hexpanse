using UnityEngine;

namespace Hexpanse.Network
{
    /// <summary>
    /// PlayerPrefs에 refresh token과 마지막 이메일만 저장한다. 비밀번호와 access token은 저장하지 않는다 (Auth ADR-003).
    /// </summary>
    public sealed class PlayerPrefsSessionStore : ISessionStore
    {
        private const string RefreshTokenKey = "Hexpanse.RefreshToken";
        private const string EmailKey = "Hexpanse.LastEmail";

        private static void Save(string key, string value)
        {
            try
            {
                PlayerPrefs.SetString(key, value);
                // Web에서는 Save를 불러야 브라우저 저장소에 쓴다.
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException)
            {
                // 이번 접속은 메모리의 세션으로 계속한다. 다음 접속에서는 다시 로그인해야 한다 (EC-006).
            }
        }

        public string LoadRefreshToken()
        {
            return PlayerPrefs.GetString(RefreshTokenKey, string.Empty);
        }

        public void SaveRefreshToken(string refreshToken)
        {
            Save(RefreshTokenKey, refreshToken);
        }

        public string LoadEmail()
        {
            return PlayerPrefs.GetString(EmailKey, string.Empty);
        }

        public void SaveEmail(string email)
        {
            Save(EmailKey, email);
        }

        public void ClearRefreshToken()
        {
            PlayerPrefs.DeleteKey(RefreshTokenKey);
            PlayerPrefs.Save();
        }
    }
}
