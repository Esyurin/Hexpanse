namespace Hexpanse.Network
{
    /// <summary>
    /// 서버 응답. 서버에 닿지 못했거나 시간이 초과되면 상태 코드가 0이다.
    /// </summary>
    public readonly struct ServerResponse
    {
        public static readonly ServerResponse ConnectionFailure = new(0, string.Empty);

        public ServerResponse(long statusCode, string body)
        {
            StatusCode = statusCode;
            Body = body;
        }

        public long StatusCode { get; }
        public string Body { get; }
        public bool IsSuccess => StatusCode is >= 200 and < 300;

        /// <summary>잠시 뒤 다시 보내면 성공할 수 있는 실패 (Auth Spec 5.2)</summary>
        public bool IsTemporaryFailure => StatusCode is 0 or 502 or 503 or 504;
    }
}
