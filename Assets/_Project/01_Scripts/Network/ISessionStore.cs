namespace Hexpanse.Network
{
    /// <summary>
    /// 다음 접속에서 쓸 refresh token의 저장소. 저장에 실패해도 예외를 던지지 않는다 (Auth ADR-003, EC-006).
    /// </summary>
    public interface ISessionStore
    {
        /// <returns>저장된 값. 없으면 빈 글자</returns>
        string LoadRefreshToken();
        void SaveRefreshToken(string refreshToken);
        void Clear();
    }
}
