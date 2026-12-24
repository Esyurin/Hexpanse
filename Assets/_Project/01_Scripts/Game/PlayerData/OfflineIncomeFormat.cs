using System.Globalization;
using Hexpanse.Game.Economy;

namespace Hexpanse.Game.PlayerData
{
    /// <summary>
    /// 오프라인 수익 팝업의 표기 (OfflineIncome Spec 5.3). 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class OfflineIncomeFormat
    {
        private const long SecondsPerMinute = 60;
        private const long MinutesPerHour = 60;

        public static string FormatElapsed(double elapsedSeconds)
        {
            return $"자리를 비운 동안 ({FormatDuration(elapsedSeconds)})";
        }

        public static string FormatMoney(double money)
        {
            return $"돈 +{EconomyNumberFormat.FormatAmount(money)}";
        }

        public static string FormatCap(double maxHours)
        {
            return $"최대 {EconomyNumberFormat.FormatRateTrimmed(maxHours)}시간까지 쌓입니다";
        }

        // 분 미만은 버리고 0인 단위는 뺀다. 팝업은 1분 이상일 때만 나온다.
        private static string FormatDuration(double elapsedSeconds)
        {
            long totalMinutes = (long)elapsedSeconds / SecondsPerMinute;
            string hours = (totalMinutes / MinutesPerHour).ToString(CultureInfo.InvariantCulture);
            string minutes = (totalMinutes % MinutesPerHour).ToString(CultureInfo.InvariantCulture);
            if (totalMinutes < MinutesPerHour)
            {
                return $"{minutes}분";
            }

            return totalMinutes % MinutesPerHour == 0 ? $"{hours}시간" : $"{hours}시간 {minutes}분";
        }
    }
}
