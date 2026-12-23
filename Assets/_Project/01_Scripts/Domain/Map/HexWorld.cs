using System;
using System.Collections.Generic;
using System.Linq;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 지도와 영토를 묶는 집합체. 외부 계층은 이 타입만 사용한다 (ADR-002).
    /// </summary>
    public sealed class HexWorld
    {
        /// <summary>반란군의 번호. 다른 국가와 같은 규칙으로 타일을 갖지만 수도가 없어 RivalCapitals에는 없다.</summary>
        public const int Rebels = -1;

        private readonly HexMap _map;
        private readonly Territory _territory;
        private readonly TerrainConfig _terrain;

        // 다른 국가는 지도에 아직 나타나지 않은 좌표도 가질 수 있다. 값은 국가의 번호다.
        private readonly Dictionary<HexCoord, int> _rivalByCoord = new();
        private readonly List<HexCoord> _rivalCapitals = new();

        private HexWorld(int seed, HexMap map, Territory territory, TerrainConfig terrain)
        {
            Seed = seed;
            _map = map;
            _territory = territory;
            _terrain = terrain;
        }

        // 영토에 추가한 직후 획득한 좌표로 발행한다 (FR-016, ADR-003).
        public event Action<HexCoord> TileClaimed;

        /// <summary>다른 국가의 타일을 빼앗은 직후 그 좌표와 이전 주인의 번호를 알린다. TileClaimed도 먼저 알린다.</summary>
        public event Action<HexCoord, int> TileCaptured;

        /// <summary>내 타일을 다른 국가에 빼앗긴 직후 알린다.</summary>
        public event Action<HexCoord> TileLost;

        /// <summary>다른 국가가 빈 타일을 얻은 직후 알린다. 지도에 아직 없는 좌표일 수 있다.</summary>
        public event Action<HexCoord> RivalTileClaimed;

        // 링을 추가한 직후 새 반지름과 새 링 좌표(링 순회 순서)로 발행한다 (FR-017, ADR-003).
        public event Action<int, IReadOnlyList<HexCoord>> RingAdded;

        public int Seed { get; }
        public int Radius => _map.Radius;
        public int TileCount => _map.TileCount;
        public IReadOnlyCollection<HexCoord> OwnedTiles => _territory.Owned;
        public IReadOnlyList<HexCoord> RivalCapitals => _rivalCapitals;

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

        /// <summary>그 타일을 가진 다른 국가의 번호. 내 타일이거나 빈 타일이면 null이다.</summary>
        public int? GetRival(HexCoord coord)
        {
            return _rivalByCoord.TryGetValue(coord, out int rival) ? rival : null;
        }

        public bool IsRivalCapital(HexCoord coord)
        {
            return _rivalCapitals.Contains(coord);
        }

        public IEnumerable<HexCoord> GetRivalTiles(int rival)
        {
            return _rivalByCoord.Where(tile => tile.Value == rival).Select(tile => tile.Key);
        }

        /// <summary>다른 국가를 놓고 알림은 내지 않는다. 이미 주인이 있는 타일은 건너뛰고, 수도 자리에 주인이 있으면 놓지 않는다.</summary>
        public bool TryAddRival(HexCoord capital, IEnumerable<HexCoord> tiles)
        {
            if (IsOwned(capital) || _rivalByCoord.ContainsKey(capital))
            {
                return false;
            }

            int rival = _rivalCapitals.Count;
            _rivalCapitals.Add(capital);
            _rivalByCoord.Add(capital, rival);
            foreach (HexCoord coord in tiles)
            {
                if (!IsOwned(coord))
                {
                    _rivalByCoord.TryAdd(coord, rival);
                }
            }

            return true;
        }

        /// <summary>반란군의 타일을 놓고 알림은 내지 않는다. 이미 주인이 있는 타일은 건너뛴다.</summary>
        public void AddRebelTiles(IEnumerable<HexCoord> tiles)
        {
            foreach (HexCoord coord in tiles)
            {
                if (!IsOwned(coord))
                {
                    _rivalByCoord.TryAdd(coord, Rebels);
                }
            }
        }

        public IReadOnlyCollection<HexCoord> GetExpandableTiles()
        {
            return _territory.GetExpandable(_map).Where(coord => !_rivalByCoord.ContainsKey(coord)).ToArray();
        }

        // 주인이 있는 타일이면 상태를 바꾸지 않고 false를 돌려준다. 자리를 고르는 일은 RivalNations와 RebelForces가 한다.
        public bool TryClaimForRival(int rival, HexCoord coord)
        {
            if (IsOwned(coord) || !_rivalByCoord.TryAdd(coord, rival))
            {
                return false;
            }

            RivalTileClaimed?.Invoke(coord);
            return true;
        }

        // 다른 국가의 타일을 빼앗는다. 수도이거나 내 영토와 떨어져 있으면 상태를 바꾸지 않고 false를 돌려준다.
        public bool TryCapture(HexCoord coord)
        {
            if (!_rivalByCoord.TryGetValue(coord, out int previousOwner) || IsRivalCapital(coord) || !_territory.CanExpandTo(coord, _map))
            {
                return false;
            }

            _rivalByCoord.Remove(coord);
            AddToTerritory(coord);
            TileCaptured?.Invoke(coord, previousOwner);
            return true;
        }

        // 내 타일을 다른 국가에 넘긴다. 내 타일이 아니거나 수도이면 상태를 바꾸지 않고 false를 돌려준다.
        public bool TryLose(HexCoord coord, int rival)
        {
            if (!IsOwned(coord) || IsCapital(coord))
            {
                return false;
            }

            _territory.Remove(coord);
            _rivalByCoord.Add(coord, rival);
            TileLost?.Invoke(coord);
            return true;
        }

        // 확장 가능 타일이 아니면 상태를 바꾸지 않고 false를 돌려준다 (EC-001~003, ADR-002).
        public bool TryClaim(HexCoord coord)
        {
            if (_rivalByCoord.ContainsKey(coord) || !_territory.CanExpandTo(coord, _map))
            {
                return false;
            }

            AddToTerritory(coord);
            return true;
        }

        private void AddToTerritory(HexCoord coord)
        {
            _territory.Add(coord);
            TileClaimed?.Invoke(coord);

            // 획득은 이웃으로만 일어나므로 한 번에 링은 최대 하나 늘어난다 (FR-013, Spec 5.3).
            if (coord.DistanceTo(HexCoord.Zero) >= _map.Radius - 1)
            {
                IReadOnlyList<HexCoord> ring = _map.AddRing();
                RingAdded?.Invoke(_map.Radius, ring);
            }
        }
    }
}
