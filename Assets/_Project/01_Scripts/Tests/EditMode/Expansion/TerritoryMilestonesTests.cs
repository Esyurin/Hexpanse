using System;
using System.Collections.Generic;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Expansion
{
    public sealed class TerritoryMilestonesTests
    {
        private static readonly HexCoord s_east = new(1, 0);
        private static readonly HexCoord s_farEast = new(2, 0);

        private static List<int> Listen(HexWorld world, params int[] tileCounts)
        {
            var reached = new List<int>();
            new TerritoryMilestones(world, new MilestoneConfig(tileCounts)).Reached += reached.Add;
            return reached;
        }

        [Test]
        public void Reached_EachMilestone_RaisedOnceWhenCountIsMet()
        {
            HexWorld world = HexWorld.CreateNew(12345, TestMapConfigs.Default());
            List<int> reached = Listen(world, 2, 4);

            world.TryClaim(s_east);
            Assert.That(reached, Is.EqualTo(new[] { 2 }));

            world.TryClaim(s_farEast);
            Assert.That(reached, Is.EqualTo(new[] { 2 }));

            world.TryClaim(new HexCoord(0, 1));
            Assert.That(reached, Is.EqualTo(new[] { 2, 4 }));
        }

        [Test]
        public void Reached_RejectedClaim_NotRaised()
        {
            HexWorld world = HexWorld.CreateNew(12345, TestMapConfigs.Default());
            List<int> reached = Listen(world, 1, 2);

            Assert.That(world.TryClaim(s_farEast), Is.False);
            Assert.That(reached, Is.Empty);
        }

        [Test]
        public void Reached_RetakingLostTile_NotRaisedAgain()
        {
            HexWorld world = HexWorld.CreateNew(12345, TestMapConfigs.Default());
            List<int> reached = Listen(world, 2);

            world.TryClaim(s_east);
            Assert.That(world.TryLose(s_east, 0), Is.True);
            Assert.That(world.TryCapture(s_east), Is.True);

            Assert.That(reached, Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void Reached_RestoredTerritoryAlreadyAtMilestone_NotRaisedAgain()
        {
            HexWorld world = HexWorld.Restore(12345, 4, new[] { HexCoord.Zero, s_east }, TestMapConfigs.Default());
            List<int> reached = Listen(world, 2);

            world.TryClaim(s_farEast);
            Assert.That(reached, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(-1, 5)]
        [TestCase(25, 25)]
        [TestCase(50, 25)]
        public void Config_NotPositiveOrNotIncreasing_Throws(params int[] tileCounts)
        {
            Assert.Throws<ArgumentException>(() => new MilestoneConfig(tileCounts));
        }
    }
}
