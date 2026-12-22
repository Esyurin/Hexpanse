using System;
using Hexpanse.Domain.Facilities;

namespace Hexpanse.Network
{
    /// <summary>
    /// 서버가 쓰는 시설 키. 기획 데이터의 id와 유저 데이터의 type이 같은 키를 쓴다.
    /// </summary>
    internal static class FacilityIds
    {
        private const string Farm = "farm";
        private const string Temple = "temple";
        private const string Market = "market";
        private const string Mine = "mine";

        public static string GetId(FacilityKind kind)
        {
            return kind switch
            {
                FacilityKind.Farm => Farm,
                FacilityKind.Temple => Temple,
                FacilityKind.Market => Market,
                FacilityKind.Mine => Mine,
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
            };
        }

        public static bool TryGetKind(string id, out FacilityKind kind)
        {
            switch (id)
            {
                case Farm:
                    kind = FacilityKind.Farm;
                    return true;
                case Temple:
                    kind = FacilityKind.Temple;
                    return true;
                case Market:
                    kind = FacilityKind.Market;
                    return true;
                case Mine:
                    kind = FacilityKind.Mine;
                    return true;
                default:
                    kind = default;
                    return false;
            }
        }
    }
}
