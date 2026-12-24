using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Economy;

namespace Hexpanse.Domain.Festivals
{
    /// <summary>
    /// 자원을 써서 한동안 인구를 더 얻는 축제. 끝나면 다시 열 수 있고, 열 때마다 비용이 늘어난다.
    /// </summary>
    public sealed class NationFestival
    {
        private readonly NationEconomy _economy;
        private readonly NationCapital _capital;
        private readonly FestivalConfig _config;

        // 잘못된 기록은 ArgumentException으로 거부한다.
        public NationFestival(NationEconomy economy, NationCapital capital, FestivalConfig config, FestivalRecord record)
        {
            // NaN도 함께 걸러진다.
            bool isValid = record.HeldCount >= 0 && record.RemainingSeconds >= 0d && !double.IsInfinity(record.RemainingSeconds);
            if (!isValid)
            {
                throw new ArgumentException($"축제 기록이 올바르지 않다: {record.HeldCount}번, {record.RemainingSeconds}초", nameof(record));
            }

            _economy = economy;
            _capital = capital;
            _config = config;
            HeldCount = record.HeldCount;
            _economy.BoostPopulation(_config.PopulationBonus, record.RemainingSeconds);
        }

        /// <summary>축제를 연 직후 알린다. 자원과 인구 효과도 이미 바뀌어 있다.</summary>
        public event Action Started;

        /// <summary>지금까지 연 횟수.</summary>
        public int HeldCount { get; private set; }

        public int UnlockLevel => _config.UnlockLevel;
        public double DurationSeconds => _config.DurationSeconds;

        /// <summary>축제 동안 클릭과 시설로 얻는 인구에 더하는 비율.</summary>
        public double PopulationBonus => _config.PopulationBonus;

        /// <summary>열려 있는 축제의 남은 시간. 열려 있지 않으면 0이다.</summary>
        public double RemainingSeconds => _economy.PopulationBoostSeconds;

        public bool IsActive => RemainingSeconds > 0d;
        public bool IsUnlocked => _capital.Level >= _config.UnlockLevel;
        public bool CanStart => IsUnlocked && !IsActive && _economy.Materials.CanSpend(GetNextCosts());

        /// <summary>다음 축제에 쓰는 자원.</summary>
        public IReadOnlyList<MaterialAmount> GetNextCosts()
        {
            double scale = Math.Pow(_config.CostRate, HeldCount);
            return _config.BaseCosts.Select(cost => new MaterialAmount(cost.Kind, cost.Amount * scale)).ToArray();
        }

        // 바뀌기 전의 시간을 먼저 반영(Advance)한 뒤에 불러야 한다. 열 수 없으면 상태를 바꾸지 않고 false를 돌려준다.
        public bool TryStart()
        {
            if (!CanStart)
            {
                return false;
            }

            // 자원이 바뀌었다는 알림을 받은 쪽도 새 상태를 보게 먼저 연다.
            IReadOnlyList<MaterialAmount> costs = GetNextCosts();
            HeldCount++;
            _economy.BoostPopulation(_config.PopulationBonus, _config.DurationSeconds);
            _economy.Materials.TrySpend(costs);
            Started?.Invoke();
            return true;
        }

        public FestivalRecord GetRecord()
        {
            return new FestivalRecord(HeldCount, RemainingSeconds);
        }
    }
}
