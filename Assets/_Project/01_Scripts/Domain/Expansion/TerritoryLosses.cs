using System;
using System.Collections.Generic;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 빼앗긴 뒤 아직 확인하지 않은 타일을 모은다. 되찾은 타일은 뺀다. 저장하지 않는다.
    /// </summary>
    public sealed class TerritoryLosses
    {
        private readonly List<HexCoord> _tiles = new(); // 마지막이 가장 최근에 빼앗긴 타일이다.

        public TerritoryLosses(HexWorld world)
        {
            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            world.TileLost += OnTileLost;
            world.TileClaimed += OnTileClaimed;
        }

        /// <summary>확인하지 않은 타일의 수가 바뀐 직후 알린다.</summary>
        public event Action Changed;

        public int Count => _tiles.Count;

        /// <summary>가장 최근에 빼앗긴 타일을 꺼내 확인한 것으로 한다. 남은 타일이 없으면 false를 돌려준다.</summary>
        public bool TryTakeLatest(out HexCoord coord)
        {
            if (_tiles.Count == 0)
            {
                coord = default;
                return false;
            }

            coord = _tiles[^1];
            _tiles.RemoveAt(_tiles.Count - 1);
            Changed?.Invoke();
            return true;
        }

        /// <summary>남은 타일을 모두 확인한 것으로 한다.</summary>
        public void Clear()
        {
            if (_tiles.Count > 0)
            {
                _tiles.Clear();
                Changed?.Invoke();
            }
        }

        private void OnTileLost(HexCoord coord)
        {
            _tiles.Add(coord);
            Changed?.Invoke();
        }

        private void OnTileClaimed(HexCoord coord)
        {
            if (_tiles.Remove(coord))
            {
                Changed?.Invoke();
            }
        }
    }
}
