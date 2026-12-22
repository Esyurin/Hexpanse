using System;
using System.Collections.Generic;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Development
{
    /// <summary>
    /// 자원 타일의 개발 단계를 소유하고, 돈을 써서 단계를 올리는 규칙 (ResourceDevelopment ADR-001).
    /// </summary>
    public sealed class ResourceDevelopment
    {
        private readonly HexWorld _world;
        private readonly NationEconomy _economy;
        private readonly DevelopmentConfig _config;

        // 1단계 이상인 타일만 담는다.
        private readonly Dictionary<HexCoord, int> _levelByCoord = new();

        public ResourceDevelopment(HexWorld world, NationEconomy economy, DevelopmentConfig config)
        {
            _world = world;
            _economy = economy;
            _config = config;
        }

        /// <summary>타일이 한 단계 개발된 직후 그 좌표를 알린다. 돈과 초당 수입도 이미 바뀌어 있다.</summary>
        public event Action<HexCoord> TileDeveloped;

        /// <summary>타일의 개발 단계. 개발하지 않았거나 자원이 아니면 0이다.</summary>
        public int GetLevel(HexCoord coord)
        {
            return _levelByCoord.TryGetValue(coord, out int level) ? level : 0;
        }

        // 개발할 수 없으면 이유와 관계없이 상태를 바꾸지 않고 false를 돌려준다 (FR-003).
        public bool TryDevelop(HexCoord coord)
        {
            if (!TryGetNextLevel(coord, out ResourceLevel nextLevel) || !_economy.TrySpend(nextLevel.Cost))
            {
                return false;
            }

            _levelByCoord[coord] = nextLevel.Level;
            _economy.SetResourceIncome(CalculateIncome());
            TileDeveloped?.Invoke(coord);
            return true;
        }

        private bool TryGetNextLevel(HexCoord coord, out ResourceLevel nextLevel)
        {
            nextLevel = null;
            if (!_world.IsOwned(coord) || !_world.TryGetTile(coord, out ResourceTier tier) || tier == ResourceTier.None)
            {
                return false;
            }

            int level = GetLevel(coord);
            if (level >= _config.GetMaxLevel(tier))
            {
                return false;
            }

            nextLevel = _config.GetLevel(tier, level + 1);
            return true;
        }

        // 더하고 빼며 고치지 않고 매번 전체를 다시 합한다 (ResourceDevelopment ADR-001).
        private double CalculateIncome()
        {
            double income = 0d;
            foreach (KeyValuePair<HexCoord, int> developed in _levelByCoord)
            {
                _world.TryGetTile(developed.Key, out ResourceTier tier);
                income += _config.GetLevel(tier, developed.Value).Income;
            }

            return income;
        }
    }
}
