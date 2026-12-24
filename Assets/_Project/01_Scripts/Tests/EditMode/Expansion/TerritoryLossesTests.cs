using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Expansion
{
    public sealed class TerritoryLossesTests
    {
        private static readonly HexCoord s_east = new(1, 0);
        private static readonly HexCoord s_west = new(-1, 0);

        private HexWorld _world;
        private TerritoryLosses _losses;
        private int _changedCount;

        [SetUp]
        public void SetUp()
        {
            _world = HexWorld.Restore(12345, 4, new[] { HexCoord.Zero, s_east, s_west }, TestFacilityConfigs.BlankMap());
            _losses = new TerritoryLosses(_world);
            _changedCount = 0;
            _losses.Changed += () => _changedCount++;
        }

        [Test]
        public void TryTakeLatest_AfterSeveralLosses_ReturnsMostRecentFirst()
        {
            _world.TryLose(s_east, HexWorld.Rebels);
            _world.TryLose(s_west, HexWorld.Rebels);
            Assert.That(_losses.Count, Is.EqualTo(2));

            Assert.That(_losses.TryTakeLatest(out HexCoord first), Is.True);
            Assert.That(_losses.TryTakeLatest(out HexCoord second), Is.True);

            Assert.That(new[] { first, second }, Is.EqualTo(new[] { s_west, s_east }));
            Assert.That(_losses.Count, Is.Zero);
            Assert.That(_changedCount, Is.EqualTo(4));
        }

        [Test]
        public void TryTakeLatest_WithoutLosses_ReturnsFalseWithoutNotifying()
        {
            Assert.That(_losses.TryTakeLatest(out _), Is.False);
            Assert.That(_changedCount, Is.Zero);
        }

        [Test]
        public void Count_WhenLostTileIsRecaptured_DropsOnlyThatTile()
        {
            _world.TryLose(s_east, HexWorld.Rebels);
            _world.TryLose(s_west, HexWorld.Rebels);

            Assert.That(_world.TryCapture(s_west), Is.True);

            Assert.That(_losses.Count, Is.EqualTo(1));
            Assert.That(_losses.TryTakeLatest(out HexCoord coord), Is.True);
            Assert.That(coord, Is.EqualTo(s_east));
        }

        [Test]
        public void Changed_WhenClaimingTileThatWasNeverLost_IsNotRaised()
        {
            Assert.That(_world.TryClaim(new HexCoord(0, 1)), Is.True);

            Assert.That(_changedCount, Is.Zero);
        }

        [Test]
        public void Clear_WithLosses_RemovesAllAndNotifiesOnce()
        {
            _world.TryLose(s_east, HexWorld.Rebels);
            _world.TryLose(s_west, HexWorld.Rebels);
            _changedCount = 0;

            _losses.Clear();
            _losses.Clear();

            Assert.That(_losses.Count, Is.Zero);
            Assert.That(_changedCount, Is.EqualTo(1));
        }
    }
}
