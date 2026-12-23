using System;
using Hexpanse.Game.Economy;

namespace Hexpanse.Game.Expansion
{
    /// <summary>
    /// 영향력과 영향도의 설명. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class InfluenceFormat
    {
        private const double PercentScale = 100d;
        private const double SecondsPerMinute = 60d;

        /// <summary>점령한 타일이 이웃에게 주는 영향력.</summary>
        public static string FormatOwned(double influence)
        {
            return $"영향력 {EconomyNumberFormat.FormatRateTrimmed(influence)}";
        }

        /// <summary>점령되지 않은 타일의 영향도, 받는 영향력, 점령까지 남은 시간.</summary>
        public static string FormatInfluenced(double progress, double receivedInfluence, double remainingSeconds)
        {
            // 100%면 이미 점령됐어야 하므로 반올림하지 않는다.
            int percent = (int)(progress * PercentScale);
            return $"영향도 {percent}%\n받는 영향력 {EconomyNumberFormat.FormatRateTrimmed(receivedInfluence)}\n점령까지 {FormatTime(remainingSeconds)}";
        }

        private static string FormatTime(double seconds)
        {
            return seconds < SecondsPerMinute ? $"{Math.Ceiling(seconds)}초" : $"약 {Math.Ceiling(seconds / SecondsPerMinute)}분";
        }
    }
}
