namespace Hexpanse.Network
{
    /// <summary>
    /// 인증 요청이 실패한 이유. 성공하면 None이다.
    /// </summary>
    public enum AuthFailure
    {
        None,
        InvalidCredentials,
        SessionRejected,
        EmailTaken,
        EmailRejected,
        PasswordRejected,
        ConnectionFailed,
        RateLimited,
        Unknown,
    }
}
