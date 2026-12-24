using System;
using System.Collections.Generic;
using System.Linq;

namespace Hexpanse.Domain.Capital
{
    /// <summary>
    /// 수도 업그레이드에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class CapitalConfig
    {
        public CapitalConfig(double baseCost, double costRate, double populationBonus, IReadOnlyList<CapitalMaterialCost> materialCosts)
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

            // 보유량은 자원마다 따로 확인하므로 같은 자원이 두 번 있으면 모자란데도 충분해 보인다.
            if (materialCosts.Select(cost => cost.Kind).Distinct().Count() != materialCosts.Count)
            {
                throw new ArgumentException("수도의 비용에 같은 자원이 두 번 이상 있다", nameof(materialCosts));
            }

            BaseCost = baseCost;
            CostRate = costRate;
            PopulationBonus = populationBonus;
            MaterialCosts = materialCosts.OrderBy(cost => cost.StartLevel).ToArray();
        }

        /// <summary>1레벨에서 2레벨로 올리는 비용.</summary>
        public double BaseCost { get; }

        /// <summary>레벨을 하나 올릴 때마다 비용에 곱하는 값.</summary>
        public double CostRate { get; }

        /// <summary>레벨마다 클릭과 시설로 얻는 인구에 더하는 비율. 0.1이면 10%씩 늘어난다.</summary>
        public double PopulationBonus { get; }

        /// <summary>돈과 함께 쓰는 자원별 비용. 쓰기 시작하는 레벨 순서다.</summary>
        public IReadOnlyList<CapitalMaterialCost> MaterialCosts { get; }
    }
}
