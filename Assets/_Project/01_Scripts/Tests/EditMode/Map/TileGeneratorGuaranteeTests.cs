using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public class TileGeneratorGuaranteeTests
    {
        // S-17 / AC-008, FR-009
        [Test]
        public void DefaultConfig_Ring1AlwaysHasTree()
        {
            MapConfig config = TestMapConfigs.Default();
            for (int seed = 0; seed < 5000; seed++)
            {
                IReadOnlyList<HexTile> ring1 = TileGenerator.GenerateRing(seed, config, 1);

                Assert.That(CountTier(ring1, ResourceTier.Tier1), Is.GreaterThanOrEqualTo(1), $"seed={seed}");
                Assert.That(ring1.All(tile => tile.Tier == ResourceTier.None || tile.Tier == ResourceTier.Tier1), Is.True, $"seed={seed}");
            }
        }

        // S-18 / EC-012, AC-008
        [Test]
        public void Guarantee_ChangesNothingWhenTreeAlreadyExists()
        {
            MapConfig withoutGuarantee = Ring1TreeConfig(0.15, 0);
            MapConfig withGuarantee = Ring1TreeConfig(0.15, 1);
            int alreadyHadTree = 0;
            int filledByGuarantee = 0;

            for (int seed = 0; seed < 2000; seed++)
            {
                IReadOnlyList<HexTile> plain = TileGenerator.GenerateRing(seed, withoutGuarantee, 1);
                IReadOnlyList<HexTile> guaranteed = TileGenerator.GenerateRing(seed, withGuarantee, 1);
                Assert.That(guaranteed.Select(tile => tile.Coord), Is.EqualTo(plain.Select(tile => tile.Coord)), $"seed={seed}");

                List<int> changed = Enumerable.Range(0, plain.Count)
                    .Where(i => plain[i].Tier != guaranteed[i].Tier)
                    .ToList();

                if (CountTier(plain, ResourceTier.Tier1) >= 1)
                {
                    alreadyHadTree++;
                    Assert.That(changed, Is.Empty, $"seed={seed}");
                }
                else
                {
                    filledByGuarantee++;
                    Assert.That(changed.Count, Is.EqualTo(1), $"seed={seed}");
                    Assert.That(plain[changed[0]].Tier, Is.EqualTo(ResourceTier.None), $"seed={seed}");
                    Assert.That(guaranteed[changed[0]].Tier, Is.EqualTo(ResourceTier.Tier1), $"seed={seed}");
                }
            }

            Assert.That(alreadyHadTree, Is.GreaterThan(0));
            Assert.That(filledByGuarantee, Is.GreaterThan(0));
        }

        // S-19 / FR-009, NFR-004
        [Test]
        public void Guarantee_FollowsInjectedCount()
        {
            MapConfig withChance = Ring1TreeConfig(0.15, 2);
            MapConfig guaranteeOnly = Ring1TreeConfig(0, 2);

            for (int seed = 0; seed < 1000; seed++)
            {
                Assert.That(CountTier(TileGenerator.GenerateRing(seed, withChance, 1), ResourceTier.Tier1), Is.GreaterThanOrEqualTo(2), $"seed={seed}");

                IReadOnlyList<HexTile> ring1 = TileGenerator.GenerateRing(seed, guaranteeOnly, 1);
                Assert.That(CountTier(ring1, ResourceTier.Tier1), Is.EqualTo(2), $"seed={seed}");
                Assert.That(CountTier(ring1, ResourceTier.None), Is.EqualTo(4), $"seed={seed}");
            }
        }

        // S-20 / FR-009
        [Test]
        public void Guarantee_AppliesToEachRingInRange()
        {
            var config = new MapConfig(4, new[] { new ResourceSpawnRule(2, 3, ResourceTier.Tier1, 0, 1) });

            for (int seed = 0; seed < 200; seed++)
            {
                Assert.That(CountTier(TileGenerator.GenerateRing(seed, config, 1), ResourceTier.None), Is.EqualTo(6), $"seed={seed}");
                Assert.That(CountTier(TileGenerator.GenerateRing(seed, config, 2), ResourceTier.Tier1), Is.EqualTo(1), $"seed={seed}");
                Assert.That(CountTier(TileGenerator.GenerateRing(seed, config, 3), ResourceTier.Tier1), Is.EqualTo(1), $"seed={seed}");
                Assert.That(CountTier(TileGenerator.GenerateRing(seed, config, 4), ResourceTier.None), Is.EqualTo(24), $"seed={seed}");
            }
        }

        // S-21 / EC-013
        [Test]
        public void Guarantee_StopsWithoutExceptionWhenNoEmptyTile()
        {
            var config = new MapConfig(4, new[]
            {
                new ResourceSpawnRule(1, 1, ResourceTier.Tier1, 0, 1),
                new ResourceSpawnRule(1, 1, ResourceTier.Tier2, 1.0, 0),
            });

            for (int seed = 0; seed < 100; seed++)
            {
                IReadOnlyList<HexTile> ring1 = null;
                Assert.DoesNotThrow(() => ring1 = TileGenerator.GenerateRing(seed, config, 1), $"seed={seed}");
                Assert.That(CountTier(ring1, ResourceTier.Tier2), Is.EqualTo(6), $"seed={seed}");
            }
        }

        // S-22 / NFR-001
        [TestCase(12345)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void Guarantee_IsDeterministic(int seed)
        {
            MapConfig config = Ring1TreeConfig(0, 2);

            IReadOnlyList<HexTile> first = TileGenerator.GenerateRing(seed, config, 1);
            IReadOnlyList<HexTile> second = TileGenerator.GenerateRing(seed, config, 1);

            Assert.That(second.Select(tile => $"{tile.Coord}:{tile.Tier}"), Is.EqualTo(first.Select(tile => $"{tile.Coord}:{tile.Tier}")));
        }

        // S-24 / NFR-005, ADR-001
        // 보장 칸 선택 방식(salt, 해시 입력 형식, 나머지 인덱스, 빈 땅 목록에서 빼기)을 고정한다.
        // 기준값은 같은 수식을 Python으로 따로 구현해 계산했고, C# 구현 결과와 일치함을 확인한 뒤 고정했다.
        // 이 값을 바꾸면 저장된 유저의 지도가 바뀐다. 바꿔야 한다면 ADR과 save_version을 함께 다룬다.
        [TestCase(1, -1, 1, 0, -1)]
        [TestCase(-42, 0, 1, 1, 0)]
        [TestCase(2147483647, -1, 1, 0, -1)]
        public void Guarantee_MatchesGoldenValues(int seed, int q1, int r1, int q2, int r2)
        {
            IReadOnlyList<HexTile> ring1 = TileGenerator.GenerateRing(seed, Ring1TreeConfig(0, 2), 1);

            HexCoord[] trees = ring1.Where(tile => tile.Tier == ResourceTier.Tier1).Select(tile => tile.Coord).ToArray();

            Assert.That(trees, Is.EqualTo(new[] { new HexCoord(q1, r1), new HexCoord(q2, r2) }));
        }

        private static MapConfig Ring1TreeConfig(double chance, int guaranteed)
        {
            return new MapConfig(4, new[] { new ResourceSpawnRule(1, 1, ResourceTier.Tier1, chance, guaranteed) });
        }

        private static int CountTier(IReadOnlyList<HexTile> tiles, ResourceTier tier)
        {
            return tiles.Count(tile => tile.Tier == tier);
        }
    }
}
