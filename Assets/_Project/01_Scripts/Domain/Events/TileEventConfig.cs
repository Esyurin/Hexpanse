using System;

namespace Hexpanse.Domain.Events
{
    /// <summary>
    /// 사건과 태풍에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class TileEventConfig
    {
        public TileEventConfig(
            double intervalSeconds, double durationSeconds, double rewardSeconds, double rewardMinimum, double stormChance, int stormFacilityCount,
            RebellionConfig rebellion)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isIntervalValid = intervalSeconds > 0d && !double.IsInfinity(intervalSeconds);
            if (!isIntervalValid)
            {
                throw new ArgumentException($"사건의 간격은 0보다 큰 유한한 수여야 한다: {intervalSeconds}", nameof(intervalSeconds));
            }

            bool isDurationValid = durationSeconds > 0d && !double.IsInfinity(durationSeconds);
            if (!isDurationValid)
            {
                throw new ArgumentException($"사건의 지속 시간은 0보다 큰 유한한 수여야 한다: {durationSeconds}", nameof(durationSeconds));
            }

            bool isRewardSecondsValid = rewardSeconds >= 0d && !double.IsInfinity(rewardSeconds);
            if (!isRewardSecondsValid)
            {
                throw new ArgumentException($"보급의 생산 시간은 0 이상의 유한한 수여야 한다: {rewardSeconds}", nameof(rewardSeconds));
            }

            bool isRewardMinimumValid = rewardMinimum >= 0d && !double.IsInfinity(rewardMinimum);
            if (!isRewardMinimumValid)
            {
                throw new ArgumentException($"보급의 최소량은 0 이상의 유한한 수여야 한다: {rewardMinimum}", nameof(rewardMinimum));
            }

            bool isStormChanceValid = stormChance >= 0d && stormChance <= 1d;
            if (!isStormChanceValid)
            {
                throw new ArgumentException($"태풍의 확률은 0~1이어야 한다: {stormChance}", nameof(stormChance));
            }

            if (stormFacilityCount < 1)
            {
                throw new ArgumentException($"태풍이 멈추는 시설 수는 1 이상이어야 한다: {stormFacilityCount}", nameof(stormFacilityCount));
            }

            if (stormChance + rebellion.Chance > 1d)
            {
                throw new ArgumentException($"태풍과 반란의 확률을 더하면 1 이하여야 한다: {stormChance} + {rebellion.Chance}", nameof(rebellion));
            }

            IntervalSeconds = intervalSeconds;
            DurationSeconds = durationSeconds;
            RewardSeconds = rewardSeconds;
            RewardMinimum = rewardMinimum;
            StormChance = stormChance;
            StormFacilityCount = stormFacilityCount;
            Rebellion = rebellion;
        }

        /// <summary>한 사건이 끝나고 다음 사건이 생길 때까지의 시간.</summary>
        public double IntervalSeconds { get; }

        /// <summary>클릭하지 않은 사건이 사라질 때까지의 시간.</summary>
        public double DurationSeconds { get; }

        /// <summary>보급이 주는 양. 그 순간의 초당 수입이나 생산의 몇 초치인지로 정한다.</summary>
        public double RewardSeconds { get; }

        /// <summary>생산이 적어도 보급이 주는 최소량.</summary>
        public double RewardMinimum { get; }

        /// <summary>사건이 보급이 아니라 태풍일 확률.</summary>
        public double StormChance { get; }

        /// <summary>태풍 한 번이 멈추는 시설의 최대 수.</summary>
        public int StormFacilityCount { get; }

        public RebellionConfig Rebellion { get; }
    }
}
