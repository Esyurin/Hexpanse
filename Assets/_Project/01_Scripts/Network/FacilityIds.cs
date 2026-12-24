using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Facilities;

namespace Hexpanse.Network
{
    /// <summary>
    /// 서버가 쓰는 시설 키. 기획 데이터의 id와 유저 데이터의 type이 같은 키를 쓴다.
    /// </summary>
    internal static class FacilityIds
    {
        private static readonly Dictionary<FacilityKind, string> s_idByKind = new()
        {
            [FacilityKind.Farm] = "farm",
            [FacilityKind.Temple] = "temple",
            [FacilityKind.Market] = "market",
            [FacilityKind.Mine] = "mine",
            [FacilityKind.Lumberyard] = "lumberyard",
            [FacilityKind.Quarry] = "quarry",
            [FacilityKind.Fishery] = "fishery",
            [FacilityKind.Ranch] = "ranch",
            [FacilityKind.Smithy] = "smithy",
            [FacilityKind.Library] = "library",
            [FacilityKind.Fortress] = "fortress",
            [FacilityKind.Lighthouse] = "lighthouse",
            [FacilityKind.Pyramid] = "pyramid",
            [FacilityKind.Sphinx] = "sphinx",
            [FacilityKind.Outpost] = "outpost",
            [FacilityKind.SurveyOffice] = "survey_office",
            [FacilityKind.Workshop] = "workshop",
            [FacilityKind.ConstructionOffice] = "construction_office",
        };

        private static readonly Dictionary<string, FacilityKind> s_kindById = s_idByKind.ToDictionary(pair => pair.Value, pair => pair.Key);

        public static string GetId(FacilityKind kind)
        {
            return s_idByKind[kind];
        }

        public static bool TryGetKind(string id, out FacilityKind kind)
        {
            return s_kindById.TryGetValue(id, out kind);
        }
    }
}
