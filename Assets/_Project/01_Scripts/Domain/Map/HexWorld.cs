using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 지도와 영토를 묶는 집합체. 외부 계층은 이 타입만 사용한다 (ADR-002).
    /// </summary>
    public sealed class HexWorld
    {
        private readonly HexMap _map;
        private readonly Territory _territory;

        private HexWorld(int seed, HexMap map, Territory territory)
        {
            Seed = seed;
            _map = map;
            _territory = territory;
        }

        public int Seed { get; }
        public int Radius => _map.Radius;
        public int TileCount => _map.TileCount;
        public IReadOnlyCollection<HexCoord> OwnedTiles => _territory.Owned;

        public static HexWorld CreateNew(int seed, MapConfig config)
        {
            var map = new HexMap(seed, config);
            var territory = new Territory(HexCoord.Zero);
            return new HexWorld(seed, map, territory);
        }

        public bool TryGetTile(HexCoord coord, out ResourceTier tier)
        {
            return _map.TryGetTile(coord, out tier);
        }

        public bool IsOwned(HexCoord coord)
        {
            return _territory.IsOwned(coord);
        }

        public bool IsCapital(HexCoord coord)
        {
            return coord == HexCoord.Zero;
        }
    }
}
