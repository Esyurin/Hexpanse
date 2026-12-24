namespace Hexpanse.Network
{
    /// <summary>
    /// 다음 접속에서 쓸 refresh token과 마지막 이메일의 저장소. 저장에 실패해도 예외를 던지지 않는다 (Auth ADR-003, EC-006).
    /// </summary>
    public interface ISessionStore
    {
        /// <returns>저장된 값. 없으면 빈 글자</returns>
        string LoadRefreshToken();
        void SaveRefreshToken(string refreshToken);
        /// <returns>마지막에 로그인한 이메일. 없으면 빈 글자</returns>
        string LoadEmail();
        void SaveEmail(string email);
        /// <summary>refresh token만 지운다. 이메일은 다음 로그인에서 쓰도록 남긴다.</summary>
        void ClearRefreshToken();
    }
}
