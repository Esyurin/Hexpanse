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

        // 맞닿음·지도 포함을 검사하지 않는다. 검증은 호출자(HexWorld.TryClaim)가 맡는다.
        public void Add(HexCoord coord)
        {
            _owned.Add(coord);
        }

        // 빼앗긴 타일을 뺀다. 검증은 호출자(HexWorld.TryLose)가 맡는다.
        public void Remove(HexCoord coord)
        {
            _owned.Remove(coord);
        }

        // 확장 가능 = 지도 안 + 비소유 + 소유 타일과 이웃 (FR-011). 조회와 획득이 이 판정 하나를 쓴다.
        public bool CanExpandTo(HexCoord coord, HexMap map)
        {
            if (!map.Contains(coord) || _owned.Contains(coord))
            {
                return false;
            }

            for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
            {
                if (_owned.Contains(coord.Neighbor(direction)))
                {
                    return true;
                }
            }

            return false;
        }

        public IReadOnlyCollection<HexCoord> GetExpandable(HexMap map)
        {
            var expandable = new HashSet<HexCoord>();
            foreach (HexCoord owned in _owned)
            {
                for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
                {
                    HexCoord neighbor = owned.Neighbor(direction);
                    if (CanExpandTo(neighbor, map))
                    {
                        expandable.Add(neighbor);
                    }
                }
            }

            return expandable;
        }
    }
}
