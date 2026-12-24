using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Facilities;
using Hexpanse.Tests.EditMode.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Expansion
{
    // AutoExpand VS-001, VS-002
    public sealed class AutoExpansionTests
    {
        private static readonly HexCoord s_east = new(1, 0);

        private readonly List<int> _candidateCounts = new();
        private HexWorld _world;
        private NationEconomy _economy;
        private TerritoryExpansion _expansion;
        private AutoExpansion _autoExpansion;
        private Func<int, int> _pickIndex;
        private bool _isEnabledAtStart;
        private bool _isUnlocked;

        [SetUp]
        public void SetUp()
        {
            _pickIndex = _ => 0;
            _isEnabledAtStart = false;
            _isUnlocked = true;
        }

        private void Start(MapConfig map, double population, double money = 0d, params HexCoord[] owned)
        {
            _candidateCounts.Clear();
            _world = HexWorld.CreateNew(12345, map);
            foreach (HexCoord coord in owned)
            {
                Assert.That(_world.TryClaim(coord), Is.True);
            }

            _economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), population, money);
            _expansion = new TerritoryExpansion(_world, _economy, new ExpansionConfig(20d, 1.9d));
            _autoExpansion = new AutoExpansion(_world, _economy, _expansion, candidateCount =>
            {
                _candidateCounts.Add(candidateCount);
                return _pickIndex(candidateCount);
            }, () => _isUnlocked, _isEnabledAtStart);
        }

        // 수도와 농장 (1, 0)만 있는 켜진 게임.
        private void StartWithFarm(double population)
        {
            Start(TestFacilityConfigs.BlankMap(), population, 100d, s_east);
            var development = new ResourceDevelopment(_world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            var facilities = new NationFacilities(_world, _economy, development, TestCapitals.CreateFullyUnlocked(_economy), TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            Assert.That(facilities.TryPlace(FacilityKind.Farm, s_east), Is.True);
            _autoExpansion.SetEnabled(true);
        }

        private void ClickCapital(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _economy.TryClickTile(HexCoord.Zero);
            }
        }

        // 뽑기 값을 0부터 바꿔 가며 처음 얻는 타일을 모은다.
        private List<HexCoord> CollectFirstTargets(MapConfig map, int candidateCount)
        {
            var targets = new List<HexCoord>();
            for (int i = 0; i < candidateCount; i++)
            {
                int index = i;
                _pickIndex = _ => index;
                Start(map, 20d);
                _autoExpansion.SetEnabled(true);

                Assert.That(_candidateCounts, Is.EqualTo(new[] { candidateCount }));
                targets.Add(_world.OwnedTiles.Single(coord => coord != HexCoord.Zero));
            }

            return targets;
        }

        // S-02 / AC-001
        [Test]
        public void PopulationReachingRequirement_WhenDisabled_DoesNotExpand()
        {
            Start(TestFacilityConfigs.BlankMap(), 0d);

            ClickCapital(20);

            Assert.That(_autoExpansion.IsEnabled, Is.False);
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(1));
        }

        // S-02 / AC-001, AC-012
        [Test]
        public void PopulationReachingRequirement_WhenEnabled_ExpandsWithoutCost()
        {
            Start(TestFacilityConfigs.BlankMap(), 0d, 10d);
            _autoExpansion.SetEnabled(true);

            ClickCapital(19);
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(1));
            Assert.That(_candidateCounts, Is.Empty);

            ClickCapital(1);
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(2));
            Assert.That(_economy.Population, Is.EqualTo(20d));
            Assert.That(_economy.Money, Is.EqualTo(10d));
        }

        // S-03 / AC-002
        [Test]
        public void ExpandWhileReady_WhenLocked_WaitsUntilUnlocked()
        {
            _isUnlocked = false;
            _isEnabledAtStart = true;
            Start(TestFacilityConfigs.BlankMap(), 1000d);

            _autoExpansion.ExpandWhileReady();
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(1));
            Assert.That(_autoExpansion.IsEnabled, Is.True);

            _isUnlocked = true;
            _autoExpansion.ExpandWhileReady();
            Assert.That(_world.OwnedTiles.Count, Is.GreaterThan(1));
        }

        [Test]
        public void Expand_WithResourceCandidates_PicksOnlyResources()
        {
            List<HexCoord> targets = CollectFirstTargets(TestMapConfigs.Default(), 2);

            Assert.That(targets, Is.EquivalentTo(new[] { new HexCoord(-1, 0), new HexCoord(-1, 1) }));
        }

        // S-03 / AC-002
        [Test]
        public void Expand_WithMixedTiers_TreatsThemEqually()
        {
            var map = new MapConfig(4, new[]
            {
                new ResourceSpawnRule(1, 1, ResourceTier.Tier1, 0.5d, 3),
                new ResourceSpawnRule(1, 1, ResourceTier.Tier3, 0.5d, 3),
            });

            List<HexCoord> targets = CollectFirstTargets(map, HexCoord.DirectionCount);

            Assert.That(targets, Is.EquivalentTo(HexCoord.Zero.Neighbors()));
            Assert.That(targets.Select(GetTier).Distinct(), Is.EquivalentTo(new[] { ResourceTier.Tier1, ResourceTier.Tier3 }));
        }

        private ResourceTier GetTier(HexCoord coord)
        {
            _world.TryGetTile(coord, out ResourceTier tier);
            return tier;
        }

        // S-04 / AC-003
        [Test]
        public void Expand_WithoutResourceCandidates_PicksFromAll()
        {
            List<HexCoord> targets = CollectFirstTargets(TestFacilityConfigs.BlankMap(), HexCoord.DirectionCount);

            Assert.That(targets, Is.EquivalentTo(HexCoord.Zero.Neighbors()));
        }

        // S-05 / AC-004, AC-005
        [Test]
        public void SetEnabled_WhenAlreadyReady_ExpandsUntilNotReady()
        {
            Start(TestFacilityConfigs.BlankMap(), 75d);

            _autoExpansion.SetEnabled(true);
            _autoExpansion.SetEnabled(true);

            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(3));
            Assert.That(_candidateCounts, Has.Count.EqualTo(2));
        }

        // S-06 / AC-004, EC-001
        [Test]
        public void Expand_AcrossRings_KeepsTerritoryConnected()
        {
            Start(TestFacilityConfigs.BlankMap(), 22000d);
            _pickIndex = candidateCount => candidateCount - 1;

            _autoExpansion.SetEnabled(true);

            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(40));
            int farthest = _world.OwnedTiles.Max(coord => coord.DistanceTo(HexCoord.Zero));
            Assert.That(farthest, Is.GreaterThan(4));
            Assert.That(_world.Radius, Is.GreaterThanOrEqualTo(farthest + 2));

            var reached = new HashSet<HexCoord> { HexCoord.Zero };
            var pending = new Queue<HexCoord>(reached);
            while (pending.Count > 0)
            {
                foreach (HexCoord neighbor in pending.Dequeue().Neighbors().Where(_world.IsOwned))
                {
                    if (reached.Add(neighbor))
                    {
                        pending.Enqueue(neighbor);
                    }
                }
            }

            Assert.That(reached, Has.Count.EqualTo(40));
        }

        // S-07 / AC-006
        [Test]
        public void SetEnabled_False_LeavesExpansionToPlayer()
        {
            Start(TestFacilityConfigs.BlankMap(), 0d);
            _autoExpansion.SetEnabled(true);
            _autoExpansion.SetEnabled(false);

            ClickCapital(100);
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(1));

            Assert.That(_expansion.TryExpand(s_east), Is.True);
        }

        // S-08 / AC-011, EC-002
        [TestCase(1)]
        [TestCase(60)]
        public void Advance_LongTime_ExpandsAsFarAsPopulationAllows(int stepCount)
        {
            StartWithFarm(0d);

            for (int i = 0; i < stepCount; i++)
            {
                _economy.Advance(3600d / stepCount);
            }

            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(16));
            Assert.That(_expansion.CanExpand, Is.False);
        }

        // S-11 / AC-011, EC-004
        [Test]
        public void Click_OnTileJustClaimed_CountsAsOwnedTileClick()
        {
            StartWithFarm(74d);
            HexCoord claimed = default;
            _world.TileClaimed += coord => claimed = coord;

            _economy.Advance(1d);
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(3));

            Assert.That(_economy.TryClickTile(claimed), Is.True);
            Assert.That(_economy.Population, Is.EqualTo(76d));
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(3));
        }

        // VS-002 S-02 / AC-005
        [TestCase(true, 3)]
        [TestCase(false, 1)]
        public void Start_WithSavedSetting_ExpandsOnlyWhenRequested(bool isEnabled, int expectedCount)
        {
            _isEnabledAtStart = isEnabled;
            Start(TestFacilityConfigs.BlankMap(), 75d);

            Assert.That(_autoExpansion.IsEnabled, Is.EqualTo(isEnabled));
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(1));

            _autoExpansion.ExpandWhileReady();
            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(expectedCount));
        }

        // VS-002 S-03 / AC-009
        [Test]
        public void SetEnabled_NotifiesOnlyWhenChanged()
        {
            Start(TestFacilityConfigs.BlankMap(), 0d);
            var notified = new List<bool>();
            _autoExpansion.EnabledChanged += () => notified.Add(_autoExpansion.IsEnabled);

            _autoExpansion.SetEnabled(true);
            _autoExpansion.SetEnabled(true);
            _autoExpansion.SetEnabled(false);

            Assert.That(notified, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void ExpandWhileReady_EnclosedByRival_StopsWithoutClaiming()
        {
            Start(TestFacilityConfigs.BlankMap(), 1000d);
            Assert.That(_world.TryAddRival(new HexCoord(5, 0), HexCoord.Zero.Neighbors()), Is.True);

            _autoExpansion.SetEnabled(true);

            Assert.That(_world.OwnedTiles.Count, Is.EqualTo(1));
        }
    }
}
