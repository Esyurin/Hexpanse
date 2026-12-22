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
