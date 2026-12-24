using System;

namespace Hexpanse.Domain.Events
{
    /// <summary>
    /// 반란과 반란군에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class RebellionConfig
    {
        public RebellionConfig(double chance, int minimumTiles, double expandSeconds)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다.
            bool isChanceValid = chance >= 0d && chance <= 1d;
            if (!isChanceValid)
            {
                throw new ArgumentException($"반란의 확률은 0~1이어야 한다: {chance}", nameof(chance));
            }

            if (minimumTiles < 1)
            {
                throw new ArgumentException($"반란이 일어나는 타일 수는 1 이상이어야 한다: {minimumTiles}", nameof(minimumTiles));
            }

            bool isExpandSecondsValid = expandSeconds > 0d && !double.IsInfinity(expandSeconds);
            if (!isExpandSecondsValid)
            {
                throw new ArgumentException($"반란군이 넓어지는 간격은 0보다 큰 유한한 수여야 한다: {expandSeconds}", nameof(expandSeconds));
            }

            Chance = chance;
            MinimumTiles = minimumTiles;
            ExpandSeconds = expandSeconds;
        }

        /// <summary>사건이 반란일 확률.</summary>
        public double Chance { get; }

        /// <summary>반란이 일어나기 시작하는 내 타일 수. 작은 영토는 한 타일도 크므로 봐준다.</summary>
        public int MinimumTiles { get; }

        /// <summary>반란군이 타일 하나를 얻는 간격.</summary>
        public double ExpandSeconds { get; }
    }
}
