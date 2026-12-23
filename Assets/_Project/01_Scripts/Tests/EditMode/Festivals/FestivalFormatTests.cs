using Hexpanse.Game.Festivals;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Festivals
{
    public sealed class FestivalFormatTests
    {
        [TestCase(300d, "인구 +50%\n5:00 남음")]
        [TestCase(59.1d, "인구 +50%\n1:00 남음")]
        [TestCase(8.2d, "인구 +50%\n0:09 남음")]
        public void FormatActive_ShowsBonusAndRemainingTime(double remainingSeconds, string expected)
        {
            Assert.That(FestivalFormat.FormatActive(0.5d, remainingSeconds), Is.EqualTo(expected));
        }

        [Test]
        public void FormatTooltip_ShowsEffectAndCosts()
        {
            Assert.That(FestivalFormat.FormatTooltip(0.5d, 300d, TestFestivals.DefaultCosts()),
                Is.EqualTo("5분 동안 클릭과 시설 인구 +50%\n비용 밀 1.0K, 생선 600, 가죽 300"));
        }
    }
}
