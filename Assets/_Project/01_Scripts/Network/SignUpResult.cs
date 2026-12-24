namespace Hexpanse.Network
{
    /// <summary>
    /// 가입과 이어지는 로그인의 결과. 가입만 되고 로그인이 실패한 경우를 구분한다 (Auth EC-003).
    /// </summary>
    public readonly struct SignUpResult
    {
        public SignUpResult(bool isRegistered, AuthFailure failure)
        {
            IsRegistered = isRegistered;
            Failure = failure;
        }

        public bool IsRegistered { get; }

        /// <summary>가입되지 않았으면 가입이, 가입됐으면 로그인이 실패한 이유</summary>
        public AuthFailure Failure { get; }
    }
}
