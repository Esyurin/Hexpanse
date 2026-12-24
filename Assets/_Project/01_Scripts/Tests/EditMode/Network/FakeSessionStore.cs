using Hexpanse.Network;

namespace Hexpanse.Tests.EditMode.Network
{
    /// <summary>
    /// 메모리에만 두는 저장소. 저장하지 못하는 브라우저를 흉내 낼 수 있다.
    /// </summary>
    internal sealed class FakeSessionStore : ISessionStore
    {
        public string RefreshToken { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool CanSave { get; set; } = true;

        public string LoadRefreshToken()
        {
            return RefreshToken;
        }

        public void SaveRefreshToken(string refreshToken)
        {
            if (CanSave)
            {
                RefreshToken = refreshToken;
            }
        }

        public string LoadEmail()
        {
            return Email;
        }

        public void SaveEmail(string email)
        {
            if (CanSave)
            {
                Email = email;
            }
        }

        public void ClearRefreshToken()
        {
            RefreshToken = string.Empty;
        }
    }
}
