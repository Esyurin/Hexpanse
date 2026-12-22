namespace Hexpanse.Network
{
    /// <summary>
    /// 서버 응답. 서버에 닿지 못했거나 시간이 초과되면 상태 코드가 0이다.
    /// </summary>
    public readonly struct ServerResponse
    {
        public static readonly ServerResponse ConnectionFailure = new(0, string.Empty);
        /// <summary>서버에 묻지 않아도 세션이 없음을 아는 경우의 응답</summary>
        public static readonly ServerResponse Unauthorized = new(401, string.Empty);

        public ServerResponse(long statusCode, string body)
        {
            StatusCode = statusCode;
            Body = body;
        }

        public long StatusCode { get; }
        public string Body { get; }
        public bool IsUnauthorized => StatusCode == 401;
        public bool IsSuccess => StatusCode is >= 200 and < 300;

        /// <summary>잠시 뒤 다시 보내면 성공할 수 있는 실패 (Auth Spec 5.2)</summary>
        public bool IsTemporaryFailure => StatusCode is 0 or 502 or 503 or 504;
    }
}
