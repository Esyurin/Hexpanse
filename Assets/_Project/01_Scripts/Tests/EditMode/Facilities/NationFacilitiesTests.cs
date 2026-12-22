using System;
using System.Collections.Generic;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Development;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    public sealed class NationFacilitiesTests
    {
        private const int Seed = 12345;

        private static readonly HexCoord s_east = new(1, 0);
        private static readonly HexCoord s_southEast = new(0, 1);
        private static readonly HexCoord s_west = new(-1, 0);

        private HexWorld _world;
        private NationEconomy _economy;
        private NationFacilities _facilities;

        private void Start(double population, double money, params HexCoord[] owned)
        {
            Start(TestFacilityConfigs.BlankMap(), population, money, owned);
        }

        private void Start(MapConfig map, double population, double money, params HexCoord[] owned)
        {
            _world = HexWorld.CreateNew(Seed, map);
            foreach (HexCoord coord in owned)
            {
                Assert.That(_world.TryClaim(coord), Is.True);
            }

            _economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), population, money);
            _facilities = new NationFacilities(_world, _economy, TestFacilityConfigs.Default());
        }

        private void PlaceFarms(params HexCoord[] coords)
        {
            foreach (HexCoord coord in coords)
            {
                Assert.That(_facilities.TryPlace(FacilityKind.Farm, coord), Is.True);
            }
        }

        // VS-001 S-03 / AC-001, EC-001
        [Test]
        public void TryPlace_SpendsGrowingCostOfThatKind()
        {
            Start(0d, 250d, s_east, s_southEast);

            PlaceFarms(s_east);
            Assert.That(_economy.Money, Is.EqualTo(150d));
            PlaceFarms(s_southEast);

            Assert.That(_economy.Money, Is.EqualTo(0d));
            Assert.That(_facilities.GetNextCost(FacilityKind.Farm), Is.EqualTo(225d));
            Assert.That(_facilities.GetNextCost(FacilityKind.Temple), Is.EqualTo(200d));
        }

        // VS-001 S-03 / AC-001
        [Test]
        public void TryPlace_WithoutEnoughMoney_ChangesNothing()
        {
            Start(0d, 99.9d, s_east);

            Assert.That(_facilities.CanPurchase(FacilityKind.Farm), Is.False);
            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_east), Is.False);
            Assert.That(_economy.Money, Is.EqualTo(99.9d));
            Assert.That(_facilities.TryGetFacility(s_east, out _), Is.False);
        }

        // VS-001 S-04 / AC-002. 소유하지 않은 타일, 수도, 시설이 있는 타일, 지도 밖.
        [TestCase(-1, 0)]
        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(9, 0)]
        public void TryPlace_OnUnavailableTile_ChangesNothing(int q, int r)
        {
            Start(0d, 100000d, s_east, s_southEast);
            PlaceFarms(s_east);
            double money = _economy.Money;

            Assert.That(_facilities.TryPlace(FacilityKind.Farm, new HexCoord(q, r)), Is.False);
            Assert.That(_economy.Money, Is.EqualTo(money));
            Assert.That(_facilities.GetPlaceableTiles(), Is.EquivalentTo(new[] { s_southEast }));
        }

        // VS-001 S-04 / AC-002
        [Test]
        public void TryPlace_OnResourceTile_ChangesNothingEvenIfDeveloped()
        {
            Start(TestDevelopmentConfigs.TierByRing(), 0d, 100000d, s_east);
            var development = new ResourceDevelopment(_world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());

            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_east), Is.False);
            Assert.That(development.TryDevelop(s_east), Is.True);
            double money = _economy.Money;
            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_east), Is.False);

            Assert.That(_economy.Money, Is.EqualTo(money));
            Assert.That(_facilities.GetPlaceableTiles(), Is.Empty);
            Assert.That(_facilities.CanPurchase(FacilityKind.Farm), Is.False);
        }

        private static IEnumerable<TestCaseData> FarmLayouts()
        {
            yield return new TestCaseData(new[] { s_east, s_west }, 2d).SetName("Farms_Apart");
            yield return new TestCaseData(new[] { s_east, s_southEast }, 2.5d).SetName("Farms_Adjacent");
            yield return new TestCaseData(new[] { s_east, s_southEast, new HexCoord(1, 1) }, 4.5d).SetName("Farms_MutuallyAdjacent");
        }

        // VS-001 S-05 / AC-003
        [TestCaseSource(nameof(FarmLayouts))]
        public void Farms_GrowPopulationWithNeighborBonus(HexCoord[] farms, double expectedGrowth)
        {
            Start(0d, 100000d, farms);
            PlaceFarms(farms);

            _economy.Advance(1d);

            Assert.That(_economy.Population, Is.EqualTo(expectedGrowth).Within(1e-9d));
        }

        // VS-001 S-07 / AC-008, EC-005
        [Test]
        public void TryPlace_AfterAdvance_AppliesEffectOnlyFromThenOn()
        {
            Start(100d, 98d, s_east);

            _economy.Advance(1d);
            PlaceFarms(s_east);
            Assert.That((_economy.Population, _economy.Money), Is.EqualTo((100d, 0d)));

            _economy.Advance(1d);
            Assert.That(_economy.Population, Is.EqualTo(101d));
            Assert.That(_economy.Money, Is.EqualTo(2.01d).Within(1e-9d));
        }

        // VS-001 S-08 / AC-019
        [Test]
        public void TryPlace_NotifiesOnceAfterStateChanges()
        {
            Start(0d, 100d, s_east);
            var notified = new List<string>();
            _economy.MoneyChanged += _ => notified.Add("money");
            _facilities.FacilityPlaced += coord =>
            {
                Assert.That(coord, Is.EqualTo(s_east));
                Assert.That(_facilities.TryGetFacility(coord, out FacilityKind kind), Is.True);
                Assert.That(kind, Is.EqualTo(FacilityKind.Farm));
                Assert.That(_economy.Money, Is.EqualTo(0d));
                Assert.That(_facilities.GetNextCost(FacilityKind.Farm), Is.EqualTo(150d));
                notified.Add("placed");
            };

            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_east), Is.True);
            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_east), Is.False);

            Assert.That(notified, Is.EqualTo(new[] { "money", "placed" }));
        }
    }
}
