using Hexpanse.Domain.Facilities;
using Hexpanse.Game.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    public sealed class FacilityOutputFormatTests
    {
        // VS-005 S-03 / AC-011
        [TestCase(FacilityKind.Farm, 1.25d, "인구 +1.25/초")]
        [TestCase(FacilityKind.Farm, 1d, "인구 +1/초")]
        [TestCase(FacilityKind.Farm, 100d, "인구 +100/초")]
        [TestCase(FacilityKind.Temple, 2d, "클릭 +2")]
        [TestCase(FacilityKind.Market, 0.25d + 0.05d, "수입 +30%")]
        [TestCase(FacilityKind.Market, 0.25d, "수입 +25%")]
        [TestCase(FacilityKind.Mine, 1.5d, "자원 +1.5/초")]
        [TestCase(FacilityKind.Mine, 0d, "자원 +0/초")]
        [TestCase(FacilityKind.Mine, 1000d, "자원 +1.0K/초")]
        [TestCase(FacilityKind.Mine, 1234d, "자원 +1.2K/초")]
        public void Format_ShowsOutputByKind(FacilityKind kind, double output, string expected)
        {
            Assert.That(FacilityOutputFormat.Format(kind, output), Is.EqualTo(expected));
        }
    }
}
