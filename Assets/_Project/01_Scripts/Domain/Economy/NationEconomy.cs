using System;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Economy
{
    /// <summary>
    /// 인구, 돈, 자원을 소유하는 집합체. 지도에는 소유 여부만 조회한다 (Economy ADR-001).
    /// </summary>
    public sealed class NationEconomy
    {
        private readonly HexWorld _world;
        private readonly EconomyConfig _config;
        private FacilityEffects _facilityEffects;
        private double _clickRate = 1d;
        private double _populationBoost;

        public NationEconomy(HexWorld world, EconomyConfig config, double population = 0d, double money = 0d, NationMaterials materials = null)
        {
            ValidateStartAmount(population, nameof(population));
            ValidateStartAmount(money, nameof(money));

            _world = world;
            _config = config;
            Population = population;
            Money = money;
            Materials = materials ?? new NationMaterials();
        }

        /// <summary>내 타일을 클릭해 인구가 늘어난 직후 알린다.</summary>
        public event Action TileClicked;

        /// <summary>인구가 바뀐 직후 새 인구를 알린다.</summary>
        public event Action<double> PopulationChanged;

        /// <summary>돈이 바뀐 직후 새 돈을 알린다.</summary>
        public event Action<double> MoneyChanged;

        /// <summary>초당 수입이 바뀐 직후 새 수입을 알린다.</summary>
        public event Action<double> IncomeChanged;

        public double Population { get; private set; }
        public double Money { get; private set; }

        /// <summary>시설이 만드는 자원. 시간은 Advance가 함께 반영한다.</summary>
        public NationMaterials Materials { get; }

        /// <summary>인구가 더 빨리 늘어나는 남은 시간. 아니면 0이다.</summary>
        public double PopulationBoostSeconds { get; private set; }

        /// <summary>클릭 한 번에 늘어나는 인구. 수도 레벨과 시설 효과, 잠시 늘어난 비율을 포함한다.</summary>
        public double PopulationPerClick => ((_config.PopulationPerClick * _clickRate) + _facilityEffects.PopulationPerClick) * PopulationBoostRate;

        /// <summary>개발한 자원 타일의 초당 수입 합. 시설 효과는 들어 있지 않다.</summary>
        public double ResourceIncomePerSecond { get; private set; }

        public double IncomePerSecond => CalculateIncomePerSecond(Population);

        private double PopulationBoostRate => PopulationBoostSeconds > 0d ? 1d + _populationBoost : 1d;

        // 소유 타일이 아니면 상태를 바꾸지 않고 false를 돌려준다 (FR-003).
        public bool TryClickTile(HexCoord coord)
        {
            if (!_world.IsOwned(coord))
            {
                return false;
            }

            Population += PopulationPerClick;
            PopulationChanged?.Invoke(Population);
            IncomeChanged?.Invoke(IncomePerSecond);
            TileClicked?.Invoke();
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

        /// <summary>시간 반영과 별개로 번 돈을 더한다.</summary>
        public void Earn(double amount)
        {
            Money += amount;
            MoneyChanged?.Invoke(Money);
        }

        // 바뀌기 전의 수입을 먼저 반영(Advance)한 뒤에 불러야 한다. 합계는 ResourceDevelopment만 계산해 넘긴다.
        public void SetResourceIncome(double incomePerSecond)
        {
            ResourceIncomePerSecond = incomePerSecond;
            IncomeChanged?.Invoke(IncomePerSecond);
        }

        // 기본 클릭당 인구에만 곱한다. 시설 효과에는 NationFacilities가 같은 배율을 곱해 넘긴다. 배율은 NationCapital만 계산해 넘긴다.
        public void SetClickRate(double clickRate)
        {
            _clickRate = clickRate;
        }

        // 그 시간 동안 클릭과 시설로 얻는 인구에 비율을 더한다. 바뀌기 전의 시간을 먼저 반영(Advance)한 뒤에 불러야 한다. NationFestival만 부른다.
        public void BoostPopulation(double bonus, double seconds)
        {
            _populationBoost = bonus;
            PopulationBoostSeconds = seconds;
        }

        // 바뀌기 전의 시간을 먼저 반영(Advance)한 뒤에 불러야 한다. 효과는 NationFacilities만 계산해 넘긴다.
        public void SetFacilityEffects(FacilityEffects effects)
        {
            double previousIncome = IncomePerSecond;
            _facilityEffects = effects;
            Materials.SetOutputs(effects.MaterialsPerSecond);
            if (IncomePerSecond != previousIncome)
            {
                IncomeChanged?.Invoke(IncomePerSecond);
            }
        }

        // 지난 시간의 인구와 수입을 반영한다. 인구, 개발 수입, 시설 효과가 바뀌기 전에 먼저 불러야 한다 (Spec 5.3).
        public void Advance(double elapsedSeconds)
        {
            if (elapsedSeconds <= 0d)
            {
                return;
            }

            // 그사이에 인구 증가가 느려지면 앞뒤를 나눠 계산한다.
            double boostedSeconds = Math.Min(elapsedSeconds, PopulationBoostSeconds);
            if (boostedSeconds > 0d && boostedSeconds < elapsedSeconds)
            {
                Advance(boostedSeconds);
                Advance(elapsedSeconds - boostedSeconds);
                return;
            }

            // 인구가 일정하게 늘어나므로 평균 인구로 그동안의 수입이 정확히 계산된다 (Facility ADR-001).
            double grownPopulation = _facilityEffects.PopulationPerSecond * PopulationBoostRate * elapsedSeconds;
            double averagePopulation = Population + (grownPopulation / 2d);
            double earnedMoney = CalculateIncomePerSecond(averagePopulation) * elapsedSeconds;

            // 알림을 받은 쪽이 어느 값을 조회해도 새 값이 되도록 먼저 바꾼다.
            Population += grownPopulation;
            Money += earnedMoney;
            PopulationBoostSeconds -= boostedSeconds;
            Materials.Advance(elapsedSeconds);

            if (earnedMoney != 0d)
            {
                MoneyChanged?.Invoke(Money);
            }

            if (grownPopulation != 0d)
            {
                PopulationChanged?.Invoke(Population);
                IncomeChanged?.Invoke(IncomePerSecond);
            }
        }

        private double CalculateIncomePerSecond(double population)
        {
            double baseIncome = (population * _config.IncomePerPopulation) + ResourceIncomePerSecond + _facilityEffects.ResourceIncomePerSecond;
            return baseIncome * (1d + _facilityEffects.IncomeRate);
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
