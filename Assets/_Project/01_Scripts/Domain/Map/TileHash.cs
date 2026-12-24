namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 플랫폼과 관계없이 같은 값을 내는 결정론적 해시 (ADR-001).
    /// 상수와 처리 순서는 저장된 지도와의 호환을 위해 바꾸지 않는다.
    /// </summary>
    public static class TileHash
    {
        public const uint TileTypeSalt = 1u;
        public const uint GuaranteeSalt = 2u;
        public const uint MountainSalt = 3u;
        public const uint RiverSalt = 4u;
        public const uint RivalSalt = 5u;

        private const ulong GoldenGamma = 0x9E3779B97F4A7C15UL;
        private const ulong MixMultiplier1 = 0xBF58476D1CE4E5B9UL;
        private const ulong MixMultiplier2 = 0x94D049BB133111EBUL;
        private const double UnitScale = 1.0 / (1UL << 53);

        public static ulong Hash(int seed, int x, int y, uint salt)
        {
            unchecked
            {
                ulong hash = Mix(((ulong)salt << 32) | (uint)seed);
                hash = Mix(hash ^ (uint)x);
                hash = Mix(hash ^ (uint)y);
                return hash;
            }
        }

        public static double ToUnit(ulong hash)
        {
            return (hash >> 11) * UnitScale;
        }

        // SplitMix64 한 스텝: 상태 증가 후 finalizer.
        private static ulong Mix(ulong value)
        {
            unchecked
            {
                ulong z = value + GoldenGamma;
                z = (z ^ (z >> 30)) * MixMultiplier1;
                z = (z ^ (z >> 27)) * MixMultiplier2;
                return z ^ (z >> 31);
            }
        }
    }
}
