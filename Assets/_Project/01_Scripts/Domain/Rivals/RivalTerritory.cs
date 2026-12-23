using System.Collections.Generic;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Rivals
{
    /// <summary>
    /// 저장하고 복원할 때 쓰는 다른 국가 하나의 수도와 타일. 나중에 도메인이 바뀌어도 값은 그대로다.
    /// </summary>
    public sealed class RivalTerritory
    {
        public RivalTerritory(HexCoord capital, IReadOnlyList<HexCoord> tiles)
        {
            Capital = capital;
            Tiles = tiles;
        }

        public HexCoord Capital { get; }
        public IReadOnlyList<HexCoord> Tiles { get; }
    }
}
