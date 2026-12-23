using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Achievements;

namespace Hexpanse.Network
{
    /// <summary>
    /// 서버가 쓰는 업적 키. 기획 데이터의 constants와 유저 데이터가 같은 키를 쓴다.
    /// </summary>
    internal static class AchievementIds
    {
        private static readonly Dictionary<AchievementKind, string> s_idByKind = new()
        {
            [AchievementKind.Tiles] = "tiles",
            [AchievementKind.MapRadius] = "map_radius",
            [AchievementKind.CapturedTiles] = "captured_tiles",
            [AchievementKind.RetakenRebelTiles] = "retaken_rebel_tiles",
            [AchievementKind.Defenses] = "defenses",
            [AchievementKind.Clicks] = "clicks",
            [AchievementKind.Population] = "population",
            [AchievementKind.EarnedMoney] = "earned_money",
            [AchievementKind.HeldMoney] = "held_money",
            [AchievementKind.Income] = "income",
            [AchievementKind.CapitalLevel] = "capital_level",
            [AchievementKind.Facilities] = "facilities",
            [AchievementKind.FacilityKinds] = "facility_kinds",
            [AchievementKind.SpecialFacilities] = "special_facilities",
            [AchievementKind.DevelopedTiles] = "developed_tiles",
            [AchievementKind.MaxedTiles] = "maxed_tiles",
            [AchievementKind.Festivals] = "festivals",
            [AchievementKind.Supplies] = "supplies",
            [AchievementKind.StormRepairs] = "storm_repairs",
            [AchievementKind.Rebellions] = "rebellions",
            [AchievementKind.Farms] = "farm",
            [AchievementKind.Lumberyards] = "lumberyard",
            [AchievementKind.Temples] = "temple",
            [AchievementKind.Quarries] = "quarry",
            [AchievementKind.Markets] = "market",
            [AchievementKind.Mines] = "mine",
            [AchievementKind.Fisheries] = "fishery",
            [AchievementKind.Ranches] = "ranch",
            [AchievementKind.Smithies] = "smithy",
            [AchievementKind.Libraries] = "library",
            [AchievementKind.Wheat] = "wheat",
            [AchievementKind.Wood] = "wood",
            [AchievementKind.Stone] = "stone",
            [AchievementKind.Iron] = "iron",
            [AchievementKind.Fish] = "fish",
            [AchievementKind.Leather] = "leather",
            [AchievementKind.Tools] = "tools",
            [AchievementKind.Knowledge] = "knowledge",
        };

        private static readonly Dictionary<string, AchievementKind> s_kindById = s_idByKind.ToDictionary(pair => pair.Value, pair => pair.Key);

        public static IReadOnlyDictionary<AchievementKind, string> IdByKind => s_idByKind;

        public static bool TryGetKind(string id, out AchievementKind kind)
        {
            return s_kindById.TryGetValue(id, out kind);
        }
    }
}
