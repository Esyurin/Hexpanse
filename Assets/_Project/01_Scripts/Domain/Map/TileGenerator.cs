using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 시드와 기획 데이터로 링 하나의 타일 등급을 정한다. 그 링의 좌표만 보므로
    /// 다른 링이 생겨도 결과가 바뀌지 않는다.
    /// </summary>
    public static class TileGenerator
    {
        // 보장 칸 선택 해시의 두 번째 입력 = (뽑기 번호 << GuaranteeDrawShift) | 등급 (ADR-001 고정)
        private const int GuaranteeDrawShift = 8;

        public static IReadOnlyList<HexTile> GenerateRing(int seed, MapConfig config, int ring)
        {
            if (ring == 0)
            {
                return new[] { new HexTile(HexCoord.Zero, ResourceTier.None) };
            }

            IReadOnlyList<ResourceSpawnRule> rules = config.GetRulesForRing(ring);
            IReadOnlyList<HexCoord> coords = HexCoord.Ring(HexCoord.Zero, ring);
            var tiles = new List<HexTile>(coords.Count);
            foreach (HexCoord coord in coords)
            {
                double roll = TileHash.ToUnit(TileHash.Hash(seed, coord.Q, coord.R, TileHash.TileTypeSalt));
                tiles.Add(new HexTile(coord, Classify(roll, rules)));
            }

            ApplyGuarantees(seed, ring, rules, tiles);
            return tiles;
        }

        private static ResourceTier Classify(double roll, IReadOnlyList<ResourceSpawnRule> rules)
        {
            double cumulative = 0d;
            foreach (ResourceSpawnRule rule in rules)
            {
                cumulative += rule.Chance;
                if (roll < cumulative)
                {
                    return rule.Tier;
                }
            }

            return ResourceTier.None;
        }

        private static int CountTier(IReadOnlyList<HexTile> tiles, ResourceTier tier)
        {
            int count = 0;
            foreach (HexTile tile in tiles)
            {
                if (tile.Tier == tier)
                {
                    count++;
                }
            }

            return count;
        }

        // 보장 개수보다 적은 등급을 그 링의 빈 땅에서 해시로 고른 칸으로 채운다 (FR-009).
        // 빈 땅이 떨어지면 예외 없이 멈춘다 (EC-013).
        private static void ApplyGuarantees(int seed, int ring, IReadOnlyList<ResourceSpawnRule> rules, List<HexTile> tiles)
        {
            List<int> emptyIndices = null;
            foreach (ResourceSpawnRule rule in rules)
            {
                if (rule.Guaranteed == 0)
                {
                    continue;
                }

                int count = CountTier(tiles, rule.Tier);
                if (count >= rule.Guaranteed)
                {
                    continue;
                }

                if (emptyIndices == null)
                {
                    emptyIndices = new List<int>(tiles.Count);
                    for (int i = 0; i < tiles.Count; i++)
                    {
                        if (tiles[i].Tier == ResourceTier.None)
                        {
                            emptyIndices.Add(i);
                        }
                    }
                }

                int draw = 0;
                while (count < rule.Guaranteed && emptyIndices.Count > 0)
                {
                    ulong hash = TileHash.Hash(seed, ring, (draw << GuaranteeDrawShift) | (int)rule.Tier, TileHash.GuaranteeSalt);
                    int pick = (int)(hash % (ulong)emptyIndices.Count);
                    int tileIndex = emptyIndices[pick];
                    tiles[tileIndex] = new HexTile(tiles[tileIndex].Coord, rule.Tier);
                    emptyIndices.RemoveAt(pick);
                    count++;
                    draw++;
                }
            }
        }
    }
}
