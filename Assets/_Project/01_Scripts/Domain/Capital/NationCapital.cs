using System;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>레벨이 오른 직후 새 레벨을 알린다. 돈과 자원, 클릭당 인구도 이미 바뀌어 있다.</summary>
        public event Action<int> LevelChanged;

        public int Level { get; private set; }

        /// <summary>레벨마다 인구 배율에 더하는 비율.</summary>
        public double PopulationBonus => _config.PopulationBonus;

        /// <summary>클릭과 시설로 얻는 인구에 곱하는 값.</summary>
        public double PopulationRate => 1d + (_config.PopulationBonus * (Level - StartLevel));

        public double NextCost => _config.BaseCost * Math.Pow(_config.CostRate, Level - StartLevel);

        public bool CanUpgrade => _economy.CanSpend(NextCost) && _economy.Materials.CanSpend(GetNextMaterialCosts());

        /// <summary>다음 레벨로 올릴 때 돈과 함께 쓰는 자원. 레벨마다 하나만 쓴다.</summary>
        public IReadOnlyList<MaterialAmount> GetNextMaterialCosts()
        {
            int targetLevel = Level + 1;
            return _config.MaterialCosts
                .Where(cost => cost.StartLevel <= targetLevel)
                .TakeLast(1)
                .Select(cost => new MaterialAmount(cost.Kind, cost.GetCost(targetLevel)))
                .Where(cost => cost.Amount > 0d)
                .ToArray();
        }

        // 바뀌기 전의 시간을 먼저 반영(Advance)한 뒤에 불러야 한다. 돈이나 자원이 모자라면 상태를 바꾸지 않고 false를 돌려준다.
        public bool TryUpgrade()
        {
            if (!CanUpgrade)
            {
                return false;
            }

            // 돈이 바뀌는 알림에서 자동 건설이 자원을 쓸 수 있으므로 자원을 먼저 쓴다.
            _economy.Materials.TrySpend(GetNextMaterialCosts());
            _economy.TrySpend(NextCost);
            Level++;
            _economy.SetClickRate(PopulationRate);
            LevelChanged?.Invoke(Level);
            return true;
        }
    }
}
