using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 타일 하나에 쌓인 영향도. 1이 되면 주인이 바뀐다. 지켜 낸 내 타일이면 고정이 풀릴 때까지 남은 시간도 담는다.
    /// </summary>
    public readonly struct TileInfluence
    {
        public TileInfluence(HexCoord coord, double progress, double holdSeconds = 0d)
        {
            Coord = coord;
            Progress = progress;
            HoldSeconds = holdSeconds;
        }

        public HexCoord Coord { get; }
        public double Progress { get; }

        /// <summary>빼앗기지 않는 시간이 남아 있으면 0보다 크다.</summary>
        public double HoldSeconds { get; }
    }
}
