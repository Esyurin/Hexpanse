namespace Hexpanse.Network
{
    /// <summary>
    /// 실패한 응답을 실패 이유로 바꾼다 (Auth Spec 5.2).
    /// </summary>
    public static class AuthErrorParser
    {
        public static AuthFailure ParseLoginFailure(ServerResponse response)
        {
            return response.StatusCode switch
            {
                0 or 502 or 503 or 504 => AuthFailure.ConnectionFailed,
                401 => AuthFailure.InvalidCredentials,
                429 => AuthFailure.RateLimited,
                _ => AuthFailure.Unknown,
            };
        }
    }
}
