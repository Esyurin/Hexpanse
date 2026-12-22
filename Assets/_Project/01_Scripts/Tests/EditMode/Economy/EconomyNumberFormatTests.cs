using System.Globalization;
using Hexpanse.Game.Economy;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Economy
{
    public class EconomyNumberFormatTests
    {
        // VS-002 S-07 / FR-008
        [TestCase(0d, "0")]
        [TestCase(0.9d, "0")]
        [TestCase(999d, "999")]
        public void FormatAmount_TruncatesToInteger(double value, string expected)
        {
            Assert.That(EconomyNumberFormat.FormatAmount(value), Is.EqualTo(expected));
        }

        // VS-002 S-07 / FR-008
        [TestCase(0d, "0.00")]
        [TestCase(0.02d, "0.02")]
        [TestCase(0.2d, "0.20")]
        [TestCase(29 * 0.02d, "0.58")]
        [TestCase(0.029d, "0.02")]
        public void FormatRate_TruncatesToTwoDecimals(double value, string expected)
        {
            Assert.That(EconomyNumberFormat.FormatRate(value), Is.EqualTo(expected));
        }

        // VS-002 S-08 / Spec 5.4
        [Test]
        public void FormatRate_UsesDotRegardlessOfCulture()
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            try
            {
                Assert.That(EconomyNumberFormat.FormatRate(0.58d), Is.EqualTo("0.58"));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }
    }
}
