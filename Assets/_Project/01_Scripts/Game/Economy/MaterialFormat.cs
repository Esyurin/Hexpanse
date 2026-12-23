using Hexpanse.Domain.Economy;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 밀과 철의 화면 표기. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class MaterialFormat
    {
        public static string GetName(MaterialKind kind)
        {
            return kind switch
            {
                MaterialKind.Wheat => "밀",
                MaterialKind.Iron => "철",
                _ => string.Empty,
            };
        }

        public static string FormatOutput(MaterialKind kind, double outputPerSecond)
        {
            return $"{GetName(kind)} +{EconomyNumberFormat.FormatRateTrimmed(outputPerSecond)}/초";
        }

        /// <summary>돈과 함께 자원도 쓰면 뒤에 붙여 쓴다.</summary>
        public static string FormatCost(double money, MaterialKind kind, double amount)
        {
            string moneyCost = EconomyNumberFormat.FormatAmountCeiling(money);
            return amount > 0d ? $"{moneyCost}, {FormatAmount(kind, amount)}" : moneyCost;
        }

        /// <summary>필요한 양의 표기. 모자란데도 충분해 보이지 않게 올린다.</summary>
        public static string FormatAmount(MaterialKind kind, double amount)
        {
            return $"{GetName(kind)} {EconomyNumberFormat.FormatAmountCeiling(amount)}";
        }
    }
}
