using Hexpanse.Domain.Map;

namespace Hexpanse.Tests.EditMode.Map
{
    /// <summary>
    /// 경제·성장 밸런스 설계서의 링별 자원 등장 비율. 서버 연동 전 테스트용 기획 데이터다.
    /// </summary>
    internal static class TestMapConfigs
    {
        public const int DefaultStartRadius = 4;

        public static ResourceSpawnRule[] DefaultRules()
        {
            return new[]
            {
                new ResourceSpawnRule(1, 1, ResourceTier.Tier1, 0.15, 1),
                new ResourceSpawnRule(2, 2, ResourceTier.Tier1, 0.15, 0),
                new ResourceSpawnRule(3, 3, ResourceTier.Tier1, 0.15, 0),
                new ResourceSpawnRule(3, 3, ResourceTier.Tier2, 0.10, 0),
                new ResourceSpawnRule(4, null, ResourceTier.Tier1, 0.14, 0),
                new ResourceSpawnRule(4, null, ResourceTier.Tier2, 0.10, 0),
                new ResourceSpawnRule(4, null, ResourceTier.Tier3, 0.05, 0),
            };
        }

        public static MapConfig Default()
        {
            return WithStartRadius(DefaultStartRadius);
        }

        public static MapConfig WithStartRadius(int startRadius)
        {
            return new MapConfig(startRadius, DefaultRules());
        }
    }
}
