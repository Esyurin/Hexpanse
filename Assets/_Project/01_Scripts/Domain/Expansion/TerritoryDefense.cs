using System.Collections.Generic;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 빼앗기고 있는 내 타일을 정해진 수만큼 클릭하면 상대의 영향도를 지우고 한동안 빼앗기지 않게 한다. 클릭 수는 저장하지 않는다.
    /// </summary>
    public sealed class TerritoryDefense
    {
        private readonly TerritoryInfluence _influence;
        private readonly DefenseConfig _config;
        private readonly Dictionary<HexCoord, int> _clicksByCoord = new();

        public TerritoryDefense(HexWorld world, TerritoryInfluence influence, DefenseConfig config)
        {
            _influence = influence;
            _config = config;

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            world.TileLost += OnTileLost;
        }

        public int RequiredClicks => _config.RequiredClicks;

        /// <summary>그 타일을 지키려고 지금까지 클릭한 수.</summary>
        public int GetClickCount(HexCoord coord)
        {
            return _clicksByCoord.TryGetValue(coord, out int count) ? count : 0;
        }

        /// <summary>빼앗기고 있는 타일이면 클릭을 센다. 필요한 수를 채우면 그 타일을 고정한다. 위험하지 않은 타일이면 false를 돌려준다.</summary>
        public bool TryClick(HexCoord coord)
        {
            if (!_influence.IsAtRisk(coord))
            {
                return false;
            }

            int count = GetClickCount(coord) + 1;
            if (count < _config.RequiredClicks)
            {
                _clicksByCoord[coord] = count;
                return true;
            }

            _clicksByCoord.Remove(coord);
            _influence.Hold(coord, _config.HoldSeconds);
            return true;
        }

        private void OnTileLost(HexCoord coord)
        {
            _clicksByCoord.Remove(coord);
        }
    }
}
