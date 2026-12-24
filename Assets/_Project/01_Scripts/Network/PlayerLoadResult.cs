namespace Hexpanse.Network
{
    public enum PlayerLoadStatus
    {
        Loaded,
        /// <summary>서버에서 받지 못했다.</summary>
        Unavailable,
        /// <summary>받았지만 읽을 수 없다. 다시 받아도 같다.</summary>
        Unreadable,
        SessionEnded,
    }

    /// <summary>
    /// 유저 데이터를 불러온 결과. 저장 데이터와 경과 시간은 성공했을 때만 있다.
    /// </summary>
    public readonly struct PlayerLoadResult
    {
        public PlayerLoadResult(PlayerLoadStatus status, PlayerSaveData saveData, int offlineSeconds)
        {
            Status = status;
            SaveData = saveData;
            OfflineSeconds = offlineSeconds;
        }

        public PlayerLoadStatus Status { get; }
        public PlayerSaveData SaveData { get; }

        /// <summary>마지막 저장부터 지난 시간. 서버가 잰다.</summary>
        public int OfflineSeconds { get; }
    }
}
