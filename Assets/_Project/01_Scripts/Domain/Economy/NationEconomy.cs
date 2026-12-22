using System;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 인구와 돈을 소유하는 집합체. 지도에는 소유 여부만 조회한다 (Economy ADR-001).
    /// </summary>
    public sealed class NationEconomy
    {
        private readonly HexWorld _world;
        private readonly EconomyConfig _config;

        public NationEconomy(HexWorld world, EconomyConfig config, double population = 0d, double money = 0d)
        {
            ValidateStartAmount(population, nameof(population));
            ValidateStartAmount(money, nameof(money));

            _world = world;
            _config = config;
            Population = population;
            Money = money;
        }

        /// <summary>인구가 바뀐 직후 새 인구를 알린다.</summary>
        public event Action<double> PopulationChanged;

        /// <summary>돈이 바뀐 직후 새 돈을 알린다.</summary>
        public event Action<double> MoneyChanged;

        /// <summary>초당 수입이 바뀐 직후 새 수입을 알린다.</summary>
        public event Action<double> IncomeChanged;

        public double Population { get; private set; }
        public double Money { get; private set; }

        /// <summary>개발한 자원 타일의 초당 수입 합.</summary>
        public double ResourceIncomePerSecond { get; private set; }

        public double IncomePerSecond => (Population * _config.IncomePerPopulation) + ResourceIncomePerSecond;

        // 소유 타일이 아니면 상태를 바꾸지 않고 false를 돌려준다 (FR-003).
        public bool TryClickTile(HexCoord coord)
        {
            if (!_world.IsOwned(coord))
            {
                return false;
            }

            Population += _config.PopulationPerClick;
            PopulationChanged?.Invoke(Population);
            IncomeChanged?.Invoke(IncomePerSecond);
            return true;
        }

        public bool CanSpend(double amount)
        {
            return amount <= Money;
        }

        // 돈이 모자라면 상태를 바꾸지 않고 false를 돌려준다.
        public bool TrySpend(double amount)
        {
            if (!CanSpend(amount))
            {
                return false;
            }

            Money -= amount;
            MoneyChanged?.Invoke(Money);
            return true;
        }

        // 바뀌기 전의 수입을 먼저 반영(Advance)한 뒤에 불러야 한다. 합계는 ResourceDevelopment만 계산해 넘긴다.
        public void SetResourceIncome(double incomePerSecond)
        {
            ResourceIncomePerSecond = incomePerSecond;
            IncomeChanged?.Invoke(IncomePerSecond);
        }

        // 지난 시간의 수입을 현재 초당 수입으로 반영한다. 인구나 개발 수입이 바뀌기 전에 먼저 불러야 한다 (Spec 5.3).
        public void Advance(double elapsedSeconds)
        {
            if (elapsedSeconds <= 0d)
            {
                return;
            }

            double income = IncomePerSecond;
            if (income == 0d)
            {
                return;
            }

            Money += income * elapsedSeconds;
            MoneyChanged?.Invoke(Money);
        }

        private static void ValidateStartAmount(double amount, string paramName)
        {
            // NaN은 모든 비교가 거짓이라 허용 범위 안인지로 판정한다 (EC-005).
            bool isValid = amount >= 0d && !double.IsInfinity(amount);
            if (!isValid)
            {
                throw new ArgumentException($"시작값은 0 이상의 유한한 수여야 한다: {amount}", paramName);
            }
        }
    }
}
