using System.Linq;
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
        public void FormatPlaced_ShowsCurrentOutputAndNeighborRule(FacilityKind kind, double output, double materialOutput, string expected)
        {
            Assert.That(FacilityTooltipFormat.FormatPlaced(GetStats(kind), output, materialOutput), Is.EqualTo(expected));
        }

        [TestCase(FacilityKind.Farm, 150d, 0d, "인구 +1/초\n밀 +1/초\n이웃한 농장마다 효과 +25%\n강 위면 효과 +50%\n비용 150")]
        [TestCase(FacilityKind.Temple, 200d, 30d, "클릭 +1\n수도 옆이면 효과 2배\n비용 200, 밀 30")]
        [TestCase(FacilityKind.Market, 1350d, 202.5d, "수입 +25%\n이웃한 개발된 자원마다 +5%p\n비용 1.3K, 밀 203")]
        [TestCase(FacilityKind.Mine, 600d, 90d, "철 +1/초\n이웃한 자원 수입 +50%\n산 위면 효과 +100%\n비용 600, 밀 90")]
        public void FormatPurchase_ShowsBaseEffectNeighborRuleAndCost(FacilityKind kind, double cost, double wheatCost, string expected)
        {
            Assert.That(FacilityTooltipFormat.FormatPurchase(GetStats(kind), GetStats(kind).Effect, cost, wheatCost), Is.EqualTo(expected));
        }

        [Test]
        public void FormatPurchase_FollowsConfiguredStats()
        {
            var stats = new FacilityStats(FacilityKind.Temple, 200d, 1.5d, 3d, 2.5d, 2, 0d, 0d, 0d);

            Assert.That(FacilityTooltipFormat.FormatPurchase(stats, 3d, 200d, 0d), Is.EqualTo("클릭 +3\n수도 옆이면 효과 2.5배\n비용 200"));
        }

        // 수도 레벨이 올라 기본 효과가 커지면 그 값을 보여 준다.
        [Test]
        public void FormatPurchase_ShowsGivenBaseOutput()
        {
            Assert.That(FacilityTooltipFormat.FormatPurchase(GetStats(FacilityKind.Farm), 1.1d, 100d, 0d), Is.EqualTo("인구 +1.1/초\n밀 +1/초\n이웃한 농장마다 효과 +25%\n강 위면 효과 +50%\n비용 100"));
        }
    }
}
