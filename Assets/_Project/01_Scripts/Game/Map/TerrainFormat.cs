using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Game.Economy;
using Hexpanse.Game.Facilities;

namespace Hexpanse.Game.Map
{
    /// <summary>
    /// 지형의 이름과 보너스 설명. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class TerrainFormat
    {
        private const double PercentScale = 100d;

        public static string GetName(TerrainKind terrain)
        {
            return terrain switch
            {
                TerrainKind.Mountain => "산",
                TerrainKind.River => "강",
                _ => string.Empty,
            };
        }

        /// <summary>시설을 고를 때 어울리는 지형을 알려 주는 줄. 어울리는 지형이 없으면 빈 글자다.</summary>
        public static string FormatFacilityRule(FacilityStats stats)
        {
            return stats.FavoredTerrain is TerrainKind terrain ? $"{GetName(terrain)} 위면 효과 +{FormatPercent(stats)}%" : string.Empty;
        }

        /// <summary>지형을 볼 때 어울리는 시설 하나를 알려 주는 줄.</summary>
        public static string FormatTerrainRule(FacilityStats stats)
        {
            return $"{FacilityNames.GetName(stats.Kind)} 효과 +{FormatPercent(stats)}%";
        }

        private static string FormatPercent(FacilityStats stats)
        {
            return EconomyNumberFormat.FormatRateTrimmed(stats.TerrainBonus * PercentScale);
        }
    }
}
