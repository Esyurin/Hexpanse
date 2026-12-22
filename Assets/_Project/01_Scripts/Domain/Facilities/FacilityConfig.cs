using System;
using System.Collections.Generic;

namespace Hexpanse.Domain.Facilities
{
    /// <summary>
    /// 시설 종류별 수치. 모든 종류가 정확히 한 줄씩 있어야 한다. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class FacilityConfig
    {
        private readonly Dictionary<FacilityKind, FacilityStats> _statsByKind = new();

        public FacilityConfig(IEnumerable<FacilityStats> stats)
        {
            foreach (FacilityStats row in stats)
            {
                if (!_statsByKind.TryAdd(row.Kind, row))
                {
                    throw new ArgumentException($"{row.Kind}의 수치가 두 줄 이상 있다", nameof(stats));
                }
            }

            foreach (FacilityKind kind in Enum.GetValues(typeof(FacilityKind)))
            {
                if (!_statsByKind.ContainsKey(kind))
                {
                    throw new ArgumentException($"{kind}의 수치가 없다", nameof(stats));
                }
            }
        }

        public FacilityStats GetStats(FacilityKind kind)
        {
            return _statsByKind[kind];
        }
    }
}
