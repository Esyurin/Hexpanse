using System;

namespace Hexpanse.Domain.Capital
{
    /// <summary>
    /// 수도 업그레이드에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class CapitalConfig
    {
        public CapitalConfig(double baseCost, double costRate, double populationBonus, int ironStartLevel, double ironBaseCost, double ironCostRate)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isBaseCostValid = baseCost > 0d && !double.IsInfinity(baseCost);
            if (!isBaseCostValid)
            {
                throw new ArgumentException($"수도의 기본 비용은 0보다 큰 유한한 수여야 한다: {baseCost}", nameof(baseCost));
            }

            bool isCostRateValid = costRate >= 1d && !double.IsInfinity(costRate);
            if (!isCostRateValid)
            {
                throw new ArgumentException($"수도의 비용 증가율은 1 이상의 유한한 수여야 한다: {costRate}", nameof(costRate));
            }

            bool isBonusValid = populationBonus >= 0d && !double.IsInfinity(populationBonus);
            if (!isBonusValid)
            {
                throw new ArgumentException($"수도의 인구 보너스는 0 이상의 유한한 수여야 한다: {populationBonus}", nameof(populationBonus));
            }

            // 처음 레벨은 업그레이드로 도달하지 않는다.
            if (ironStartLevel <= NationCapital.StartLevel)
            {
                throw new ArgumentException($"철을 쓰기 시작하는 레벨은 {NationCapital.StartLevel}보다 커야 한다: {ironStartLevel}", nameof(ironStartLevel));
            }

            bool isIronBaseCostValid = ironBaseCost >= 0d && !double.IsInfinity(ironBaseCost);
            if (!isIronBaseCostValid)
            {
                throw new ArgumentException($"수도의 기본 철 비용은 0 이상의 유한한 수여야 한다: {ironBaseCost}", nameof(ironBaseCost));
            }

            bool isIronCostRateValid = ironCostRate >= 1d && !double.IsInfinity(ironCostRate);
            if (!isIronCostRateValid)
            {
                throw new ArgumentException($"수도의 철 비용 증가율은 1 이상의 유한한 수여야 한다: {ironCostRate}", nameof(ironCostRate));
            }

            BaseCost = baseCost;
            CostRate = costRate;
            PopulationBonus = populationBonus;
            IronStartLevel = ironStartLevel;
            IronBaseCost = ironBaseCost;
            IronCostRate = ironCostRate;
        }

        /// <summary>1레벨에서 2레벨로 올리는 비용.</summary>
        public double BaseCost { get; }

        /// <summary>레벨을 하나 올릴 때마다 비용에 곱하는 값.</summary>
        public double CostRate { get; }

        /// <summary>레벨마다 클릭과 시설로 얻는 인구에 더하는 비율. 0.1이면 10%씩 늘어난다.</summary>
        public double PopulationBonus { get; }

        /// <summary>이 레벨로 올릴 때부터 철도 쓴다.</summary>
        public int IronStartLevel { get; }

        /// <summary>IronStartLevel로 올릴 때 쓰는 철.</summary>
        public double IronBaseCost { get; }

        /// <summary>그 뒤로 레벨을 하나 올릴 때마다 철 비용에 곱하는 값.</summary>
        public double IronCostRate { get; }
    }
}
