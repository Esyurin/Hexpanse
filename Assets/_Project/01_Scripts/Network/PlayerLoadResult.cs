namespace Hexpanse.Network
{
    public enum PlayerLoadStatus
    {
        Loaded,
        Failed,
        SessionEnded,
    }

    /// <summary>
    /// 유저 데이터를 불러온 결과. 저장 데이터는 성공했을 때만 있다.
    /// </summary>
    public readonly struct PlayerLoadResult
    {
        public PlayerLoadResult(PlayerLoadStatus status, PlayerSaveData saveData)
        {
            Status = status;
            SaveData = saveData;
        }

        public PlayerLoadStatus Status { get; }
        public PlayerSaveData SaveData { get; }
    }
}
