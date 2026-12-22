using System;
using System.Globalization;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 인구, 돈, 초당 수입의 화면 표기. 1,000 이상은 단위를 붙인다.
    /// 실제보다 많아 보이지 않게 표시하지 않는 자리는 버린다 (Spec 5.4). 남은 양만 정수로 올린다 (Expansion Spec 5.4).
    /// </summary>
    public static class EconomyNumberFormat
    {
        private const int AmountDecimals = 0;
        private const int RateDecimals = 2;
        private const int UnitDecimals = 1;
        private const int NoiseDecimals = 9;
        private const double UnitStep = 1000d;
        private const int LetterCount = 26;

        // 이 단위 다음은 aa, ab, …, az, ba 순서로 계산해 만든다.
        private static readonly string[] s_shortUnits = { "", "K", "M", "B", "T" };

        public static string FormatAmount(double value)
        {
            return Format(value, AmountDecimals);
        }

        /// <summary>남은 양의 표기. 조금이라도 남았으면 0으로 보이지 않게 정수로 올린다.</summary>
        public static string FormatAmountCeiling(double value)
        {
            return FormatAmount(Math.Ceiling(value));
        }

        public static string FormatRate(double value)
        {
            return Format(value, RateDecimals);
        }

        /// <summary>소수점 두 자리까지 쓰고 뒤의 0을 뺀 표기 (Facility Spec 5.5).</summary>
        public static string FormatRateTrimmed(double value)
        {
            // 단위가 붙으면 글자로 끝나 아무것도 빠지지 않는다.
            return FormatRate(value).TrimEnd('0').TrimEnd('.');
        }

        private static string Format(double value, int smallDecimals)
        {
            int unitIndex = 0;
            while (value >= UnitStep)
            {
                value /= UnitStep;
                unitIndex++;
            }

            // 이진 오차를 없앤다. 그대로 버리면 0.58이 0.57로, 큰 단위의 1.2가 1.1로 보일 수 있다.
            decimal scaled = decimal.Round((decimal)value, NoiseDecimals);
            if (scaled >= (decimal)UnitStep)
            {
                // 1000.0K 대신 1.0M으로 표기한다.
                scaled /= (decimal)UnitStep;
                unitIndex++;
            }

            if (unitIndex == 0)
            {
                return FormatTruncated(scaled, smallDecimals);
            }

            return FormatTruncated(scaled, UnitDecimals) + GetUnit(unitIndex);
        }

        private static string FormatTruncated(decimal value, int decimals)
        {
            decimal scale = 1m;
            for (int i = 0; i < decimals; i++)
            {
                scale *= 10m;
            }

            decimal truncated = decimal.Truncate(value * scale) / scale;
            return truncated.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }

        // double의 최댓값도 dt에서 끝나므로 두 글자를 넘지 않는다.
        private static string GetUnit(int unitIndex)
        {
            if (unitIndex < s_shortUnits.Length)
            {
                return s_shortUnits[unitIndex];
            }

            int letterIndex = unitIndex - s_shortUnits.Length;
            char first = (char)('a' + (letterIndex / LetterCount));
            char second = (char)('a' + (letterIndex % LetterCount));
            return new string(new[] { first, second });
        }
    }
}
