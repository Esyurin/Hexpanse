using System;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 영향력으로 빈 타일을 점령하는 데 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class InfluenceConfig
    {
        /// <param name="claimSeconds">받는 영향력이 6일 때 영향도가 0%에서 100%가 되는 시간.</param>
        /// <param name="growthBase">받는 영향력이 1 줄 때마다 시간이 늘어나는 배수.</param>
        /// <param name="tileInfluence">점령한 타일 하나의 영향력.</param>
        public InfluenceConfig(double claimSeconds, double growthBase, double tileInfluence)
        {
            Validate(claimSeconds > 0d, claimSeconds, nameof(claimSeconds), "점령 시간은 0보다 큰");
            Validate(growthBase >= 1d, growthBase, nameof(growthBase), "영향력 증가 배수는 1 이상인");
            Validate(tileInfluence > 0d, tileInfluence, nameof(tileInfluence), "타일의 영향력은 0보다 큰");

            ClaimSeconds = claimSeconds;
            GrowthBase = growthBase;
            TileInfluence = tileInfluence;
        }

        public double ClaimSeconds { get; }
        public double GrowthBase { get; }
        public double TileInfluence { get; }

        /// <summary>받는 영향력이 그대로일 때 영향도가 0%에서 100%가 되는 시간.</summary>
        public double GetClaimSeconds(double receivedInfluence)
        {
            return ClaimSeconds * Math.Pow(GrowthBase, HexCoord.DirectionCount - receivedInfluence);
        }

        // NaN은 모든 비교가 거짓이라 범위 검사에서 함께 걸러진다.
        private static void Validate(bool isInRange, double value, string paramName, string rule)
        {
            if (!isInRange || double.IsInfinity(value))
            {
                throw new ArgumentException($"{rule} 유한한 수여야 한다: {value}", paramName);
            }
        }
    }
}
