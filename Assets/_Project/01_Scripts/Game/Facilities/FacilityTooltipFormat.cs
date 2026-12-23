using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Economy;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 시설 툴팁의 본문. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class FacilityTooltipFormat
    {
        private const double PercentScale = 100d;

        /// <summary>놓인 시설이 지금 내는 효과와 인접 보너스 조건.</summary>
        public static string FormatPlaced(FacilityStats stats, double output)
        {
            return $"{FacilityOutputFormat.Format(stats.Kind, output)}\n{FormatNeighborRule(stats)}";
        }

        /// <summary>하나 지었을 때의 기본 효과, 인접 보너스 조건, 다음 비용.</summary>
        public static string FormatPurchase(FacilityStats stats, double baseOutput, double cost)
        {
            string costLine = $"비용 {EconomyNumberFormat.FormatAmountCeiling(cost)}";

            // 광산은 이웃이 있어야만 효과가 있어 기본 효과가 따로 없다 (Facility Spec 5.2).
            return stats.Kind == FacilityKind.Mine
                ? $"{FormatNeighborRule(stats)}\n{costLine}"
                : $"{FacilityOutputFormat.Format(stats.Kind, baseOutput)}\n{FormatNeighborRule(stats)}\n{costLine}";
        }

        private static string FormatNeighborRule(FacilityStats stats)
        {
            return stats.Kind switch
            {
                FacilityKind.Farm => $"이웃한 농장마다 효과 +{FormatPercent(stats.AdjacencyBonus)}%",
                FacilityKind.Temple => $"수도 옆이면 효과 {EconomyNumberFormat.FormatRateTrimmed(stats.AdjacencyBonus)}배",
                FacilityKind.Market => $"이웃한 개발된 자원마다 +{FormatPercent(stats.AdjacencyBonus)}%p",
                FacilityKind.Mine => $"이웃한 자원 수입 +{FormatPercent(stats.Effect)}%",
                _ => string.Empty,
            };
        }

        private static string FormatPercent(double ratio)
        {
            return EconomyNumberFormat.FormatRateTrimmed(ratio * PercentScale);
        }
    }
}
