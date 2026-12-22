using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Facilities
{
    /// <summary>
    /// 놓인 시설 하나의 기록. 저장된 값이 규칙에 맞는지는 NationFacilities가 판정한다.
    /// </summary>
    public readonly struct PlacedFacility
    {
        public PlacedFacility(HexCoord coord, FacilityKind kind)
        {
            Coord = coord;
            Kind = kind;
        }

        public HexCoord Coord { get; }
        public FacilityKind Kind { get; }
    }
}
