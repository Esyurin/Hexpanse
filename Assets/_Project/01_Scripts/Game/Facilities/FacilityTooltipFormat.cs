using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Map;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 시설 툴팁의 본문. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class FacilityTooltipFormat
    {
        /// <summary>태풍으로 멈춘 시설의 설명.</summary>
        public const string SuspendedText = "태풍으로 멈춤\n클릭하면 바로 복구";

        private const double PercentScale = 100d;

        /// <summary>놓인 시설이 지금 내는 효과와 보너스 조건.</summary>
        public static string FormatPlaced(FacilityStats stats, double output, double materialOutput)
        {
            return $"{FacilityOutputFormat.FormatWithMaterial(stats, output, materialOutput)}\n{FormatBonusRule(stats)}";
        }

        /// <summary>하나 지었을 때의 기본 효과, 보너스 조건, 다음 비용.</summary>
        public static string FormatPurchase(FacilityStats stats, double baseOutput, double cost, double wheatCost)
        {
            string costLine = $"비용 {MaterialFormat.FormatCost(cost, MaterialKind.Wheat, wheatCost)}";

            // 광산의 돈 수입은 이웃이 있어야만 생기므로 철만 보여 준다 (Facility Spec 5.2).
            string outputLine = stats.Kind == FacilityKind.Mine
                ? MaterialFormat.FormatOutput(MaterialKind.Iron, stats.MaterialOutput)
                : FacilityOutputFormat.FormatWithMaterial(stats, baseOutput, stats.MaterialOutput);
            return $"{outputLine}\n{FormatBonusRule(stats)}\n{costLine}";
        }

        private static string FormatBonusRule(FacilityStats stats)
        {
            return stats.Kind switch
            {
                FacilityKind.Farm => $"이웃한 농장마다 효과 +{FormatPercent(stats.AdjacencyBonus)}%\n{TerrainFormat.FormatFacilityRule(stats)}",
                FacilityKind.Temple => $"수도 옆이면 효과 {EconomyNumberFormat.FormatRateTrimmed(stats.AdjacencyBonus)}배",
                FacilityKind.Market => $"이웃한 개발된 자원마다 +{FormatPercent(stats.AdjacencyBonus)}%p",
                FacilityKind.Mine => $"이웃한 자원 수입 +{FormatPercent(stats.Effect)}%\n{TerrainFormat.FormatFacilityRule(stats)}",
                _ => string.Empty,
            };
        }

        private static string FormatPercent(double ratio)
        {
            return EconomyNumberFormat.FormatRateTrimmed(ratio * PercentScale);
        }
    }
}
