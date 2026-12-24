using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    public sealed class FacilityOutputFormatTests
    {
        // VS-005 S-03 / AC-011
        [TestCase(FacilityEffectKind.Population, 1.25d, "인구 +1.25/초")]
        [TestCase(FacilityEffectKind.Population, 1d, "인구 +1/초")]
        [TestCase(FacilityEffectKind.Population, 100d, "인구 +100/초")]
        [TestCase(FacilityEffectKind.Click, 2d, "클릭 +2")]
        [TestCase(FacilityEffectKind.IncomeRate, 0.25d + 0.05d, "수입 +30%")]
        [TestCase(FacilityEffectKind.IncomeRate, 0.25d, "수입 +25%")]
        [TestCase(FacilityEffectKind.None, 0d, "")]
        [TestCase(FacilityEffectKind.ResourceIncome, 1.5d, "자원 +1.5/초")]
        [TestCase(FacilityEffectKind.ResourceIncome, 0d, "자원 +0/초")]
        [TestCase(FacilityEffectKind.ResourceIncome, 1000d, "자원 +1.0K/초")]
        [TestCase(FacilityEffectKind.ResourceIncome, 1234d, "자원 +1.2K/초")]
        public void Format_ShowsOutputByEffectKind(FacilityEffectKind effectKind, double output, string expected)
        {
            Assert.That(FacilityOutputFormat.Format(effectKind, output), Is.EqualTo(expected));
        }
    }
}
