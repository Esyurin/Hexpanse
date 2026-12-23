using System;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;

namespace Hexpanse.Tests.EditMode.Facilities
{
    /// <summary>
    /// 확정된 시설 수치(Facility Spec 5.1)와, 자원이 하나도 없는 지도.
    /// </summary>
    internal static class TestFacilityConfigs
    {
        public static FacilityStats[] DefaultStats()
        {
            return new[]
            {
                new FacilityStats(FacilityKind.Farm, 100d, 1.5d, 1d, 0.25d, 1, 0d, 1d, 0.5d),
                new FacilityStats(FacilityKind.Temple, 200d, 1.5d, 1d, 2d, 2, 30d, 0d, 0d),
                new FacilityStats(FacilityKind.Market, 400d, 1.5d, 0.25d, 0.05d, 3, 60d, 0d, 0d),
                new FacilityStats(FacilityKind.Mine, 600d, 1.5d, 0.5d, 0d, 4, 90d, 1d, 1d),
            };
        }

        public static FacilityConfig Default()
        {
            return new FacilityConfig(DefaultStats());
        }

        public static MapConfig BlankMap()
        {
            return new MapConfig(4, Array.Empty<ResourceSpawnRule>());
        }
    }
}
