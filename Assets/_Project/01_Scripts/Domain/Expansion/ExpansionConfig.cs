using System;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 확장 기준 인구에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class ExpansionConfig
    {
        public ExpansionConfig(double populationBase, double populationExponent)
        {
            ValidatePositive(populationBase, nameof(populationBase), "기준 인구 계수");
            ValidatePositive(populationExponent, nameof(populationExponent), "기준 인구 지수");

            PopulationBase = populationBase;
            PopulationExponent = populationExponent;
        }

        public double PopulationBase { get; }
        public double PopulationExponent { get; }

        private static void ValidatePositive(double value, string paramName, string label)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다 (EC-005).
            bool isValid = value > 0d && !double.IsInfinity(value);
            if (!isValid)
            {
                throw new ArgumentException($"{label}는 0보다 큰 유한한 수여야 한다: {value}", paramName);
            }
        }
    }
}
