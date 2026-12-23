using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Capital;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Capital
{
    public sealed class CapitalTooltipFormatTests
    {
        [TestCase("클릭과 농장 인구 +10%\n비용 5.8K")]
        [TestCase("클릭과 농장 인구 +10%\n신전 해금\n비용 5.8K", FacilityKind.Temple)]
        [TestCase("클릭과 농장 인구 +10%\n시장, 광산 해금\n비용 5.8K", FacilityKind.Market, FacilityKind.Mine)]
        public void Format_ShowsBonusUnlockAndCost(string expected, params FacilityKind[] unlockedKinds)
        {
            Assert.That(CapitalTooltipFormat.Format(0.1d, unlockedKinds, 5859.375d, 0d), Is.EqualTo(expected));
        }

        [Test]
        public void Format_WithIronCost_ShowsItAfterMoney()
        {
            Assert.That(CapitalTooltipFormat.Format(0.1d, new FacilityKind[0], 2343.75d, 30d), Is.EqualTo("클릭과 농장 인구 +10%\n비용 2.3K, 철 30"));
        }
    }
}
