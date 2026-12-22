using Hexpanse.Domain.Development;
using Hexpanse.Domain.Map;

namespace Hexpanse.Tests.EditMode.Development
{
    /// <summary>
    /// 확정된 개발 단계 표(ResourceDevelopment Spec 5.1)와, 좌표만으로 등급을 알 수 있는 지도.
    /// </summary>
    internal static class TestDevelopmentConfigs
    {
        public static ResourceLevel[] DefaultLevels()
        {
            return new[]
            {
                new ResourceLevel(ResourceTier.Tier1, 1, 80d, 1d),
                new ResourceLevel(ResourceTier.Tier1, 2, 320d, 3d),
                new ResourceLevel(ResourceTier.Tier1, 3, 1280d, 9d),
                new ResourceLevel(ResourceTier.Tier2, 1, 320d, 4d),
                new ResourceLevel(ResourceTier.Tier2, 2, 1280d, 12d),
                new ResourceLevel(ResourceTier.Tier2, 3, 5120d, 36d),
                new ResourceLevel(ResourceTier.Tier3, 1, 1200d, 15d),
                new ResourceLevel(ResourceTier.Tier3, 2, 4800d, 45d),
                new ResourceLevel(ResourceTier.Tier3, 3, 19200d, 135d),
            };
        }

        public static DevelopmentConfig Default()
        {
            return new DevelopmentConfig(DefaultLevels());
        }

        // 링 1은 모두 tier1, 링 2는 tier2, 링 3부터는 tier3이다.
        public static MapConfig TierByRing()
        {
            return new MapConfig(4, new[]
            {
                new ResourceSpawnRule(1, 1, ResourceTier.Tier1, 1d, 0),
                new ResourceSpawnRule(2, 2, ResourceTier.Tier2, 1d, 0),
                new ResourceSpawnRule(3, null, ResourceTier.Tier3, 1d, 0),
            });
        }
    }
}
