using System;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Development
{
    /// <summary>
    /// 자원 등급의 개발 단계 하나 (서버 resource_levels 한 행).
    /// </summary>
    public sealed class ResourceLevel
    {
        public ResourceLevel(ResourceTier tier, int level, double cost, double income)
        {
            if (tier == ResourceTier.None || !Enum.IsDefined(typeof(ResourceTier), tier))
            {
                throw new ArgumentException($"자원 등급이 올바르지 않다: {tier}", nameof(tier));
            }

            if (level < 1)
            {
                throw new ArgumentException($"개발 단계는 1 이상이어야 한다: {level}", nameof(level));
            }

            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isCostValid = cost > 0d && !double.IsInfinity(cost);
            if (!isCostValid)
            {
                throw new ArgumentException($"개발 비용은 0보다 큰 유한한 수여야 한다: {cost}", nameof(cost));
            }

            bool isIncomeValid = income >= 0d && !double.IsInfinity(income);
            if (!isIncomeValid)
            {
                throw new ArgumentException($"개발 수입은 0 이상의 유한한 수여야 한다: {income}", nameof(income));
            }

            Tier = tier;
            Level = level;
            Cost = cost;
            Income = income;
        }

        public ResourceTier Tier { get; }
        public int Level { get; }

        /// <summary>바로 아래 단계에서 이 단계로 올리는 비용.</summary>
        public double Cost { get; }

        /// <summary>이 단계의 초당 수입. 아래 단계의 수입과 더하지 않는다.</summary>
        public double Income { get; }
    }
}
