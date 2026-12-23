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

        /// <summary>주인이 있는 타일이 이웃에게 주는 영향력.</summary>
        public static string FormatOwned(double influence)
        {
            return $"영향력 {EconomyNumberFormat.FormatRateTrimmed(influence)}";
        }

        /// <summary>내가 얻고 있는 타일의 영향도, 받는 영향력, 점령까지 남은 시간. 다른 국가가 더 강하면 그 사실을 알린다.</summary>
        public static string FormatInfluenced(double progress, double effectiveInfluence, double remainingSeconds)
        {
            string progressLine = FormatProgress(progress);
            return effectiveInfluence > 0d
                ? $"{progressLine}\n받는 영향력 {EconomyNumberFormat.FormatRateTrimmed(effectiveInfluence)}\n점령까지 {FormatTime(remainingSeconds)}"
                : $"{progressLine}\n상대의 영향력이 더 강함";
        }

        /// <summary>빼앗기고 있는 내 타일의 영향도와 남은 시간. 영향도가 되돌아가는 중이면 시간은 없다.</summary>
        public static string FormatAttacked(double progress, double effectiveInfluence, double remainingSeconds)
        {
            string progressLine = $"상대의 {FormatProgress(progress)}";
            return effectiveInfluence > 0d ? $"{progressLine}\n빼앗기기까지 {FormatTime(remainingSeconds)}" : progressLine;
        }

        // 100%면 이미 주인이 바뀌었어야 하므로 반올림하지 않는다.
        private static string FormatProgress(double progress)
        {
            return $"영향도 {(int)(progress * PercentScale)}%";
        }

        private static string FormatTime(double seconds)
        {
            return seconds < SecondsPerMinute ? $"{Math.Ceiling(seconds)}초" : $"약 {Math.Ceiling(seconds / SecondsPerMinute)}분";
        }
    }
}
