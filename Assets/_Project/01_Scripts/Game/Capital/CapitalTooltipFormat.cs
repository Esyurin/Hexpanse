using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Facilities;

namespace Hexpanse.Game.Capital
{
    /// <summary>
    /// 수도 업그레이드 툴팁의 본문. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class CapitalTooltipFormat
    {
        private const double PercentScale = 100d;

        /// <summary>한 레벨 올렸을 때 늘어나는 인구, 새로 지을 수 있는 시설, 비용.</summary>
        public static string Format(double populationBonus, IEnumerable<FacilityKind> unlockedKinds, double cost, IReadOnlyList<MaterialAmount> materialCosts)
        {
            string bonusLine = $"클릭과 시설 인구 +{EconomyNumberFormat.FormatRateTrimmed(populationBonus * PercentScale)}%";
            string unlockedNames = string.Join(", ", unlockedKinds.Select(FacilityNames.GetName));
            string unlockLine = unlockedNames.Length == 0 ? string.Empty : $"\n{unlockedNames} 해금";
            return $"{bonusLine}{unlockLine}\n비용 {MaterialFormat.FormatCost(cost, materialCosts)}";
        }
    }
}
