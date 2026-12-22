using System.Globalization;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 인구, 돈, 초당 수입의 화면 표기. 실제보다 많아 보이지 않게 표시하지 않는 자리는 버린다 (Spec 5.4).
    /// </summary>
    public static class EconomyNumberFormat
    {
        private const int AmountDecimals = 0;
        private const int RateDecimals = 2;

        public static string FormatAmount(double value)
        {
            return FormatTruncated(value, AmountDecimals);
        }

        public static string FormatRate(double value)
        {
            return FormatTruncated(value, RateDecimals);
        }

        private static string FormatTruncated(double value, int decimals)
        {
            // decimal 변환은 유효 숫자 15자리로 반올림해 이진 오차를 없앤다. 그래서 0.58이 0.57로 버려지지 않는다.
            decimal scale = 1m;
            for (int i = 0; i < decimals; i++)
            {
                scale *= 10m;
            }

            decimal truncated = decimal.Truncate((decimal)value * scale) / scale;
            return truncated.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }
    }
}
