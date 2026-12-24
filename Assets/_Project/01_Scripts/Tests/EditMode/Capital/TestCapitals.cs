using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Economy;

namespace Hexpanse.Tests.EditMode.Capital
{
    internal static class TestCapitals
    {
        private static CapitalConfig CreateConfig(double populationBonus)
        {
            return new CapitalConfig(150d, 2.5d, populationBonus, new[]
            {
                new CapitalMaterialCost(MaterialKind.Wheat, 2, 20d, 1.5d),
                new CapitalMaterialCost(MaterialKind.Wood, 3, 20d, 1.5d),
                new CapitalMaterialCost(MaterialKind.Stone, 4, 30d, 1.5d),
                new CapitalMaterialCost(MaterialKind.Iron, 5, 30d, 1.5d),
                new CapitalMaterialCost(MaterialKind.Fish, 6, 60d, 1.5d),
                new CapitalMaterialCost(MaterialKind.Leather, 7, 90d, 1.5d),
                new CapitalMaterialCost(MaterialKind.Tools, 8, 120d, 1.5d),
                new CapitalMaterialCost(MaterialKind.Knowledge, 9, 60d, 1.5d),
            });
        }

        /// <summary>확정된 수도 수치.</summary>
        public static CapitalConfig DefaultConfig()
        {
            return CreateConfig(0.1d);
        }

        /// <summary>모든 시설이 해금됐지만 인구 배율은 없는 수도. 수도와 상관없는 규칙을 시험할 때 쓴다.</summary>
        public static NationCapital CreateFullyUnlocked(NationEconomy economy)
        {
            return new NationCapital(economy, CreateConfig(0d), 11);
        }
    }
}
