using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;
using Hexpanse.Network;
using Hexpanse.Tests.EditMode.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class PlayerDataSerializerTests
    {
        private const string ValidBody =
            "{\"data\":{\"save_version\":1,\"population\":12.5,\"money\":3,\"map\":{\"seed\":-2147483648,\"radius\":5}," +
            "\"owned_tiles\":[{\"q\":0,\"r\":0},{\"q\":-1,\"r\":1}]},\"offline_seconds\":10}";

        [Test]
        public void TryRead_WithValidBody_ReadsEveryValue()
        {
            Assert.That(PlayerDataSerializer.TryRead(ValidBody, out PlayerSaveData saveData), Is.True);

            Assert.That(saveData.Seed, Is.EqualTo(int.MinValue));
            Assert.That(saveData.Radius, Is.EqualTo(5));
            Assert.That(saveData.OwnedTiles, Is.EqualTo(new[] { HexCoord.Zero, new HexCoord(-1, 1) }));
            Assert.That(saveData.Population, Is.EqualTo(12.5d));
            Assert.That(saveData.Money, Is.EqualTo(3d));
        }

        [Test]
        public void TryRead_WithMaximumSeed_ReadsSeed()
        {
            string body = ValidBody.Replace("-2147483648", "2147483647");

            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData), Is.True);
            Assert.That(saveData.Seed, Is.EqualTo(int.MaxValue));
        }

        [TestCase("\"save_version\":1,", "")]
        [TestCase("\"population\":12.5,", "")]
        [TestCase("\"money\":3,", "")]
        [TestCase("\"seed\":-2147483648,", "")]
        [TestCase(",\"radius\":5", "")]
        [TestCase("\"map\":{\"seed\":-2147483648,\"radius\":5},", "")]
        [TestCase(",\"owned_tiles\":[{\"q\":0,\"r\":0},{\"q\":-1,\"r\":1}]", "")]
        [TestCase("{\"q\":-1,\"r\":1}", "{\"q\":-1}")]
        [TestCase("{\"q\":-1,\"r\":1}", "null")]
        [TestCase("12.5", "null")]
        [TestCase("{\"seed\":-2147483648,\"radius\":5}", "null")]
        [TestCase("[{\"q\":0,\"r\":0},{\"q\":-1,\"r\":1}]", "null")]
        [TestCase("\"save_version\":1", "\"save_version\":2")]
        [TestCase("-2147483648", "2147483648")]
        [TestCase("-2147483648", "99999999999999999999")]
        public void TryRead_WithBrokenField_ReturnsFalse(string original, string replacement)
        {
            Assert.That(ValidBody, Does.Contain(original));

            AssertRejected(ValidBody.Replace(original, replacement));
        }

        [TestCase("{\"data\":{},\"offline_seconds\":0}")]
        [TestCase("{\"data\":null}")]
        [TestCase("{}")]
        [TestCase("[]")]
        [TestCase("null")]
        [TestCase("")]
        [TestCase("<html></html>")]
        [TestCase("{\"data\":{\"save_version\":1")]
        public void TryRead_WithUnreadableBody_ReturnsFalse(string body)
        {
            AssertRejected(body);
        }

        [Test]
        public void TryRead_WithValuesNotUsedYet_IgnoresThem()
        {
            string body = ValidBody.Replace("\"money\":3,", "\"money\":3,\"resources\":[{\"q\":1}],\"facilities\":\"x\",\"settings\":{\"auto_expand\":true},");

            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData _), Is.True);
        }

        [Test]
        public void Write_WithSaveData_FollowsSaveFormat()
        {
            var saveData = new PlayerSaveData(-5, 4, new[] { HexCoord.Zero, new HexCoord(1, -1) }, 1.5d, 0d);

            Assert.That(PlayerDataSerializer.Write(saveData), Is.EqualTo(
                "{\"save_version\":1,\"population\":1.5,\"money\":0.0,\"map\":{\"seed\":-5,\"radius\":4}," +
                "\"owned_tiles\":[{\"q\":0,\"r\":0},{\"q\":1,\"r\":-1}],\"resources\":[],\"facilities\":[]," +
                "\"settings\":{\"auto_expand\":false,\"auto_place\":false}}"));
        }

        [Test]
        public void Write_AfterPlaying_RestoresSameState()
        {
            MapConfig config = TestMapConfigs.Default();
            HexWorld world = HexWorld.CreateNew(77, config);
            for (int q = 1; q <= 3; q++)
            {
                Assert.That(world.TryClaim(new HexCoord(q, 0)), Is.True);
            }

            var economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 1234.5678901234567d, 0.1d + 0.2d);

            string json = PlayerDataSerializer.Write(PlayerSaveData.Capture(world, economy));

            Assert.That(PlayerDataSerializer.TryRead($"{{\"data\":{json}}}", out PlayerSaveData loaded), Is.True);
            HexWorld restored = HexWorld.Restore(loaded.Seed, loaded.Radius, loaded.OwnedTiles, config);
            Assert.That(restored.Seed, Is.EqualTo(77));
            Assert.That(restored.Radius, Is.EqualTo(5).And.EqualTo(world.Radius));
            Assert.That(restored.OwnedTiles, Is.EquivalentTo(world.OwnedTiles));
            Assert.That(loaded.Population, Is.EqualTo(economy.Population));
            Assert.That(loaded.Money, Is.EqualTo(economy.Money));
        }

        private static void AssertRejected(string body)
        {
            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData), Is.False);
            Assert.That(saveData, Is.Null);
        }
    }
}
