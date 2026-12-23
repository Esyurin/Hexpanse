using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Festivals;

namespace Hexpanse.Tests.EditMode.Festivals
{
    internal static class TestFestivals
    {
        /// <summary>확정된 축제 수치.</summary>
        public static FestivalConfig DefaultConfig()
        {
            return new FestivalConfig(6, 300d, 0.5d, DefaultCosts(), 1.5d);
        }

        public static MaterialAmount[] DefaultCosts()
        {
            return new[]
            {
                new MaterialAmount(MaterialKind.Wheat, 1000d),
                new MaterialAmount(MaterialKind.Fish, 600d),
                new MaterialAmount(MaterialKind.Leather, 300d),
            };
        }
    }
}
