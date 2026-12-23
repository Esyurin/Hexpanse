using System.Collections.Generic;
using Hexpanse.Domain.Economy;

namespace Hexpanse.Network
{
    /// <summary>
    /// 기획 데이터의 시설 비용이 쓰는 자원 키.
    /// </summary>
    internal static class MaterialIds
    {
        private static readonly Dictionary<string, MaterialKind> s_kindById = new()
        {
            ["wheat"] = MaterialKind.Wheat,
            ["iron"] = MaterialKind.Iron,
            ["wood"] = MaterialKind.Wood,
            ["stone"] = MaterialKind.Stone,
            ["fish"] = MaterialKind.Fish,
            ["leather"] = MaterialKind.Leather,
            ["tools"] = MaterialKind.Tools,
            ["knowledge"] = MaterialKind.Knowledge,
        };

        public static IReadOnlyDictionary<string, MaterialKind> KindById => s_kindById;

        public static bool TryGetKind(string id, out MaterialKind kind)
        {
            return s_kindById.TryGetValue(id, out kind);
        }
    }
}
