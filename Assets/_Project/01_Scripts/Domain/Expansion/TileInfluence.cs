using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 타일 하나에 쌓인 영향도. 1이 되면 주인이 바뀐다.
    /// </summary>
    public readonly struct TileInfluence
    {
        public TileInfluence(HexCoord coord, double progress)
        {
            Coord = coord;
            Progress = progress;
        }

        public HexCoord Coord { get; }
        public double Progress { get; }
    }
}
