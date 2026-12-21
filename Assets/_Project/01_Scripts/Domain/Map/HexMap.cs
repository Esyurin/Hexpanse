using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 지도 반지름과 좌표별 타일 등급. 사전에는 지도 안 좌표만 들어 있다.
    /// </summary>
    public sealed class HexMap
    {
        private readonly Dictionary<HexCoord, ResourceTier> _tiles;

        public HexMap(int seed, MapConfig config)
        {
            Radius = config.StartRadius;
            _tiles = new Dictionary<HexCoord, ResourceTier>(3 * Radius * (Radius + 1) + 1);
            for (int ring = 0; ring <= Radius; ring++)
            {
                foreach (HexTile tile in TileGenerator.GenerateRing(seed, config, ring))
                {
                    _tiles.Add(tile.Coord, tile.Tier);
                }
            }
        }

        public int Radius { get; }
        public int TileCount => _tiles.Count;

        public bool Contains(HexCoord coord)
        {
            return _tiles.ContainsKey(coord);
        }

        public bool TryGetTile(HexCoord coord, out ResourceTier tier)
        {
            return _tiles.TryGetValue(coord, out tier);
        }
    }
}
