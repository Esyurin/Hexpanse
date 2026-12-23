using Hexpanse.Domain.Economy;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Economy
{
    public sealed class GameSpeedTests
    {
        [Test]
        public void SelectNext_FromNormal_VisitsEveryMultiplierAndReturns()
        {
            var speed = new GameSpeed(GameSpeed.Normal);

            foreach (int multiplier in GameSpeed.Multipliers)
            {
                Assert.That(speed.Multiplier, Is.EqualTo(multiplier));
                speed.SelectNext();
            }

            Assert.That(speed.Multiplier, Is.EqualTo(GameSpeed.Normal));
        }

        [TestCase(0)]
        [TestCase(-2)]
        [TestCase(3)]
        [TestCase(1000)]
        public void Constructor_UnknownMultiplier_StartsAtNormal(int multiplier)
        {
            Assert.That(new GameSpeed(multiplier).Multiplier, Is.EqualTo(GameSpeed.Normal));
        }

        [TestCase(1, 0.5d)]
        [TestCase(2, 1d)]
        [TestCase(4, 2d)]
        public void Scale_KnownMultiplier_MultipliesRealSeconds(int multiplier, double expected)
        {
            Assert.That(new GameSpeed(multiplier).Scale(0.5d), Is.EqualTo(expected));
        }
    }
}
