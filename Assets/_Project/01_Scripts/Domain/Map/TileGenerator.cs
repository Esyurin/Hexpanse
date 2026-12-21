using System.Collections.Generic;

namespace Hexpanse.Domain.Map
{
    /// <summary>
    /// 시드와 기획 데이터로 링 하나의 타일 등급을 정한다. 그 링의 좌표만 보므로
    /// 다른 링이 생겨도 결과가 바뀌지 않는다.
    /// </summary>
    public static class TileGenerator
    {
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
    }
}
