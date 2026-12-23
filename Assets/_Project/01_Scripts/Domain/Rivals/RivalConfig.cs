using System;

namespace Hexpanse.Domain.Rivals
{
    /// <summary>
    /// 다른 국가의 자리와 성장 속도를 정하는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class RivalConfig
    {
        /// <param name="count">다른 국가의 수. 0이면 경쟁 없이 진행한다.</param>
        /// <param name="distance">내 수도에서 다른 국가의 수도까지의 거리.</param>
        /// <param name="claimSeconds">국가마다 빈 타일 하나를 얻는 간격.</param>
        /// <param name="maxTiles">스스로 넓히는 타일 수의 상한.</param>
        public RivalConfig(int count, int distance, double claimSeconds, int maxTiles)
        {
            Validate(count >= 0, count, nameof(count), "다른 국가의 수는 0 이상이어야 한다");
            Validate(distance >= 1, distance, nameof(distance), "다른 국가와의 거리는 1 이상이어야 한다");
            Validate(claimSeconds > 0d && !double.IsInfinity(claimSeconds), claimSeconds, nameof(claimSeconds), "타일을 얻는 간격은 0보다 큰 유한한 수여야 한다");
            Validate(maxTiles >= 1, maxTiles, nameof(maxTiles), "타일 수의 상한은 1 이상이어야 한다");

            Count = count;
            Distance = distance;
            ClaimSeconds = claimSeconds;
            MaxTiles = maxTiles;
        }

        public int Count { get; }
        public int Distance { get; }
        public double ClaimSeconds { get; }
        public int MaxTiles { get; }

        private static void Validate(bool isValid, double value, string paramName, string rule)
        {
            if (!isValid)
            {
                throw new ArgumentException($"{rule}: {value}", paramName);
            }
        }
    }
}
