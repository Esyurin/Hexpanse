using System;
using System.Linq;
using Hexpanse.Domain.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Map
{
    public sealed class TerrainGeneratorTests
    {
        private static readonly TerrainConfig s_config = new(0.68d, 0.06d);

        private static readonly HexCoord[] s_goldenCoords =
        {
            new(1, 0), new(0, -1), new(-1, 2), new(2, -2), new(3, 1), new(-3, 1),
            new(5, -4), new(-6, 2), new(-7, -1), new(8, -3), new(-4, 8), new(6, 2),
        };

        // 기준값은 같은 수식을 Python으로 따로 구현해 계산했다. 바뀌면 이미 만든 지도의 지형이 달라진다.
        [TestCase(12345, "MM--M--MM---")]
        [TestCase(1, "-----M---R--")]
        [TestCase(7, "---R-M--M-M-")]
        [TestCase(-42, "--------RR-M")]
        [TestCase(2147483647, "---R-RMR--R-")]
        public void GetTerrain_MatchesGoldenValues(int seed, string expected)
        {
            string actual = string.Concat(s_goldenCoords.Select(coord => TerrainGenerator.GetTerrain(seed, s_config, coord) switch
            {
                TerrainKind.Mountain => 'M',
                TerrainKind.River => 'R',
                _ => '-',
            }));

            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void GetTerrain_ProducesConfiguredShare()
        {
            TerrainKind[] terrains = Enumerable.Range(0, 100)
                .SelectMany(seed => HexCoord.Range(HexCoord.Zero, 8).Select(coord => TerrainGenerator.GetTerrain(seed, s_config, coord)))
                .ToArray();

            Assert.That((double)terrains.Count(terrain => terrain == TerrainKind.River) / terrains.Length, Is.InRange(0.15d, 0.25d));
            Assert.That((double)terrains.Count(terrain => terrain == TerrainKind.Mountain) / terrains.Length, Is.InRange(0.12d, 0.22d));
        }

        [Test]
        public void GetTerrain_AtCapital_IsPlain()
        {
            var everywhere = new TerrainConfig(0d, 0.5d);

            Assert.That(TerrainGenerator.GetTerrain(1, everywhere, HexCoord.Zero), Is.EqualTo(TerrainKind.Plain));
            Assert.That(TerrainGenerator.GetTerrain(1, everywhere, new HexCoord(1, 0)), Is.EqualTo(TerrainKind.River));
        }

        // 지형을 넣어도 이미 만든 지도의 자원 위치는 그대로다.
        [Test]
        public void New_WithTerrain_KeepsResourceTiles()
        {
            HexWorld plain = HexWorld.CreateNew(77, TestMapConfigs.Default());
            HexWorld varied = HexWorld.CreateNew(77, new MapConfig(TestMapConfigs.DefaultStartRadius, TestMapConfigs.DefaultRules(), s_config));

            foreach (HexCoord coord in HexCoord.Range(HexCoord.Zero, TestMapConfigs.DefaultStartRadius))
            {
                plain.TryGetTile(coord, out ResourceTier expected);
                varied.TryGetTile(coord, out ResourceTier actual);
                Assert.That(actual, Is.EqualTo(expected));
                Assert.That(plain.GetTerrain(coord), Is.EqualTo(TerrainKind.Plain));
            }
        }

        [TestCase(-0.1d, 0.1d, "mountainThreshold")]
        [TestCase(1.1d, 0.1d, "mountainThreshold")]
        [TestCase(double.NaN, 0.1d, "mountainThreshold")]
        [TestCase(0.7d, -0.1d, "riverHalfWidth")]
        [TestCase(0.7d, 0.6d, "riverHalfWidth")]
        [TestCase(0.7d, double.NaN, "riverHalfWidth")]
        public void NewConfig_WithInvalidValue_Throws(double mountainThreshold, double riverHalfWidth, string paramName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new TerrainConfig(mountainThreshold, riverHalfWidth));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }
    }
}
