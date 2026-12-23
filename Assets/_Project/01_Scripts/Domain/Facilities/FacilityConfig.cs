using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Map;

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

            // 시설마다 필요한 자원이 달라야 여러 자원을 고루 만들게 된다.
            foreach (IGrouping<int, FacilityStats> sameMaterials in _statsByKind.Values.GroupBy(GetMaterialMask))
            {
                if (sameMaterials.Count() > 1)
                {
                    throw new ArgumentException($"필요한 자원이 같은 시설이 있다: {string.Join(", ", sameMaterials.Select(row => row.Kind))}", nameof(stats));
                }
            }
        }

        private static int GetMaterialMask(FacilityStats stats)
        {
            return stats.BaseMaterialCosts.Aggregate(0, (mask, cost) => mask | (1 << (int)cost.Kind));
        }

        public FacilityStats GetStats(FacilityKind kind)
        {
            return _statsByKind[kind];
        }

        /// <summary>이미 지은 시설을 모두 지을 수 있는 가장 낮은 수도 레벨. 수도 레벨이 없던 저장 데이터를 복원할 때 쓴다.</summary>
        public int GetRequiredCapitalLevel(IEnumerable<PlacedFacility> placedFacilities)
        {
            // 잘못된 종류는 NationFacilities가 이유와 함께 거부하므로 여기서는 건너뛴다.
            return placedFacilities
                .Where(facility => _statsByKind.ContainsKey(facility.Kind))
                .Select(facility => _statsByKind[facility.Kind].UnlockLevel)
                .DefaultIfEmpty(NationCapital.StartLevel)
                .Max();
        }

        /// <summary>그 지형에서 보너스를 받는 시설의 수치. 먼저 해금되는 시설이 앞에 온다.</summary>
        public IEnumerable<FacilityStats> GetFavoringStats(TerrainKind terrain)
        {
            return _statsByKind.Values.Where(stats => stats.FavoredTerrain == terrain).OrderBy(stats => stats.UnlockLevel);
        }

        /// <summary>그 수도 레벨이 되면 새로 지을 수 있는 시설.</summary>
        public IEnumerable<FacilityKind> GetUnlockedAt(int capitalLevel)
        {
            return _statsByKind.Values.Where(stats => stats.UnlockLevel == capitalLevel).Select(stats => stats.Kind);
        }
    }
}
