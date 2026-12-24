namespace Hexpanse.Domain.Achievements
{
    /// <summary>업적 하나의 저장 기록.</summary>
    public readonly struct AchievementRecord
    {
        public AchievementRecord(AchievementKind kind, double value)
        {
            Kind = kind;
            Value = value;
        }

        public AchievementKind Kind { get; }

        /// <summary>지금까지의 최고값 또는 누적값. 달성한 목표는 이 값으로 다시 센다.</summary>
        public double Value { get; }
    }
}
