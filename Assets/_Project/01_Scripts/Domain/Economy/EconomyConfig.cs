using System;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 경제 규칙에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class EconomyConfig
    {
        public EconomyConfig(double populationPerClick)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다 (EC-006).
            bool isValid = populationPerClick > 0d && !double.IsInfinity(populationPerClick);
            if (!isValid)
            {
                throw new ArgumentException(
                    $"클릭당 인구는 0보다 큰 유한한 수여야 한다: {populationPerClick}", nameof(populationPerClick));
            }

            PopulationPerClick = populationPerClick;
        }

        public double PopulationPerClick { get; }
    }
}
