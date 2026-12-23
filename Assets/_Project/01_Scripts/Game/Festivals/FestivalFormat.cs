using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Economy;
using Hexpanse.Game.Economy;

namespace Hexpanse.Game.Festivals
{
    /// <summary>
    /// 축제의 설명. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class FestivalFormat
    {
        private const double PercentScale = 100d;
        private const int SecondsPerMinute = 60;

        /// <summary>열려 있는 축제의 효과와 남은 시간.</summary>
        public static string FormatActive(double populationBonus, double remainingSeconds)
        {
            // 조금이라도 남았으면 0초로 보이지 않게 올린다.
            int seconds = (int)Math.Ceiling(remainingSeconds);
            return $"인구 +{FormatPercent(populationBonus)}\n{seconds / SecondsPerMinute}:{seconds % SecondsPerMinute:00} 남음";
        }

        /// <summary>축제를 열면 얻는 효과와 비용.</summary>
        public static string FormatTooltip(double populationBonus, double durationSeconds, IReadOnlyList<MaterialAmount> costs)
        {
            string costLine = string.Join(", ", costs.Select(cost => MaterialFormat.FormatAmount(cost.Kind, cost.Amount)));
            string minutes = EconomyNumberFormat.FormatRateTrimmed(durationSeconds / SecondsPerMinute);
            return $"{minutes}분 동안 클릭과 시설 인구 +{FormatPercent(populationBonus)}\n비용 {costLine}";
        }

        private static string FormatPercent(double rate)
        {
            return $"{EconomyNumberFormat.FormatRateTrimmed(rate * PercentScale)}%";
        }
    }
}
