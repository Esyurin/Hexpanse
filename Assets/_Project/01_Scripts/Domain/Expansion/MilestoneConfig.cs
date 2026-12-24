using System;
using System.Collections.Generic;
using System.Linq;

namespace Hexpanse.Domain.Expansion
{
    /// <summary>
    /// 축하할 영토 타일 수. 작은 수부터 늘어나야 한다.
    /// </summary>
    public sealed class MilestoneConfig
    {
        private readonly int[] _tileCounts;

        public MilestoneConfig(IEnumerable<int> tileCounts)
        {
            _tileCounts = tileCounts.ToArray();

            int previous = 0;
            foreach (int tileCount in _tileCounts)
            {
                if (tileCount <= previous)
                {
                    throw new ArgumentException($"축하할 타일 수는 1 이상이고 점점 커져야 한다: {string.Join(", ", _tileCounts)}", nameof(tileCounts));
                }

                previous = tileCount;
            }
        }

        public bool Contains(int tileCount)
        {
            return Array.IndexOf(_tileCounts, tileCount) >= 0;
        }
    }
}
