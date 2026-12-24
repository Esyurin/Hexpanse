using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    public sealed class SpecialFacilityTests
    {
        private static readonly HexCoord s_east = new(1, 0);

        private HexWorld _world;
        private NationEconomy _economy;
        private NationCapital _capital;
        private NationFacilities _facilities;

        // (0, 0)부터 (5, 0)까지 한 줄로 이어진 영토.
        [SetUp]
        public void SetUp()
        {
            _world = HexWorld.Restore(12345, 6, Enumerable.Range(0, 6).Select(q => new HexCoord(q, 0)), TestFacilityConfigs.BlankMap());
            MaterialAmount[] materials = Enum.GetValues(typeof(MaterialKind)).Cast<MaterialKind>().Select(kind => new MaterialAmount(kind, 1e6d)).ToArray();
            _economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), 0d, 1e9d, new NationMaterials(materials));
            var development = new ResourceDevelopment(_world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _capital = TestCapitals.CreateFullyUnlocked(_economy);
            _facilities = new NationFacilities(_world, _economy, development, _capital, TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
        }

        private double GetBonus(int q)
        {
            return _facilities.GetInfluenceBonus(new HexCoord(q, 0));
        }

        [Test]
        public void GetInfluenceBonus_WithRange_AppliesOnlyInsideRange()
        {
            Assert.That(_facilities.TryPlace(FacilityKind.Fortress, s_east), Is.True);

            Assert.That(new[] { GetBonus(0), GetBonus(1), GetBonus(2), GetBonus(3) }, Is.EqualTo(new[] { 2d, 2d, 2d, 0d }));
        }

        [Test]
        public void GetInfluenceBonus_WithEveryKind_AddsOverlappingRanges()
        {
            Assert.That(_facilities.TryPlace(FacilityKind.Fortress, s_east), Is.True);
            Assert.That(_facilities.TryPlace(FacilityKind.Lighthouse, new HexCoord(2, 0)), Is.True);
            Assert.That(_facilities.TryPlace(FacilityKind.Pyramid, new HexCoord(5, 0)), Is.True);

            Assert.That(new[] { GetBonus(1), GetBonus(4), GetBonus(6) }, Is.EqualTo(new[] { 3.5d, 1.5d, 0.5d }));
        }

        [TestCase(FacilityKind.Fortress)]
        [TestCase(FacilityKind.Lighthouse)]
        [TestCase(FacilityKind.Pyramid)]
        [TestCase(FacilityKind.Sphinx)]
        [TestCase(FacilityKind.Outpost)]
        [TestCase(FacilityKind.SurveyOffice)]
        [TestCase(FacilityKind.Workshop)]
        [TestCase(FacilityKind.ConstructionOffice)]
        public void TryPlace_SecondSpecialFacility_ReturnsFalse(FacilityKind kind)
        {
            Assert.That(_facilities.CanPurchase(kind), Is.True);
            Assert.That(_facilities.TryPlace(kind, s_east), Is.True);
            double money = _economy.Money;

            Assert.That(_facilities.HasReachedLimit(kind), Is.True);
            Assert.That(_facilities.CanPurchase(kind), Is.False);
            Assert.That(_facilities.TryPlace(kind, new HexCoord(2, 0)), Is.False);
            Assert.That(_economy.Money, Is.EqualTo(money));
        }

        [Test]
        public void TrySell_SpecialFacility_AllowsBuildingAgain()
        {
            Assert.That(_facilities.TryPlace(FacilityKind.Fortress, s_east), Is.True);

            Assert.That(_facilities.TrySell(s_east), Is.True);

            Assert.That(GetBonus(1), Is.Zero);
            Assert.That(_facilities.TryPlace(FacilityKind.Fortress, new HexCoord(3, 0)), Is.True);
        }

        [Test]
        public void HasFacility_FollowsPlacingSellingAndLosing()
        {
            Assert.That(_facilities.HasFacility(FacilityKind.Outpost), Is.False);

            Assert.That(_facilities.TryPlace(FacilityKind.Outpost, s_east), Is.True);
            Assert.That(_facilities.HasFacility(FacilityKind.Outpost), Is.True);
            Assert.That(_facilities.HasFacility(FacilityKind.Workshop), Is.False);

            Assert.That(_facilities.TrySell(s_east), Is.True);
            Assert.That(_facilities.HasFacility(FacilityKind.Outpost), Is.False);
        }

        [Test]
        public void GetInfluenceBonus_WithAutomationFacility_IsZero()
        {
            Assert.That(_facilities.TryPlace(FacilityKind.Outpost, s_east), Is.True);

            Assert.That(GetBonus(1), Is.Zero);
        }

        [Test]
        public void HasReachedLimit_OrdinaryFacility_IsFalse()
        {
            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_east), Is.True);

            Assert.That(_facilities.HasReachedLimit(FacilityKind.Farm), Is.False);
            Assert.That(_facilities.TryPlace(FacilityKind.Farm, new HexCoord(2, 0)), Is.True);
        }

        [Test]
        public void GetEffectiveInfluence_WithFortress_RaisesEmptyTileUpToLimit()
        {
            var config = new InfluenceConfig(60d, 2d, 1d, 0.5d, 0d, 0d, 1d, 1d, 0.25d, 0.5d);
            var influence = new TerritoryInfluence(_world, config, _facilities, _capital, Array.Empty<TileInfluence>());
            var outside = new HexCoord(6, 0);
            Assert.That(influence.GetEffectiveInfluence(outside), Is.EqualTo(1d));

            Assert.That(_facilities.TryPlace(FacilityKind.Fortress, new HexCoord(5, 0)), Is.True);

            Assert.That(influence.GetInfluence(new HexCoord(5, 0)), Is.EqualTo(3.5d));
            Assert.That(influence.GetInfluence(new HexCoord(4, 0)), Is.EqualTo(3d));
            Assert.That(influence.GetEffectiveInfluence(outside), Is.EqualTo(1.5d));
        }

        // 특수 시설만 있으면 태풍을 맞을 시설이 없는 것과 같아 보급이 온다.
        [Test]
        public void Advance_WithOnlySpecialFacility_NeverStartsStorm()
        {
            Assert.That(_facilities.TryPlace(FacilityKind.Fortress, s_east), Is.True);
            var events = new TileEvents(_world, _economy, _facilities, new TileEventConfig(60d, 30d, 20d, 20d, 1d, 3, new RebellionConfig(0d, 1, 60d)), _ => 0, () => 0d);

            events.Advance(60d);

            Assert.That(events.ActiveKind, Is.EqualTo(TileEventKind.Supply));
            Assert.That(_facilities.IsSuspended(s_east), Is.False);
        }
    }
}
