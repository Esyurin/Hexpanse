using System.Collections.Generic;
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

        // Expansion VS-002 S-04 / Expansion AC-009
        [TestCase(0d, "0")]
        [TestCase(0.3d, "1")]
        [TestCase(54.6d, "55")]
        [TestCase(55d, "55")]
        [TestCase(999.2d, "1.0K")]
        [TestCase(1234d, "1.2K")]
        public void FormatAmountCeiling_RoundsUpToInteger(double value, string expected)
        {
            Assert.That(EconomyNumberFormat.FormatAmountCeiling(value), Is.EqualTo(expected));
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

        // VS-003 S-02, S-03 / AC-010
        [TestCase(1234d, "1.2K")]
        [TestCase(1999d, "1.9K")]
        [TestCase(999999d, "999.9K")]
        [TestCase(1e15, "1.0aa")]
        [TestCase(1e18, "1.0ab")]
        [TestCase(1e90, "1.0az")]
        [TestCase(1e93, "1.0ba")]
        [TestCase(double.MaxValue, "179.7dt")]
        [TestCase(999.99d, "999")]
        [TestCase(1000d, "1.0K")]
        [TestCase(1e6, "1.0M")]
        [TestCase(999999.9999999999d, "1.0M")]
        public void FormatAmount_AddsUnitFromThousand(double value, string expected)
        {
            Assert.That(EconomyNumberFormat.FormatAmount(value), Is.EqualTo(expected));
        }

        // VS-003 S-04 / FR-008
        [TestCase(999.999d, "999.99")]
        [TestCase(1000d, "1.0K")]
        [TestCase(1234.5d, "1.2K")]
        public void FormatRate_AddsUnitFromThousand(double value, string expected)
        {
            Assert.That(EconomyNumberFormat.FormatRate(value), Is.EqualTo(expected));
        }

        // VS-003 S-05 / AC-010: 모든 단위에서 1.0~999.9가 넣은 그대로 표기된다
        [Test]
        public void FormatAmount_KeepsEveryTenthInEveryUnit()
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            try
            {
                var units = new List<string> { "K", "M", "B", "T" };
                for (char first = 'a'; first <= 'd'; first++)
                {
                    for (char second = 'a'; second <= 'z'; second++)
                    {
                        units.Add($"{first}{second}");
                    }
                }

                for (int unit = 1; unit <= 101; unit++)
                {
                    for (int tenths = 10; tenths < 10000; tenths++)
                    {
                        // 곱셈 오차가 섞이지 않게 문자열에서 가장 가까운 double을 얻는다.
                        double value = double.Parse($"{tenths}e{(3 * unit) - 1}", CultureInfo.InvariantCulture);
                        string expected = $"{tenths / 10}.{tenths % 10}{units[unit - 1]}";
                        string actual = EconomyNumberFormat.FormatAmount(value);
                        if (actual != expected)
                        {
                            Assert.Fail($"{tenths}e{(3 * unit) - 1}: {expected}이어야 하지만 {actual}");
                        }
                    }
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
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
