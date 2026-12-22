using System;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Development;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    // VS-001 S-10 / AC-009
    public sealed class FacilityPlacementTests
    {
        private static readonly HexCoord s_blank = new(1, 0);

        private NationEconomy _economy;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private int _changedCount;

        private void Start(double money, params HexCoord[] owned)
        {
            HexWorld world = HexWorld.CreateNew(12345, TestFacilityConfigs.BlankMap());
            foreach (HexCoord coord in owned)
            {
                Assert.That(world.TryClaim(coord), Is.True);
            }

            _economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 0d, money);
            var development = new ResourceDevelopment(world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _facilities = new NationFacilities(world, _economy, development, TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            _placement = new FacilityPlacement(_facilities);
            _changedCount = 0;
            _placement.Changed += () => _changedCount++;
        }

        [Test]
        public void TryBegin_WhenNotPurchasable_StaysInactive()
        {
            Start(99d, s_blank);
            Assert.That(_placement.TryBegin(FacilityKind.Farm), Is.False);
            Assert.That(_placement.SelectedKind, Is.Null);

            Start(100d);
            Assert.That(_placement.TryBegin(FacilityKind.Farm), Is.False);
            Assert.That(_placement.SelectedKind, Is.Null);
            Assert.That(_changedCount, Is.EqualTo(0));
        }

        [Test]
        public void TryPlace_KeepsSelectionUntilPlaced()
        {
            Start(100d, s_blank);

            Assert.That(_placement.TryPlace(s_blank), Is.False);
            Assert.That(_placement.TryBegin(FacilityKind.Farm), Is.True);
            Assert.That(_placement.TryPlace(HexCoord.Zero), Is.False);
            Assert.That(_placement.SelectedKind, Is.EqualTo(FacilityKind.Farm));
            Assert.That(_economy.Money, Is.EqualTo(100d));
            Assert.That(_changedCount, Is.EqualTo(1));

            Assert.That(_placement.TryPlace(s_blank), Is.True);
            Assert.That(_placement.SelectedKind, Is.Null);
            Assert.That(_facilities.TryGetFacility(s_blank, out _), Is.True);
            Assert.That(_changedCount, Is.EqualTo(2));
        }

        [Test]
        public void Cancel_EndsWithoutSpending()
        {
            Start(100d, s_blank);
            _placement.TryBegin(FacilityKind.Farm);

            _placement.Cancel();
            _placement.Cancel();

            Assert.That(_placement.SelectedKind, Is.Null);
            Assert.That(_economy.Money, Is.EqualTo(100d));
            Assert.That(_changedCount, Is.EqualTo(2));
        }

        [Test]
        public void TryBegin_WithAnotherKind_SwitchesSelection()
        {
            Start(1000d, s_blank);
            _placement.TryBegin(FacilityKind.Farm);

            Assert.That(_placement.TryBegin(FacilityKind.Temple), Is.True);
            Assert.That(_placement.SelectedKind, Is.EqualTo(FacilityKind.Temple));
        }
    }
}
