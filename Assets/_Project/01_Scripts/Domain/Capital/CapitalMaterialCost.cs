using System;
using Hexpanse.Domain.Economy;

namespace Hexpanse.Domain.Capital
{
    /// <summary>
    /// 수도 업그레이드에 돈과 함께 쓰는 자원 한 종류의 비용. 정해진 레벨부터 다음 자원이 시작하는 레벨 전까지 쓴다.
    /// </summary>
    public sealed class CapitalMaterialCost
    {
        public CapitalMaterialCost(MaterialKind kind, int startLevel, double baseCost, double costRate)
        {
            // 처음 레벨은 업그레이드로 도달하지 않는다.
            if (startLevel <= NationCapital.StartLevel)
            {
                throw new ArgumentException($"{kind}을 쓰기 시작하는 레벨은 {NationCapital.StartLevel}보다 커야 한다: {startLevel}", nameof(startLevel));
            }

            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isBaseCostValid = baseCost >= 0d && !double.IsInfinity(baseCost);
            if (!isBaseCostValid)
            {
                throw new ArgumentException($"수도의 기본 {kind} 비용은 0 이상의 유한한 수여야 한다: {baseCost}", nameof(baseCost));
            }

            bool isCostRateValid = costRate >= 1d && !double.IsInfinity(costRate);
            if (!isCostRateValid)
            {
                throw new ArgumentException($"수도의 {kind} 비용 증가율은 1 이상의 유한한 수여야 한다: {costRate}", nameof(costRate));
            }

            Kind = kind;
            StartLevel = startLevel;
            BaseCost = baseCost;
            CostRate = costRate;
        }

        public MaterialKind Kind { get; }

        /// <summary>이 레벨로 올릴 때부터 쓴다.</summary>
        public int StartLevel { get; }

        /// <summary>StartLevel로 올릴 때 쓰는 양.</summary>
        public double BaseCost { get; }

        /// <summary>그 뒤로 레벨을 하나 올릴 때마다 곱하는 값.</summary>
        public double CostRate { get; }

        /// <summary>그 레벨로 올릴 때 쓰는 양.</summary>
        public double GetCost(int targetLevel)
        {
            return targetLevel < StartLevel ? 0d : BaseCost * Math.Pow(CostRate, targetLevel - StartLevel);
        }
    }
}
