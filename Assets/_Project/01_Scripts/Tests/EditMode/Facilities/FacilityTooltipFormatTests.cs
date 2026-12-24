using System;
using System.Linq;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    public sealed class FacilityTooltipFormatTests
    {
        private static FacilityStats GetStats(FacilityKind kind)
        {
            return TestFacilityConfigs.DefaultStats().Single(stats => stats.Kind == kind);
        }

        [TestCase(FacilityKind.Farm, 1.25d, 1.25d, "인구 +1.25/초\n밀 +1.25/초\n이웃한 농장마다 효과 +25%\n강 위면 효과 +50%")]
        [TestCase(FacilityKind.Temple, 2d, 0d, "클릭 +2\n수도 옆이면 효과 2배")]
        [TestCase(FacilityKind.Market, 0.3d, 0d, "수입 +30%\n이웃한 개발된 자원마다 +5%p")]
        [TestCase(FacilityKind.Mine, 1.5d, 1d, "자원 +1.5/초\n철 +1/초\n이웃한 자원 수입 +50%\n산 위면 효과 +100%")]
        [TestCase(FacilityKind.Lumberyard, 0d, 1.25d, "목재 +1.25/초\n이웃한 나무마다 효과 +25%")]
        [TestCase(FacilityKind.Quarry, 0d, 2d, "석재 +2/초\n산 위면 효과 +100%")]
        [TestCase(FacilityKind.Fishery, 7.5d, 1.5d, "인구 +7.5/초\n생선 +1.5/초\n강 위면 효과 +50%")]
        [TestCase(FacilityKind.Ranch, 3d, 1d, "인구 +3/초\n가죽 +1/초\n이웃한 농장마다 효과 +25%")]
        [TestCase(FacilityKind.Smithy, 0.05d, 1d, "수입 +5%\n도구 +1/초\n이웃한 광산마다 효과 +25%")]
        [TestCase(FacilityKind.Library, 5d, 1d, "인구 +5/초\n지식 +1/초\n이웃한 신전마다 효과 +25%")]
        [TestCase(FacilityKind.Fortress, 2d, 0d, "영향력 +2\n1칸 안의 내 타일에 적용\n한 개만 건설 가능")]
        [TestCase(FacilityKind.Pyramid, 0.5d, 0d, "영향력 +0.5\n모든 내 타일에 적용\n한 개만 건설 가능")]
        [TestCase(FacilityKind.Sphinx, 1d, 0d, "영향력 +1\n2칸 안의 내 타일에 적용\n한 개만 건설 가능")]
        [TestCase(FacilityKind.Outpost, 0d, 0d, "자동 확장 사용 가능\n한 개만 건설 가능")]
        [TestCase(FacilityKind.SurveyOffice, 0d, 0d, "자동 배치 사용 가능\n한 개만 건설 가능")]
        [TestCase(FacilityKind.Workshop, 0d, 0d, "자동 자원 강화 사용 가능\n한 개만 건설 가능")]
        [TestCase(FacilityKind.ConstructionOffice, 0d, 0d, "자동 시설 건설 사용 가능\n한 개만 건설 가능")]
        public void FormatPlaced_ShowsCurrentOutputAndNeighborRule(FacilityKind kind, double output, double materialOutput, string expected)
        {
            Assert.That(FacilityTooltipFormat.FormatPlaced(GetStats(kind), output, materialOutput), Is.EqualTo(expected));
        }

        [TestCase(FacilityKind.Farm, 150d, "인구 +1/초\n밀 +1/초\n이웃한 농장마다 효과 +25%\n강 위면 효과 +50%\n비용 150")]
        [TestCase(FacilityKind.Temple, 200d, "클릭 +1\n수도 옆이면 효과 2배\n비용 200, 목재 30")]
        [TestCase(FacilityKind.Market, 1350d, "수입 +25%\n이웃한 개발된 자원마다 +5%p\n비용 1.3K, 목재 40, 석재 20")]
        [TestCase(FacilityKind.Mine, 600d, "철 +1/초\n이웃한 자원 수입 +50%\n산 위면 효과 +100%\n비용 600, 석재 60")]
        [TestCase(FacilityKind.Quarry, 300d, "석재 +1/초\n산 위면 효과 +100%\n비용 300, 밀 30, 목재 30")]
        public void FormatPurchase_ShowsBaseEffectNeighborRuleAndCost(FacilityKind kind, double cost, string expected)
        {
            FacilityStats stats = GetStats(kind);

            Assert.That(FacilityTooltipFormat.FormatPurchase(stats, stats.Effect, cost, stats.BaseMaterialCosts), Is.EqualTo(expected));
        }

        [Test]
        public void FormatPurchase_FollowsConfiguredStats()
        {
            var stats = new FacilityStats(FacilityKind.Temple, 200d, 1.5d, 3d, 2.5d, 2, Array.Empty<MaterialAmount>(), 0d, 0d);

            Assert.That(FacilityTooltipFormat.FormatPurchase(stats, 3d, 200d, Array.Empty<MaterialAmount>()), Is.EqualTo("클릭 +3\n수도 옆이면 효과 2.5배\n비용 200"));
        }

        // 수도 레벨이 올라 기본 효과가 커지면 그 값을 보여 준다.
        [Test]
        public void FormatPurchase_ShowsGivenBaseOutput()
        {
            Assert.That(FacilityTooltipFormat.FormatPurchase(GetStats(FacilityKind.Farm), 1.1d, 100d, Array.Empty<MaterialAmount>()), Is.EqualTo("인구 +1.1/초\n밀 +1/초\n이웃한 농장마다 효과 +25%\n강 위면 효과 +50%\n비용 100"));
        }
    }
}
