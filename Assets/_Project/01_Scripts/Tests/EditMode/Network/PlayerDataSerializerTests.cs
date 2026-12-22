using Hexpanse.Domain.Map;
using Hexpanse.Network;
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

        private static void AssertRejected(string body)
        {
            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData), Is.False);
            Assert.That(saveData, Is.Null);
        }
    }
}
