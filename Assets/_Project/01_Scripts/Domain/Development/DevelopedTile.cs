using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Development
{
    /// <summary>
    /// 개발한 타일 하나의 기록. 저장된 값이 규칙에 맞는지는 ResourceDevelopment가 판정한다.
    /// </summary>
    public readonly struct DevelopedTile
    {
        public DevelopedTile(HexCoord coord, int level)
        {
            Coord = coord;
            Level = level;
        }

        public HexCoord Coord { get; }
        public int Level { get; }
    }
}
