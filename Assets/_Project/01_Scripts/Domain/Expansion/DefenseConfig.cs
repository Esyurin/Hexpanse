using System;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 빼앗기고 있는 타일을 클릭으로 지키는 규칙에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class DefenseConfig
    {
        /// <param name="requiredClicks">타일 하나를 지키는 데 필요한 클릭 수.</param>
        /// <param name="holdSeconds">지켜 낸 타일을 빼앗기지 않는 시간.</param>
        public DefenseConfig(int requiredClicks, double holdSeconds)
        {
            if (requiredClicks < 1)
            {
                throw new ArgumentException($"방어 클릭 수는 1 이상이어야 한다: {requiredClicks}", nameof(requiredClicks));
            }

            // NaN도 함께 걸러진다.
            if (!(holdSeconds > 0d) || double.IsInfinity(holdSeconds))
            {
                throw new ArgumentException($"방어 시간은 0보다 큰 유한한 수여야 한다: {holdSeconds}", nameof(holdSeconds));
            }

            RequiredClicks = requiredClicks;
            HoldSeconds = holdSeconds;
        }

        public int RequiredClicks { get; }
        public double HoldSeconds { get; }
    }
}
