using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 지도 반지름과 좌표별 타일 등급. 사전에는 지도 안 좌표만 들어 있다.
    /// </summary>
    public sealed class HexMap
    {
        private readonly Dictionary<HexCoord, ResourceTier> _tiles;

        // 링 추가 때 새 링을 생성하는 입력. 생성 후 바뀌지 않는다.
        private readonly int _seed;
        private readonly MapConfig _config;

        public HexMap(int seed, MapConfig config)
        {
            _seed = seed;
            _config = config;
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

        public int Radius { get; private set; }
        public int TileCount => _tiles.Count;

        public bool Contains(HexCoord coord)
        {
            return _tiles.ContainsKey(coord);
        }

        public bool TryGetTile(HexCoord coord, out ResourceTier tier)
        {
            return _tiles.TryGetValue(coord, out tier);
        }

        // 바깥 링 하나만 생성해 덧붙인다. 기존 타일은 바꾸지 않는다 (FR-014).
        // 새 링 좌표를 링 순회 순서로 돌려준다.
        public IReadOnlyList<HexCoord> AddRing()
        {
            Radius++;
            IReadOnlyList<HexTile> ring = TileGenerator.GenerateRing(_seed, _config, Radius);
            var coords = new List<HexCoord>(ring.Count);
            foreach (HexTile tile in ring)
            {
                _tiles.Add(tile.Coord, tile.Tier);
                coords.Add(tile.Coord);
            }

            return coords;
        }
    }
}
