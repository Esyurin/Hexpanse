namespace Hexpanse.Network
{
    public enum DesignLoadStatus
    {
        Loaded,
        /// <summary>서버에서 받지 못했다.</summary>
        Unavailable,
        /// <summary>받았지만 쓸 수 없다. 서버의 수치를 고쳐야 한다.</summary>
        Unreadable,
    }

    /// <summary>
    /// 기획 데이터를 받은 결과. 데이터는 성공했을 때만, 이유는 쓸 수 없을 때만 있다.
    /// </summary>
    public readonly struct DesignLoadResult
    {
        public DesignLoadResult(DesignLoadStatus status, GameDesignData data, string error)
        {
            Status = status;
            Data = data;
            Error = error;
        }

        public DesignLoadStatus Status { get; }
        public GameDesignData Data { get; }
        /// <summary>개발자가 볼 이유. 화면에 표시하지 않는다.</summary>
        public string Error { get; }
    }
}
