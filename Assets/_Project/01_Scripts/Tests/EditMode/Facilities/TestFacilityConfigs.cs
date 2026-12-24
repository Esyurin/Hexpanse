using System;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;

namespace Hexpanse.Tests.EditMode.Facilities
{
    /// <summary>
    /// 확정된 시설 수치(Facility Spec 5.1)와, 자원이 하나도 없는 지도.
    /// </summary>
    internal static class TestFacilityConfigs
    {
        private static FacilityStats Create(
            FacilityKind kind, double baseCost, double effect, double adjacencyBonus, int unlockLevel, double materialOutput, double terrainBonus,
            params MaterialAmount[] materialCosts)
        {
            return new FacilityStats(kind, baseCost, 1.5d, effect, adjacencyBonus, unlockLevel, materialCosts, materialOutput, terrainBonus);
        }

        private static FacilityStats CreateSpecial(FacilityKind kind, double cost, double influence, double range, int unlockLevel, params MaterialAmount[] materialCosts)
        {
            return new FacilityStats(kind, cost, 1d, influence, range, unlockLevel, materialCosts, 0d, 0d);
        }

        public static FacilityStats[] DefaultStats()
        {
            return new[]
            {
                Create(FacilityKind.Farm, 100d, 1d, 0.25d, 1, 1d, 0.5d),
                Create(FacilityKind.Lumberyard, 150d, 0d, 0.25d, 2, 1d, 0d, new MaterialAmount(MaterialKind.Wheat, 20d)),
                Create(FacilityKind.Temple, 200d, 1d, 2d, 2, 0d, 0d, new MaterialAmount(MaterialKind.Wood, 30d)),
                Create(FacilityKind.Quarry, 300d, 0d, 0d, 3, 1d, 1d, new MaterialAmount(MaterialKind.Wheat, 30d), new MaterialAmount(MaterialKind.Wood, 30d)),
                Create(FacilityKind.Market, 400d, 0.25d, 0.05d, 3, 0d, 0d, new MaterialAmount(MaterialKind.Wood, 40d), new MaterialAmount(MaterialKind.Stone, 20d)),
                Create(FacilityKind.Mine, 600d, 0.5d, 0d, 4, 1d, 1d, new MaterialAmount(MaterialKind.Stone, 60d)),
                Create(FacilityKind.Fishery, 900d, 5d, 0d, 5, 1d, 0.5d, new MaterialAmount(MaterialKind.Wood, 60d), new MaterialAmount(MaterialKind.Iron, 20d)),
                Create(FacilityKind.Ranch, 1800d, 3d, 0.25d, 6, 1d, 0d, new MaterialAmount(MaterialKind.Wheat, 200d), new MaterialAmount(MaterialKind.Fish, 60d)),
                Create(FacilityKind.Smithy, 3500d, 0.05d, 0.25d, 7, 1d, 0d, new MaterialAmount(MaterialKind.Stone, 200d), new MaterialAmount(MaterialKind.Iron, 100d)),
                Create(FacilityKind.Library, 7500d, 5d, 0.25d, 8, 1d, 0d, new MaterialAmount(MaterialKind.Leather, 120d), new MaterialAmount(MaterialKind.Tools, 80d)),
                CreateSpecial(FacilityKind.Fortress, 12000d, 2d, 1d, 6, new MaterialAmount(MaterialKind.Wood, 150d), new MaterialAmount(MaterialKind.Stone, 150d), new MaterialAmount(MaterialKind.Iron, 80d)),
                CreateSpecial(FacilityKind.Lighthouse, 40000d, 1d, 3d, 8, new MaterialAmount(MaterialKind.Wood, 300d), new MaterialAmount(MaterialKind.Tools, 60d)),
                CreateSpecial(FacilityKind.Pyramid, 150000d, 0.5d, 0d, 10, new MaterialAmount(MaterialKind.Stone, 600d), new MaterialAmount(MaterialKind.Knowledge, 100d)),
                CreateSpecial(FacilityKind.Sphinx, 20000d, 1d, 2d, 7, new MaterialAmount(MaterialKind.Wheat, 300d), new MaterialAmount(MaterialKind.Stone, 200d), new MaterialAmount(MaterialKind.Iron, 100d)),
                CreateSpecial(FacilityKind.Outpost, 1000d, 0d, 0d, 3, new MaterialAmount(MaterialKind.Wheat, 40d), new MaterialAmount(MaterialKind.Stone, 20d)),
                CreateSpecial(FacilityKind.SurveyOffice, 2000d, 0d, 0d, 4, new MaterialAmount(MaterialKind.Wheat, 60d), new MaterialAmount(MaterialKind.Wood, 60d), new MaterialAmount(MaterialKind.Stone, 60d)),
                CreateSpecial(FacilityKind.Workshop, 4000d, 0d, 0d, 5, new MaterialAmount(MaterialKind.Wheat, 100d), new MaterialAmount(MaterialKind.Iron, 40d)),
                CreateSpecial(FacilityKind.ConstructionOffice, 8000d, 0d, 0d, 6, new MaterialAmount(MaterialKind.Wheat, 150d), new MaterialAmount(MaterialKind.Wood, 150d), new MaterialAmount(MaterialKind.Iron, 80d)),
            };
        }

        public static FacilityConfig Default()
        {
            return new FacilityConfig(DefaultStats(), 0.5d);
        }

        public static MapConfig BlankMap()
        {
            return new MapConfig(4, Array.Empty<ResourceSpawnRule>());
        }
    }
}
