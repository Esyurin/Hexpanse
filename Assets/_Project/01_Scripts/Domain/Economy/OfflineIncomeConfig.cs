using System;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 오프라인 수익의 상한과 효율. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class OfflineIncomeConfig
    {
        public OfflineIncomeConfig(double maxHours, double efficiency)
        {
            ValidateAmount(maxHours, nameof(maxHours));
            ValidateAmount(efficiency, nameof(efficiency));

            MaxHours = maxHours;
            Efficiency = efficiency;
        }

        /// <summary>돈이 쌓이는 최대 시간.</summary>
        public double MaxHours { get; }

        /// <summary>켜 두었을 때의 수입에 곱하는 비율. 1이면 100%다.</summary>
        public double Efficiency { get; }

        private static void ValidateAmount(double amount, string paramName)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isValid = amount >= 0d && !double.IsInfinity(amount);
            if (!isValid)
            {
                throw new ArgumentException($"오프라인 수익 수치는 0 이상의 유한한 수여야 한다: {amount}", paramName);
            }
        }
    }
}
