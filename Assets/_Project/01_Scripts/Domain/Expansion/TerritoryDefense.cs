using System;
using System.Collections.Generic;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 빼앗기고 있는 내 타일을 정해진 수만큼 클릭하거나 자원을 쓰면 상대의 영향도를 지우고 한동안 빼앗기지 않게 한다. 클릭 수는 저장하지 않는다.
    /// </summary>
    public sealed class TerritoryDefense
    {
        private readonly TerritoryInfluence _influence;
        private readonly NationMaterials _materials;
        private readonly DefenseConfig _config;
        private readonly Dictionary<HexCoord, int> _clicksByCoord = new();

        public TerritoryDefense(HexWorld world, TerritoryInfluence influence, NationMaterials materials, DefenseConfig config)
        {
            _influence = influence;
            _materials = materials;
            _config = config;

            // 도메인 객체는 함께 만들고 함께 버리므로 구독을 해제하지 않는다.
            world.TileLost += OnTileLost;
        }

        /// <summary>타일을 지켜 내고 고정한 직후 그 좌표를 알린다.</summary>
        public event Action<HexCoord> Defended;

        public int RequiredClicks => _config.RequiredClicks;

        /// <summary>클릭하지 않고 바로 지킬 때 쓰는 자원.</summary>
        public IReadOnlyList<MaterialAmount> ReinforceCosts => _config.ReinforceCosts;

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

            Defend(coord);
            return true;
        }

        public bool CanReinforce(HexCoord coord)
        {
            return _influence.IsAtRisk(coord) && _materials.CanSpend(_config.ReinforceCosts);
        }

        /// <summary>자원을 써서 클릭한 수와 상관없이 그 타일을 고정한다. 위험하지 않거나 자원이 모자라면 상태를 바꾸지 않고 false를 돌려준다.</summary>
        public bool TryReinforce(HexCoord coord)
        {
            if (!CanReinforce(coord))
            {
                return false;
            }

            _materials.TrySpend(_config.ReinforceCosts);
            Defend(coord);
            return true;
        }

        private void Defend(HexCoord coord)
        {
            _clicksByCoord.Remove(coord);
            _influence.Hold(coord, _config.HoldSeconds);
            Defended?.Invoke(coord);
        }

        private void OnTileLost(HexCoord coord)
        {
            _clicksByCoord.Remove(coord);
        }
    }
}
