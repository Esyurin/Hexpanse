using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    /// <summary>
    /// 해시와 타일 판정 방식이 바뀌지 않았는지 지키는 기준값 테스트 (AC-024, NFR-005).
    /// 기준값은 ADR-001 수식을 Python으로 따로 구현해 계산했고, C# 구현 결과와 일치함을 확인한 뒤 고정했다.
    /// 이 값을 바꾸면 저장된 유저의 지도가 바뀐다. 바꿔야 한다면 ADR과 save_version을 함께 다룬다.
    /// </summary>
    public class TileHashGoldenTests
    {
        private static readonly HexCoord[] s_goldenCoords =
        {
            new HexCoord(1, 0), new HexCoord(0, -1), new HexCoord(-1, 2), new HexCoord(2, -2), new HexCoord(0, 3),
            new HexCoord(-3, 1), new HexCoord(3, 0), new HexCoord(-2, -2), new HexCoord(4, -1), new HexCoord(-1, -3),
        };

        // S-12a
        [TestCase(1, 0, 0, 0x512D9DF09A36058EUL, 0.31710230945665074)]
        [TestCase(1, 3, -1, 0xBCAF34A148038A7CUL, 0.7370484250786956)]
        [TestCase(1, -5, 2, 0xC95DEC38B52CA859UL, 0.7865893972822727)]
        [TestCase(-42, 0, 0, 0x551E2A20B17E4D8DUL, 0.33249152467896537)]
        [TestCase(-42, 3, -1, 0x9E8C1B21432130EEUL, 0.6193253475386242)]
        [TestCase(-42, -5, 2, 0x353693A6D2B65386UL, 0.20786402533368542)]
        [TestCase(2147483647, 0, 0, 0x390F95CAEF1941B4UL, 0.222894060177258)]
        [TestCase(2147483647, 3, -1, 0x412938FCA4F323C0UL, 0.254535257035013)]
        [TestCase(2147483647, -5, 2, 0xE213C7CDF3C1B407UL, 0.8831143262684751)]
        public void Hash_MatchesGoldenValues(int seed, int x, int y, ulong expectedHash, double expectedUnit)
        {
            ulong hash = TileHash.Hash(seed, x, y, TileHash.TileTypeSalt);

            Assert.That(hash, Is.EqualTo(expectedHash));
            Assert.That(TileHash.ToUnit(hash), Is.EqualTo(expectedUnit));
        }

        // S-12b: 밸런스 수치와 분리한 전용 고정 규칙 (보장 0)
        [TestCase(1, new[] { 0, 2, 1, 2, 1, 0, 0, 2, 0, 1 })]
        [TestCase(-42, new[] { 1, 1, 2, 2, 2, 2, 0, 0, 2, 2 })]
        [TestCase(2147483647, new[] { 0, 1, 0, 0, 0, 2, 0, 0, 0, 3 })]
        public void TileTiers_MatchGoldenValues(int seed, int[] expectedTiers)
        {
            var config = new MapConfig(4, new[]
            {
                new ResourceSpawnRule(1, null, ResourceTier.Tier1, 0.3, 0),
                new ResourceSpawnRule(1, null, ResourceTier.Tier2, 0.2, 0),
                new ResourceSpawnRule(1, null, ResourceTier.Tier3, 0.1, 0),
            });
            HexWorld world = HexWorld.CreateNew(seed, config);

            int[] actual = s_goldenCoords
                .Select(coord =>
                {
                    world.TryGetTile(coord, out ResourceTier tier);
                    return (int)tier;
                })
                .ToArray();

            Assert.That(actual, Is.EqualTo(expectedTiers));
        }
    }
}
