using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Economy;

namespace Hexpanse.Game.Economy
{
    /// <summary>
    /// 자원의 화면 표기. 글자를 바꾸면 정적 폰트 에셋에도 추가해야 한다 (Economy ADR-003).
    /// </summary>
    public static class MaterialFormat
    {
        private const int CostsPerLine = 4;

        public static string GetName(MaterialKind kind)
        {
            return kind switch
            {
                MaterialKind.Wheat => "밀",
                MaterialKind.Iron => "철",
                MaterialKind.Wood => "목재",
                MaterialKind.Stone => "석재",
                MaterialKind.Fish => "생선",
                MaterialKind.Leather => "가죽",
                MaterialKind.Tools => "도구",
                MaterialKind.Knowledge => "지식",
                _ => string.Empty,
            };
        }

        public static string FormatOutput(MaterialKind kind, double outputPerSecond)
        {
            return $"{GetName(kind)} +{EconomyNumberFormat.FormatRateTrimmed(outputPerSecond)}/초";
        }

        /// <summary>돈과 함께 자원도 쓰면 뒤에 붙여 쓴다. 길어지면 줄을 나눈다.</summary>
        public static string FormatCost(double money, IReadOnlyList<MaterialAmount> materials)
        {
            IEnumerable<string> lines = materials.Select(material => FormatAmount(material.Kind, material.Amount))
                .Prepend(EconomyNumberFormat.FormatAmountCeiling(money))
                .Select((cost, index) => (Cost: cost, Line: index / CostsPerLine))
                .GroupBy(entry => entry.Line, entry => entry.Cost)
                .Select(costs => string.Join(", ", costs));
            return string.Join(",\n", lines);
        }

        /// <summary>돌려받는 돈과 자원. 실제보다 많아 보이지 않게 내린다.</summary>
        public static string FormatRefund(double money, IReadOnlyList<MaterialAmount> materials)
        {
            return string.Join(", ", materials
                .Select(material => $"{GetName(material.Kind)} {EconomyNumberFormat.FormatAmount(material.Amount)}")
                .Prepend(EconomyNumberFormat.FormatAmount(money)));
        }

        /// <summary>필요한 양의 표기. 모자란데도 충분해 보이지 않게 올린다.</summary>
        public static string FormatAmount(MaterialKind kind, double amount)
        {
            return $"{GetName(kind)} {EconomyNumberFormat.FormatAmountCeiling(amount)}";
        }
    }
}
