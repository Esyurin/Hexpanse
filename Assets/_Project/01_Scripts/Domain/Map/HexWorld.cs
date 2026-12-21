using System;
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

        // 영토에 추가한 직후 획득한 좌표로 발행한다 (FR-016, ADR-003).
        public event Action<HexCoord> TileClaimed;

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

        public IReadOnlyCollection<HexCoord> GetExpandableTiles()
        {
            return _territory.GetExpandable(_map);
        }

        // 확장 가능 타일이 아니면 상태를 바꾸지 않고 false를 돌려준다 (EC-001~003, ADR-002).
        public bool TryClaim(HexCoord coord)
        {
            if (!_territory.CanExpandTo(coord, _map))
            {
                return false;
            }

            _territory.Add(coord);
            TileClaimed?.Invoke(coord);
            return true;
        }
    }
}
