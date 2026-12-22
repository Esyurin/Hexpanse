using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Map;

namespace Hexpanse.Domain.Development
{
    /// <summary>
    /// 자원 등급별 개발 단계 표. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class DevelopmentConfig
    {
        // 배열의 순서가 단계 순서다. 0번이 1단계다.
        private readonly Dictionary<ResourceTier, ResourceLevel[]> _levelsByTier = new();

        public DevelopmentConfig(IEnumerable<ResourceLevel> levels)
        {
            ResourceLevel[] rows = levels.ToArray();
            foreach (ResourceTier tier in Enum.GetValues(typeof(ResourceTier)))
            {
                if (tier == ResourceTier.None)
                {
                    continue;
                }

                ResourceLevel[] tierLevels = rows.Where(row => row.Tier == tier).OrderBy(row => row.Level).ToArray();
                if (tierLevels.Length == 0)
                {
                    throw new ArgumentException($"{tier}의 개발 단계가 없다", nameof(levels));
                }

                for (int i = 0; i < tierLevels.Length; i++)
                {
                    // 빠진 단계와 중복된 단계가 함께 걸러진다.
                    if (tierLevels[i].Level != i + 1)
                    {
                        throw new ArgumentException($"{tier}의 개발 단계가 1부터 이어지지 않는다: {i + 1}단계 자리에 {tierLevels[i].Level}단계", nameof(levels));
                    }
                }

                _levelsByTier.Add(tier, tierLevels);
            }
        }

        public int GetMaxLevel(ResourceTier tier)
        {
            return _levelsByTier[tier].Length;
        }

        /// <param name="level">1 이상 최고 단계 이하</param>
        public ResourceLevel GetLevel(ResourceTier tier, int level)
        {
            return _levelsByTier[tier][level - 1];
        }
    }
}
