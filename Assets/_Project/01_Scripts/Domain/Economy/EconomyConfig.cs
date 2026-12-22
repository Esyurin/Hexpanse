using System;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 경제 규칙에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class EconomyConfig
    {
        public EconomyConfig(double populationPerClick, double incomePerPopulation)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다 (EC-006).
            bool isClickValid = populationPerClick > 0d && !double.IsInfinity(populationPerClick);
            if (!isClickValid)
            {
                throw new ArgumentException(
                    $"클릭당 인구는 0보다 큰 유한한 수여야 한다: {populationPerClick}", nameof(populationPerClick));
            }

            bool isIncomeValid = incomePerPopulation >= 0d && !double.IsInfinity(incomePerPopulation);
            if (!isIncomeValid)
            {
                throw new ArgumentException(
                    $"인구당 수입은 0 이상의 유한한 수여야 한다: {incomePerPopulation}", nameof(incomePerPopulation));
            }

            PopulationPerClick = populationPerClick;
            IncomePerPopulation = incomePerPopulation;
        }

        public double PopulationPerClick { get; }

        /// <summary>인구 1이 1초에 버는 돈.</summary>
        public double IncomePerPopulation { get; }
    }
}
