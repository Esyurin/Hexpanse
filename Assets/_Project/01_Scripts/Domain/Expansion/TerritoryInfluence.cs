using System.Collections.Generic;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 점령한 타일이 이웃한 빈 타일의 영향도를 올리고, 100%가 되면 점령하는 규칙. 인구 조건과 상관없이 일어난다.
    /// </summary>
    public sealed class TerritoryInfluence
    {
        private readonly HexWorld _world;
        private readonly InfluenceConfig _config;
        private readonly Dictionary<HexCoord, InfluencedTile> _tiles = new();
        private readonly List<HexCoord> _completed = new();

        /// <param name="savedTiles">저장된 영향도. 지금 영향력을 받지 않는 타일이나 0과 1 사이가 아닌 값은 버린다.</param>
        public TerritoryInfluence(HexWorld world, InfluenceConfig config, IEnumerable<TileInfluence> savedTiles)
        {
            _world = world;
            _config = config;
            foreach (HexCoord coord in world.OwnedTiles)
            {
                SpreadFrom(coord);
            }

            // 영향도는 다시 차오르므로 값이 이상해도 저장 데이터 전체를 거부하지 않는다.
            foreach (TileInfluence saved in savedTiles)
            {
                if (saved.Progress > 0d && saved.Progress < 1d && _tiles.TryGetValue(saved.Coord, out InfluencedTile tile))
                {
                    tile.Progress = saved.Progress;
                }
            }

            // 두 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            _world.TileClaimed += OnTileClaimed;
        }

        /// <summary>그 타일이 이웃에게 주는 영향력. 점령하지 않은 타일은 0이다.</summary>
        public double GetInfluence(HexCoord coord)
        {
            return _world.IsOwned(coord) ? _config.TileInfluence : 0d;
        }

        /// <summary>점령되지 않은 타일이 이웃에게서 받는 영향력의 합.</summary>
        public double GetReceivedInfluence(HexCoord coord)
        {
            return _tiles.TryGetValue(coord, out InfluencedTile tile) ? tile.Received : 0d;
        }

        /// <summary>0부터 1까지의 영향도. 영향력을 받지 않는 타일은 0이다.</summary>
        public double GetProgress(HexCoord coord)
        {
            return _tiles.TryGetValue(coord, out InfluencedTile tile) ? tile.Progress : 0d;
        }

        /// <summary>받는 영향력이 그대로일 때 점령까지 남은 시간. 영향력을 받지 않는 타일이면 무한대다.</summary>
        public double GetRemainingSeconds(HexCoord coord)
        {
            return _tiles.TryGetValue(coord, out InfluencedTile tile)
                ? (1d - tile.Progress) * _config.GetClaimSeconds(tile.Received)
                : double.PositiveInfinity;
        }

        /// <summary>영향도가 0보다 큰 타일을 모두 담는다. 기존 내용은 지운다.</summary>
        public void CopyTo(List<TileInfluence> results)
        {
            results.Clear();
            foreach (KeyValuePair<HexCoord, InfluencedTile> pair in _tiles)
            {
                if (pair.Value.Progress > 0d)
                {
                    results.Add(new TileInfluence(pair.Key, pair.Value.Progress));
                }
            }
        }

        public void Advance(double elapsedSeconds)
        {
            _completed.Clear();
            foreach (KeyValuePair<HexCoord, InfluencedTile> pair in _tiles)
            {
                pair.Value.Progress += elapsedSeconds / _config.GetClaimSeconds(pair.Value.Received);
                if (pair.Value.Progress >= 1d)
                {
                    _completed.Add(pair.Key);
                }
            }

            // 점령하면 영향력을 받는 타일이 바뀌므로 모두 올린 뒤에 점령한다.
            foreach (HexCoord coord in _completed)
            {
                _world.TryClaim(coord);
            }
        }

        // 링은 영토보다 항상 한 칸 넓어서 점령한 타일의 이웃은 언제나 지도 안에 있다.
        private void SpreadFrom(HexCoord coord)
        {
            double influence = GetInfluence(coord);
            for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
            {
                HexCoord neighbor = coord.Neighbor(direction);
                if (_world.IsOwned(neighbor))
                {
                    continue;
                }

                if (!_tiles.TryGetValue(neighbor, out InfluencedTile tile))
                {
                    tile = new InfluencedTile();
                    _tiles.Add(neighbor, tile);
                }

                tile.Received += influence;
            }
        }

        private void OnTileClaimed(HexCoord coord)
        {
            _tiles.Remove(coord);
            SpreadFrom(coord);
        }

        private sealed class InfluencedTile
        {
            public double Received { get; set; }
            public double Progress { get; set; }
        }
    }
}
