using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Economy;

namespace Hexpanse.Tests.EditMode.Capital
{
    internal static class TestCapitals
    {
        /// <summary>확정된 수도 수치.</summary>
        public static CapitalConfig DefaultConfig()
        {
            return new CapitalConfig(150d, 2.5d, 0.1d, 5, 30d, 2d);
        }

        /// <summary>모든 시설이 해금됐지만 인구 배율은 없는 수도. 수도와 상관없는 규칙을 시험할 때 쓴다.</summary>
        public static NationCapital CreateFullyUnlocked(NationEconomy economy)
        {
            return new NationCapital(economy, new CapitalConfig(150d, 2.5d, 0d, 5, 30d, 2d), 4);
        }
    }
}
