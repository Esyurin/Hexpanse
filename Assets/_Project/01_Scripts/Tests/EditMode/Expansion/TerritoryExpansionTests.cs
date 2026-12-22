using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Expansion
{
    public class TerritoryExpansionTests
    {
        private const int Seed = 12345;

        private static readonly HexCoord s_firstTile = new(1, 0);
        private static readonly HexCoord s_secondTile = new(2, 0);
        private static readonly HexCoord s_thirdTile = new(3, 0);

        private HexWorld _world;
        private NationEconomy _economy;
        private TerritoryExpansion _expansion;

        private void StartNew(double population = 0d, double money = 0d)
        {
            Connect(HexWorld.CreateNew(Seed, TestMapConfigs.Default()), population, money);
        }

        private void Restore(int savedRadius, IEnumerable<HexCoord> owned, double population)
        {
            Connect(HexWorld.Restore(Seed, savedRadius, owned, TestMapConfigs.Default()), population, 0d);
        }

        private void Connect(HexWorld world, double population, double money)
        {
            _world = world;
            _economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), population, money);
            _expansion = new TerritoryExpansion(world, _economy, new ExpansionConfig(20d, 1.9d));
        }

        private void ClickCapital(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _economy.TryClickTile(HexCoord.Zero);
            }
        }

        // 수도에서 가까운 순서로 고른 이어진 영토.
        private static IEnumerable<HexCoord> Territory(int tileCount)
        {
            return HexCoord.Range(HexCoord.Zero, 4)
                .OrderBy(coord => coord.DistanceTo(HexCoord.Zero))
                .Take(tileCount);
        }

        // VS-001 S-02 / AC-001
        [TestCase(1, 20.0d)]
        [TestCase(2, 74.6d)]
        [TestCase(3, 161.3d)]
        [TestCase(10, 1588.7d)]
        [TestCase(40, 22128.1d)]
        public void RequiredPopulation_FollowsOwnedTileCount(int tileCount, double expected)
        {
            Restore(4, Territory(tileCount), 0d);

            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(tileCount));
            Assert.That(_expansion.RequiredPopulation, Is.EqualTo(expected).Within(0.05d));
        }

        // VS-001 S-03 / AC-002
        [Test]
        public void RequiredPopulation_UsesInjectedConfig()
        {
            HexWorld world = HexWorld.Restore(Seed, 4, Territory(3), TestMapConfigs.Default());
            var economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d));
            var expansion = new TerritoryExpansion(world, economy, new ExpansionConfig(5d, 1d));

            Assert.That(expansion.RequiredPopulation, Is.EqualTo(15d).Within(1e-9d));
        }

        // VS-002 S-02, S-03 / FR-008, AC-010, AC-014
        [TestCase(1, 0d, 20d)]
        [TestCase(1, 19d, 1d)]
        [TestCase(1, 20d, 0d)]
        [TestCase(1, 75d, 0d)]
        [TestCase(2, 20d, 54.6d)]
        [TestCase(3, 100d, 61.3d)]
        [TestCase(3, 200d, 0d)]
        [TestCase(10, 100d, 1488.7d)]
        public void RemainingPopulation_IsShortfallAndNeverNegative(int tileCount, double population, double expected)
        {
            Restore(4, Territory(tileCount), population);

            Assert.That(_expansion.RemainingPopulation, Is.EqualTo(expected).Within(0.05d));
        }

        // VS-001 S-04 / AC-003, EC-001
        [Test]
        public void TryExpand_SucceedsOnlyFromRequiredPopulation()
        {
            StartNew();
            ClickCapital(19);

            Assert.That(_expansion.TryExpand(s_firstTile), Is.False);
            Assert.That(_economy.Population, Is.EqualTo(19d));
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(1));

            ClickCapital(1);

            Assert.That(_expansion.TryExpand(s_firstTile), Is.True);
            Assert.That(_economy.Population, Is.EqualTo(20d));
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(2));
        }

        // VS-001 S-05 / AC-004
        [Test]
        public void TryExpand_ClaimsOneTileWithoutSpending()
        {
            StartNew(20d, 50d);

            Assert.That(_expansion.TryExpand(s_firstTile), Is.True);

            Assert.That(_economy.Population, Is.EqualTo(20d));
            Assert.That(_economy.Money, Is.EqualTo(50d));
            Assert.That(_world.OwnedTiles, Is.EquivalentTo(new[] { HexCoord.Zero, s_firstTile }));
        }

        // VS-001 S-06 / AC-005. 비인접, 지도 밖, 이미 소유한 타일.
        [TestCase(3, 0)]
        [TestCase(9, 0)]
        [TestCase(0, 0)]
        public void TryExpand_RejectsTileThatIsNotExpandable(int q, int r)
        {
            StartNew(1000d);

            Assert.That(_expansion.TryExpand(new HexCoord(q, r)), Is.False);
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(1));
        }

        // VS-001 S-07 / AC-006, EC-002
        [Test]
        public void TryExpand_ContinuesUntilPopulationIsBelowRequirement()
        {
            StartNew(75d);

            Assert.That(_expansion.TryExpand(s_firstTile), Is.True);
            Assert.That(_expansion.TryExpand(s_secondTile), Is.True);
            Assert.That(_expansion.TryExpand(s_thirdTile), Is.False);
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(3));
        }

        // VS-001 S-08 / AC-007
        [Test]
        public void GetClaimableTiles_IsEmptyBelowRequirement()
        {
            StartNew(19d);

            Assert.That(_expansion.GetClaimableTiles(), Is.Empty);
        }

        // VS-001 S-08 / AC-007
        [Test]
        public void GetClaimableTiles_MatchesCapitalNeighborsAtRequirement()
        {
            StartNew(20d);

            Assert.That(_expansion.GetClaimableTiles(), Is.EquivalentTo(HexCoord.Ring(HexCoord.Zero, 1)));
        }

        // VS-001 S-08 / AC-007, EC-004
        [Test]
        public void GetClaimableTiles_MatchesMapAfterRingAdded()
        {
            Restore(4, new[] { HexCoord.Zero, s_firstTile, s_secondTile }, 300d);
            Assert.That(_world.Radius, Is.EqualTo(4));

            Assert.That(_expansion.TryExpand(s_thirdTile), Is.True);

            Assert.That(_world.Radius, Is.EqualTo(5));
            Assert.That(_expansion.GetClaimableTiles().Count, Is.EqualTo(12));
            Assert.That(_expansion.GetClaimableTiles(), Is.EquivalentTo(_world.GetExpandableTiles()));
        }

        // VS-001 S-08 / AC-010, EC-003
        [TestCase(200d, 10)]
        [TestCase(100d, 0)]
        public void GetClaimableTiles_FollowsRestoredState(double population, int expectedCount)
        {
            Restore(4, new[] { HexCoord.Zero, s_firstTile, s_secondTile }, population);

            Assert.That(_expansion.GetClaimableTiles().Count, Is.EqualTo(expectedCount));
        }

        // VS-001 S-08 / AC-014, EC-008
        [Test]
        public void Restore_WithTerritoryAboveRequirement_KeepsTilesAndBlocksExpansion()
        {
            Restore(5, Territory(10), 100d);

            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(10));
            Assert.That(_expansion.CanExpand, Is.False);
            Assert.That(_expansion.GetClaimableTiles(), Is.Empty);
        }

        // VS-001 S-09
        [Test]
        public void Changed_IsRaisedWhenPopulationOrTerritoryChanges()
        {
            StartNew(20d);
            int count = 0;
            _expansion.Changed += () => count++;

            ClickCapital(1);
            Assert.That(count, Is.EqualTo(1));

            _expansion.TryExpand(s_firstTile);
            Assert.That(count, Is.EqualTo(2));

            Assert.That(_expansion.TryExpand(s_secondTile), Is.False);
            Assert.That(count, Is.EqualTo(2));
        }

        // Facility VS-001 S-11 / AC-020, EC-006
        [Test]
        public void ClaimableTilesChanged_IsRaisedOnlyWhenConditionOrTerritoryChanges()
        {
            StartNew();
            _economy.SetFacilityEffects(new FacilityEffects(1d, 0d, 0d, 0d));
            int changedCount = 0;
            var claimableChangedAt = new List<double>();
            _expansion.Changed += () => changedCount++;
            _expansion.ClaimableTilesChanged += () => claimableChangedAt.Add(_economy.Population);

            for (int i = 0; i < 25; i++)
            {
                _economy.Advance(1d);
            }

            Assert.That(changedCount, Is.EqualTo(25));
            Assert.That(claimableChangedAt, Is.EqualTo(new[] { 20d }));
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(1));

            Assert.That(_expansion.TryExpand(s_firstTile), Is.True);
            Assert.That(claimableChangedAt, Is.EqualTo(new[] { 20d, 25d }));
        }
    }
}
