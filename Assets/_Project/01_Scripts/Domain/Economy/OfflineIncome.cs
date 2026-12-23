using System;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 게임을 끈 동안 번 돈의 계산 결과. 지급은 하지 않는다 (OfflineIncome ADR-001).
    /// </summary>
    public readonly struct OfflineIncome
    {
        private const double SecondsPerHour = 3600d;

        /// <param name="config">상한과 효율.</param>
        /// <param name="elapsedSeconds">서버가 잰 경과 시간. 0보다 작으면 0으로 본다.</param>
        /// <param name="incomePerSecond">복원한 상태의 초당 돈 수입.</param>
        public OfflineIncome(OfflineIncomeConfig config, double elapsedSeconds, double incomePerSecond)
        {
            double paidSeconds = Math.Clamp(elapsedSeconds, 0d, config.MaxHours * SecondsPerHour);
            Money = paidSeconds * incomePerSecond * config.Efficiency;
        }

        /// <summary>받을 돈.</summary>
        public double Money { get; }
    }
}
