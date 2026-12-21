using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 국가가 소유한 타일 좌표 집합.
    /// </summary>
    public sealed class Territory
    {
        private readonly HashSet<HexCoord> _owned;

        public Territory(HexCoord capital)
        {
            _owned = new HashSet<HexCoord> { capital };
        }

        public IReadOnlyCollection<HexCoord> Owned => _owned;

        public bool IsOwned(HexCoord coord)
        {
            return _owned.Contains(coord);
        }
    }
}
