using System;
using Hexpanse.Domain.Economy;

namespace Hexpanse.Domain.Capital
{
    /// <summary>
    /// 수도 레벨을 소유하고, 업그레이드 비용과 인구 배율을 계산한다. 레벨의 상한은 없다.
    /// </summary>
    public sealed class NationCapital
    {
        public const int StartLevel = 1;

        private readonly NationEconomy _economy;
        private readonly CapitalConfig _config;

        public NationCapital(NationEconomy economy, CapitalConfig config, int level = StartLevel)
        {
            if (level < StartLevel)
            {
                throw new ArgumentException($"수도 레벨은 {StartLevel} 이상이어야 한다: {level}", nameof(level));
            }

            _economy = economy;
            _config = config;
            Level = level;
            _economy.SetClickRate(PopulationRate);
        }

        /// <summary>레벨이 오른 직후 새 레벨을 알린다. 돈과 철, 클릭당 인구도 이미 바뀌어 있다.</summary>
        public event Action<int> LevelChanged;

        public int Level { get; private set; }

        /// <summary>레벨마다 인구 배율에 더하는 비율.</summary>
        public double PopulationBonus => _config.PopulationBonus;

        /// <summary>클릭과 시설로 얻는 인구에 곱하는 값.</summary>
        public double PopulationRate => 1d + (_config.PopulationBonus * (Level - StartLevel));

        public double NextCost => _config.BaseCost * Math.Pow(_config.CostRate, Level - StartLevel);

        /// <summary>다음 레벨로 올릴 때 쓰는 철. 낮은 레벨에서는 0이다.</summary>
        public double NextIronCost => Level + 1 < _config.IronStartLevel
            ? 0d
            : _config.IronBaseCost * Math.Pow(_config.IronCostRate, Level + 1 - _config.IronStartLevel);

        public bool CanUpgrade => _economy.CanSpend(NextCost) && _economy.Materials.CanSpend(MaterialKind.Iron, NextIronCost);

        // 바뀌기 전의 시간을 먼저 반영(Advance)한 뒤에 불러야 한다. 돈이나 철이 모자라면 상태를 바꾸지 않고 false를 돌려준다.
        public bool TryUpgrade()
        {
            if (!CanUpgrade)
            {
                return false;
            }

            _economy.TrySpend(NextCost);
            _economy.Materials.TrySpend(MaterialKind.Iron, NextIronCost);
            Level++;
            _economy.SetClickRate(PopulationRate);
            LevelChanged?.Invoke(Level);
            return true;
        }
    }
}
