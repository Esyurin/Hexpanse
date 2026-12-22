using Hexpanse.Domain.Facilities;

namespace Hexpanse.Network
{
    /// <summary>
    /// 서버가 쓰는 시설 키. 기획 데이터의 id와 유저 데이터의 type이 같은 키를 쓴다.
    /// </summary>
    internal static class FacilityIds
    {
        public static bool TryGetKind(string id, out FacilityKind kind)
        {
            switch (id)
            {
                case "farm":
                    kind = FacilityKind.Farm;
                    return true;
                case "temple":
                    kind = FacilityKind.Temple;
                    return true;
                case "market":
                    kind = FacilityKind.Market;
                    return true;
                case "mine":
                    kind = FacilityKind.Mine;
                    return true;
                default:
                    kind = default;
                    return false;
            }
        }
    }
}
