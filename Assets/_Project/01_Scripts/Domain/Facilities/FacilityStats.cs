using System;

namespace Hexpanse.Domain.Facilities
{
    /// <summary>
    /// 시설 한 종류의 수치 (서버 facilities 한 행). 효과와 보너스의 의미는 종류마다 다르다 (FacilitySpec 5.1).
    /// </summary>
    public sealed class FacilityStats
    {
        public FacilityStats(FacilityKind kind, double baseCost, double costRate, double effect, double adjacencyBonus)
        {
            if (!Enum.IsDefined(typeof(FacilityKind), kind))
            {
                throw new ArgumentException($"시설 종류가 올바르지 않다: {kind}", nameof(kind));
            }

            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isBaseCostValid = baseCost > 0d && !double.IsInfinity(baseCost);
            if (!isBaseCostValid)
            {
                throw new ArgumentException($"{kind}의 기본 비용은 0보다 큰 유한한 수여야 한다: {baseCost}", nameof(baseCost));
            }

            bool isCostRateValid = costRate >= 1d && !double.IsInfinity(costRate);
            if (!isCostRateValid)
            {
                throw new ArgumentException($"{kind}의 비용 증가율은 1 이상의 유한한 수여야 한다: {costRate}", nameof(costRate));
            }

            bool isEffectValid = effect >= 0d && !double.IsInfinity(effect);
            if (!isEffectValid)
            {
                throw new ArgumentException($"{kind}의 효과는 0 이상의 유한한 수여야 한다: {effect}", nameof(effect));
            }

            bool isBonusValid = adjacencyBonus >= 0d && !double.IsInfinity(adjacencyBonus);
            if (!isBonusValid)
            {
                throw new ArgumentException($"{kind}의 인접 보너스는 0 이상의 유한한 수여야 한다: {adjacencyBonus}", nameof(adjacencyBonus));
            }

            Kind = kind;
            BaseCost = baseCost;
            CostRate = costRate;
            Effect = effect;
            AdjacencyBonus = adjacencyBonus;
        }

        public FacilityKind Kind { get; }
        public double BaseCost { get; }

        /// <summary>같은 종류를 하나 놓을 때마다 비용에 곱하는 값.</summary>
        public double CostRate { get; }

        public double Effect { get; }
        public double AdjacencyBonus { get; }
    }
}
