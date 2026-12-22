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

        public double Population { get; private set; }
        public double Money { get; }

        // 소유 타일이 아니면 상태를 바꾸지 않고 false를 돌려준다 (FR-003).
        public bool TryClickTile(HexCoord coord)
        {
            if (!_world.IsOwned(coord))
            {
                return false;
            }

            Population += _config.PopulationPerClick;
            PopulationChanged?.Invoke(Population);
            return true;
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
