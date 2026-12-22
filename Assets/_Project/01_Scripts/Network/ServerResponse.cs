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
    }
}
