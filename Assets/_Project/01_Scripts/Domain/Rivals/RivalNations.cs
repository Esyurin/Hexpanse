using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Rivals
{
    /// <summary>
    /// 다른 국가를 놓고, 접속해 있는 동안 정해진 간격으로 빈 타일을 얻게 한다. 빼앗고 빼앗기는 일은 TerritoryInfluence가 한다.
    /// </summary>
    public sealed class RivalNations
    {
        // 영토가 이미 넓은 저장 데이터에서도 내 국경과 붙지 않게 시작한다.
        private const int MinimumGap = 4;
        private const int CompactNeighborCount = 2;

        private readonly HexWorld _world;
        private readonly RivalConfig _config;
        private readonly Func<int, int> _pickIndex;
        private double _waitedSeconds;

        /// <param name="savedTerritories">저장된 국가. 비어 있으면 지도의 시드로 자리를 정해 새로 놓는다.</param>
        /// <param name="pickIndex">후보 수를 받아 0 이상 후보 수 미만의 번호를 돌려주는 함수.</param>
        public RivalNations(HexWorld world, RivalConfig config, IReadOnlyCollection<RivalTerritory> savedTerritories, Func<int, int> pickIndex)
        {
            _world = world;
            _config = config;
            _pickIndex = pickIndex;
            if (savedTerritories.Count == 0)
            {
                PlaceNew();
                return;
            }

            // 다시 자라므로 겹친 기록이 있어도 저장 데이터 전체를 거부하지 않는다.
            foreach (RivalTerritory territory in savedTerritories)
            {
                _world.TryAddRival(territory.Capital, territory.Tiles);
            }
        }

        public RivalTerritory[] GetTerritories()
        {
            return _world.RivalCapitals.Select((capital, rival) => new RivalTerritory(capital, _world.GetRivalTiles(rival).ToArray())).ToArray();
        }

        public void Advance(double elapsedSeconds)
        {
            _waitedSeconds += elapsedSeconds;
            while (_waitedSeconds >= _config.ClaimSeconds)
            {
                _waitedSeconds -= _config.ClaimSeconds;
                for (int rival = 0; rival < _world.RivalCapitals.Count; rival++)
                {
                    Grow(rival);
                }
            }
        }

        // 같은 시드면 같은 자리에 놓이고, 국가끼리는 수도를 둘러싼 원에서 고르게 떨어진다.
        private void PlaceNew()
        {
            int farthest = _world.OwnedTiles.Max(coord => coord.DistanceTo(HexCoord.Zero));
            IReadOnlyList<HexCoord> ring = HexCoord.Ring(HexCoord.Zero, Math.Max(_config.Distance, farthest + MinimumGap));
            int start = (int)(TileHash.Hash(_world.Seed, 0, 0, TileHash.RivalSalt) % (ulong)ring.Count);
            for (int i = 0; i < _config.Count; i++)
            {
                _world.TryAddRival(ring[(start + (i * ring.Count / _config.Count)) % ring.Count], Array.Empty<HexCoord>());
            }
        }

        private void Grow(int rival)
        {
            HexCoord[] tiles = _world.GetRivalTiles(rival).ToArray();
            if (tiles.Length >= _config.MaxTiles)
            {
                return;
            }

            // 내 타일이 더 많이 둘러싼 빈 타일은 넘보지 않는다.
            HexCoord[] candidates = tiles
                .SelectMany(coord => coord.Neighbors())
                .Distinct()
                .Where(coord => !_world.IsOwned(coord) && !_world.GetRival(coord).HasValue)
                .Where(coord => CountRivalNeighbors(coord, rival) > coord.Neighbors().Count(_world.IsOwned))
                .ToArray();

            // 가늘게 뻗으면 바로 빼앗기므로 두 칸 이상 붙은 자리를 먼저 고른다.
            HexCoord[] compact = candidates.Where(coord => CountRivalNeighbors(coord, rival) >= CompactNeighborCount).ToArray();
            HexCoord[] choices = compact.Length > 0 ? compact : candidates;
            if (choices.Length > 0)
            {
                _world.TryClaimForRival(rival, choices[_pickIndex(choices.Length)]);
            }
        }

        private int CountRivalNeighbors(HexCoord coord, int rival)
        {
            return coord.Neighbors().Count(neighbor => _world.GetRival(neighbor) == rival);
        }
    }
}
