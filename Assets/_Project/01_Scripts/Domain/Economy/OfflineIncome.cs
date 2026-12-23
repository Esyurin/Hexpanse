using System;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 게임을 끈 동안 번 돈의 계산 결과. 지급은 하지 않는다 (OfflineIncome ADR-001).
    /// </summary>
    public readonly struct OfflineIncome
    {
        private const double SecondsPerHour = 3600d;
        // 새로 고침처럼 짧게 비웠을 때는 알리지 않는다 (Spec FR-006).
        private const double MinAnnouncedSeconds = 60d;
        private const double MinAnnouncedMoney = 1d;

        /// <param name="config">상한과 효율.</param>
        /// <param name="elapsedSeconds">서버가 잰 경과 시간. 0보다 작으면 0으로 본다.</param>
        /// <param name="incomePerSecond">복원한 상태의 초당 돈 수입.</param>
        public OfflineIncome(OfflineIncomeConfig config, double elapsedSeconds, double incomePerSecond)
        {
            double maxSeconds = config.MaxHours * SecondsPerHour;
            double paidSeconds = Math.Clamp(elapsedSeconds, 0d, maxSeconds);
            ElapsedSeconds = Math.Max(elapsedSeconds, 0d);
            IsCapped = elapsedSeconds > maxSeconds;
            Money = paidSeconds * incomePerSecond * config.Efficiency;
        }

        /// <summary>자리를 비운 시간. 상한을 적용하지 않은 값이다.</summary>
        public double ElapsedSeconds { get; }

        /// <summary>상한을 넘어 그만큼은 받지 못했다.</summary>
        public bool IsCapped { get; }

        /// <summary>받을 돈.</summary>
        public double Money { get; }

        /// <summary>유저에게 알릴 만큼 오래 비웠고 받을 돈도 있다.</summary>
        public bool ShouldAnnounce => ElapsedSeconds >= MinAnnouncedSeconds && Money >= MinAnnouncedMoney;
    }
}
