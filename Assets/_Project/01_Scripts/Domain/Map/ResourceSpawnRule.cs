using System;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 링 구간별 자원 등장 규칙 하나 (서버 resource_spawns 한 행).
    /// </summary>
    public sealed class ResourceSpawnRule
    {
        public ResourceSpawnRule(int minRing, int? maxRing, ResourceTier tier, double chance, int guaranteed)
        {
            if (minRing < 1)
            {
                throw new ArgumentException($"최소 링은 1 이상이어야 한다: {minRing}", nameof(minRing));
            }

            if (maxRing.HasValue && maxRing.Value < minRing)
            {
                throw new ArgumentException($"최대 링({maxRing.Value})이 최소 링({minRing})보다 작다", nameof(maxRing));
            }

            if (tier == ResourceTier.None || !Enum.IsDefined(typeof(ResourceTier), tier))
            {
                throw new ArgumentException($"자원 등급이 올바르지 않다: {tier}", nameof(tier));
            }

            if (!(chance >= 0d && chance <= 1d))
            {
                throw new ArgumentException($"등장 확률은 0 이상 1 이하여야 한다: {chance}", nameof(chance));
            }

            if (guaranteed < 0)
            {
                throw new ArgumentException($"보장 개수는 0 이상이어야 한다: {guaranteed}", nameof(guaranteed));
            }

            MinRing = minRing;
            MaxRing = maxRing;
            Tier = tier;
            Chance = chance;
            Guaranteed = guaranteed;
        }

        public int MinRing { get; }
        public int? MaxRing { get; }
        public ResourceTier Tier { get; }
        public double Chance { get; }
        public int Guaranteed { get; }

        public bool AppliesTo(int ring)
        {
            return ring >= MinRing && (!MaxRing.HasValue || ring <= MaxRing.Value);
        }
    }
}
