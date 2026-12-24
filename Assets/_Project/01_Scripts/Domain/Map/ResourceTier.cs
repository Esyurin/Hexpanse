namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 타일 종류. None은 빈 땅이고, 값은 서버 resource_spawns.tier 정수와 같다.
    /// </summary>
    public enum ResourceTier
    {
        None = 0,
        Tier1 = 1,
        Tier2 = 2,
        Tier3 = 3,
    }
}
