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
        private readonly TerrainConfig _terrain;

        private HexWorld(int seed, HexMap map, Territory territory, TerrainConfig terrain)
        {
            Seed = seed;
            _map = map;
            _territory = territory;
            _terrain = terrain;
        }

        // 영토에 추가한 직후 획득한 좌표로 발행한다 (FR-016, ADR-003).
        public event Action<HexCoord> TileClaimed;

        // 링을 추가한 직후 새 반지름과 새 링 좌표(링 순회 순서)로 발행한다 (FR-017, ADR-003).
        public event Action<int, IReadOnlyList<HexCoord>> RingAdded;

        public int Seed { get; }
        public int Radius => _map.Radius;
        public int TileCount => _map.TileCount;
        public IReadOnlyCollection<HexCoord> OwnedTiles => _territory.Owned;

        public static HexWorld CreateNew(int seed, MapConfig config)
        {
            var map = new HexMap(seed, config);
            var territory = new Territory(HexCoord.Zero);
            return new HexWorld(seed, map, territory, config.Terrain);
        }

        // 저장 데이터로 지도와 영토를 다시 만든다. 잘못된 데이터는 ArgumentException으로 거부하고,
        // 이벤트는 발행하지 않는다 (FR-015, Spec 5.4, ADR-002).
        public static HexWorld Restore(int seed, int savedRadius, IEnumerable<HexCoord> owned, MapConfig config)
        {
            if (savedRadius <= 0)
            {
                throw new ArgumentException($"저장 반지름은 1 이상이어야 한다: {savedRadius}", nameof(savedRadius));
            }

            // 중복 좌표는 하나로 취급한다 (EC-007).
            var ownedSet = new HashSet<HexCoord>(owned);
            if (!ownedSet.Contains(HexCoord.Zero))
            {
                throw new ArgumentException("소유 좌표에 수도 (0, 0)이 없다", nameof(owned));
            }

            // 지도 밖 판정은 보정 전 저장 반지름 기준이다 (EC-006).
            int maxDistance = 0;
            foreach (HexCoord coord in ownedSet)
            {
                int distance = coord.DistanceTo(HexCoord.Zero);
                if (distance > savedRadius)
                {
                    throw new ArgumentException($"소유 좌표 {coord}가 저장 반지름 {savedRadius} 밖에 있다", nameof(owned));
                }

                maxDistance = Math.Max(maxDistance, distance);
            }

            // EC-008: 시작 반지름이 커졌거나 영토가 이미 링 확장 조건에 닿았으면 반지름을 늘린다.
            int radius = Math.Max(savedRadius, Math.Max(config.StartRadius, maxDistance + 2));

            // 플레이 중 링 확장과 같은 경로로 키워 기존 링의 타일이 같음을 보장한다 (FR-014).
            var map = new HexMap(seed, config);
            while (map.Radius < radius)
            {
                map.AddRing();
            }

            var territory = new Territory(HexCoord.Zero);
            foreach (HexCoord coord in ownedSet)
            {
                territory.Add(coord);
            }

            return new HexWorld(seed, map, territory, config.Terrain);
        }

        public bool TryGetTile(HexCoord coord, out ResourceTier tier)
        {
            return _map.TryGetTile(coord, out tier);
        }

        /// <summary>그 좌표의 지형. 아직 지도에 없는 좌표도 나중에 생길 지형을 돌려준다.</summary>
        public TerrainKind GetTerrain(HexCoord coord)
        {
            return TerrainGenerator.GetTerrain(Seed, _terrain, coord);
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

            // 획득은 이웃으로만 일어나므로 한 번에 링은 최대 하나 늘어난다 (FR-013, Spec 5.3).
            if (coord.DistanceTo(HexCoord.Zero) >= _map.Radius - 1)
            {
                IReadOnlyList<HexCoord> ring = _map.AddRing();
                RingAdded?.Invoke(_map.Radius, ring);
            }

            return true;
        }
    }
}
