using System;
using System.Collections.Generic;
using System.Linq;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 지도 생성에 쓰는 기획 데이터. 생성할 때 검증하고 이후 바뀌지 않는다.
    /// </summary>
    public sealed class MapConfig
    {
        private const double ChanceSumTolerance = 1e-9;

        // 등급 오름차순, 같은 등급은 입력 순서 유지. 누적 확률 판정 순서라 고정한다 (ADR-001).
        private readonly ResourceSpawnRule[] _rules;

        public MapConfig(int startRadius, IEnumerable<ResourceSpawnRule> rules, TerrainConfig terrain = null)
        {
            if (startRadius < 1)
            {
                throw new ArgumentException($"시작 반지름은 1 이상이어야 한다: {startRadius}", nameof(startRadius));
            }

            ResourceSpawnRule[] sorted = rules.OrderBy(rule => (int)rule.Tier).ToArray();
            ValidateRingBoundaries(sorted);

            StartRadius = startRadius;
            _rules = sorted;
            Terrain = terrain ?? TerrainConfig.None;
        }

        public int StartRadius { get; }
        public IReadOnlyList<ResourceSpawnRule> Rules => _rules;
        public TerrainConfig Terrain { get; }

        public IReadOnlyList<ResourceSpawnRule> GetRulesForRing(int ring)
        {
            var applied = new List<ResourceSpawnRule>(_rules.Length);
            foreach (ResourceSpawnRule rule in _rules)
            {
                if (rule.AppliesTo(ring))
                {
                    applied.Add(rule);
                }
            }

            return applied;
        }

        private static void ValidateRingBoundaries(IReadOnlyList<ResourceSpawnRule> rules)
        {
            var boundaries = new HashSet<int>();
            foreach (ResourceSpawnRule rule in rules)
            {
                boundaries.Add(rule.MinRing);
                if (rule.MaxRing.HasValue)
                {
                    boundaries.Add(rule.MaxRing.Value + 1);
                }
            }

            foreach (int ring in boundaries)
            {
                double chanceSum = 0d;
                int guaranteedSum = 0;
                foreach (ResourceSpawnRule rule in rules)
                {
                    if (rule.AppliesTo(ring))
                    {
                        chanceSum += rule.Chance;
                        guaranteedSum += rule.Guaranteed;
                    }
                }

                if (chanceSum > 1d + ChanceSumTolerance)
                {
                    throw new ArgumentException($"링 {ring}의 등장 확률 합이 1을 넘는다: {chanceSum}", nameof(rules));
                }

                int ringTileCount = HexCoord.DirectionCount * ring;
                if (guaranteedSum > ringTileCount)
                {
                    throw new ArgumentException(
                        $"링 {ring}의 보장 개수 합({guaranteedSum})이 링 타일 수({ringTileCount})를 넘는다", nameof(rules));
                }
            }
        }
    }
}
