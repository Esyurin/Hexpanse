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

        /// <summary>시설의 효과와 만드는 자원을 한 줄씩 쓴다. 자원만 만드는 시설은 한 줄이다.</summary>
        public static string FormatWithMaterial(FacilityStats stats, double output, double materialOutput)
        {
            string effectLine = stats.EffectKind == FacilityEffectKind.Automation ? FormatAutomation(stats.Kind) : Format(stats.EffectKind, output);
            if (stats.Material is not MaterialKind material)
            {
                return effectLine;
            }

            string materialLine = MaterialFormat.FormatOutput(material, materialOutput);
            return effectLine.Length == 0 ? materialLine : $"{effectLine}\n{materialLine}";
        }

        public static string Format(FacilityEffectKind effectKind, double output)
        {
            return effectKind switch
            {
                FacilityEffectKind.Population => $"인구 +{EconomyNumberFormat.FormatRateTrimmed(output)}/초",
                FacilityEffectKind.Click => $"클릭 +{EconomyNumberFormat.FormatRateTrimmed(output)}",
                FacilityEffectKind.IncomeRate => $"수입 +{EconomyNumberFormat.FormatRateTrimmed(output * PercentScale)}%",
                FacilityEffectKind.ResourceIncome => $"자원 +{EconomyNumberFormat.FormatRateTrimmed(output)}/초",
                FacilityEffectKind.Influence => $"영향력 +{EconomyNumberFormat.FormatRateTrimmed(output)}",
                _ => string.Empty,
            };
        }

        private static string FormatAutomation(FacilityKind kind)
        {
            return kind switch
            {
                FacilityKind.Outpost => "자동 확장 사용 가능",
                FacilityKind.SurveyOffice => "자동 배치 사용 가능",
                FacilityKind.Workshop => "자동 자원 강화 사용 가능",
                FacilityKind.ConstructionOffice => "자동 시설 건설 사용 가능",
                _ => string.Empty,
            };
        }
    }
}
