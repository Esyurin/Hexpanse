using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 점령되지 않은 타일 하나의 영향도. 1이 되면 점령된다.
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
