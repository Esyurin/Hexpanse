using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Economy;

namespace Hexpanse.Game.Facilities
{
    /// <summary>
    /// 시설 하나의 효과 표기 (Facility Spec 5.5). 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class FacilityOutputFormat
    {
        private const double PercentScale = 100d;

        /// <summary>시설의 효과와, 밀이나 철을 만들면 그 생산량을 다음 줄에 쓴다.</summary>
        public static string FormatWithMaterial(FacilityStats stats, double output, double materialOutput)
        {
            string effectLine = Format(stats.Kind, output);
            return stats.Material is MaterialKind material ? $"{effectLine}\n{MaterialFormat.FormatOutput(material, materialOutput)}" : effectLine;
        }

        public static string Format(FacilityKind kind, double output)
        {
            return kind switch
            {
                FacilityKind.Farm => $"인구 +{EconomyNumberFormat.FormatRateTrimmed(output)}/초",
                FacilityKind.Temple => $"클릭 +{EconomyNumberFormat.FormatRateTrimmed(output)}",
                FacilityKind.Market => $"수입 +{EconomyNumberFormat.FormatRateTrimmed(output * PercentScale)}%",
                FacilityKind.Mine => $"자원 +{EconomyNumberFormat.FormatRateTrimmed(output)}/초",
                _ => string.Empty,
            };
        }
    }
}
