namespace Hexpanse.Domain.Festivals
{
    /// <summary>축제의 저장 기록. 기본값은 한 번도 열지 않은 상태다.</summary>
    public readonly struct FestivalRecord
    {
        public FestivalRecord(int heldCount, double remainingSeconds)
        {
            HeldCount = heldCount;
            RemainingSeconds = remainingSeconds;
        }

        /// <summary>지금까지 연 횟수.</summary>
        public int HeldCount { get; }

        /// <summary>열려 있는 축제의 남은 시간. 열려 있지 않으면 0이다.</summary>
        public double RemainingSeconds { get; }
    }
}
