using System;
using System.Collections.Generic;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Economy;

namespace Hexpanse.Domain.Festivals
{
    /// <summary>
    /// 축제에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class FestivalConfig
    {
        public FestivalConfig(int unlockLevel, double durationSeconds, double populationBonus, IReadOnlyList<MaterialAmount> baseCosts, double costRate)
        {
            if (unlockLevel < NationCapital.StartLevel)
            {
                throw new ArgumentException($"축제의 해금 레벨은 {NationCapital.StartLevel} 이상이어야 한다: {unlockLevel}", nameof(unlockLevel));
            }

            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isDurationValid = durationSeconds > 0d && !double.IsInfinity(durationSeconds);
            if (!isDurationValid)
            {
                throw new ArgumentException($"축제 시간은 0보다 큰 유한한 수여야 한다: {durationSeconds}", nameof(durationSeconds));
            }

            bool isBonusValid = populationBonus >= 0d && !double.IsInfinity(populationBonus);
            if (!isBonusValid)
            {
                throw new ArgumentException($"축제의 인구 보너스는 0 이상의 유한한 수여야 한다: {populationBonus}", nameof(populationBonus));
            }

            MaterialCosts.Validate(baseCosts, nameof(baseCosts));

            bool isCostRateValid = costRate >= 1d && !double.IsInfinity(costRate);
            if (!isCostRateValid)
            {
                throw new ArgumentException($"축제의 비용 증가율은 1 이상의 유한한 수여야 한다: {costRate}", nameof(costRate));
            }

            UnlockLevel = unlockLevel;
            DurationSeconds = durationSeconds;
            PopulationBonus = populationBonus;
            BaseCosts = baseCosts;
            CostRate = costRate;
        }

        /// <summary>축제를 열 수 있는 가장 낮은 수도 레벨.</summary>
        public int UnlockLevel { get; }

        public double DurationSeconds { get; }

        /// <summary>축제 동안 클릭과 시설로 얻는 인구에 더하는 비율. 0.5면 50% 늘어난다.</summary>
        public double PopulationBonus { get; }

        /// <summary>첫 축제에 쓰는 자원.</summary>
        public IReadOnlyList<MaterialAmount> BaseCosts { get; }

        /// <summary>축제를 열 때마다 비용에 곱하는 값.</summary>
        public double CostRate { get; }
    }
}
