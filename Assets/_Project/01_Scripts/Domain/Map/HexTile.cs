namespace Hexpanse.Domain.Map
{
    public readonly struct HexTile
    {
        public HexTile(HexCoord coord, ResourceTier tier)
        {
            Coord = coord;
            Tier = tier;
        }

        public HexCoord Coord { get; }
        public ResourceTier Tier { get; }
    }
}
