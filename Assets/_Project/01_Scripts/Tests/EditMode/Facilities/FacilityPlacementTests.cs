using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using Hexpanse.Tests.EditMode.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    // VS-001 S-10 / AC-009, VS-004 S-02~S-05 / AC-012
    public sealed class FacilityPlacementTests
    {
        private static readonly HexCoord s_blank = new(1, 0);

        private NationEconomy _economy;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private int _changedCount;
        private int _autoPlaceChangedCount;
        private int _pickedIndex;
        private int _pickCallCount;
        private bool _isAutoPlaceUnlocked;
        private int _candidateCount;

        [SetUp]
        public void SetUp()
        {
            _isAutoPlaceUnlocked = true;
        }

        private int PickIndex(int candidateCount)
        {
            _pickCallCount++;
            _candidateCount = candidateCount;
            return _pickedIndex;
        }

        private void Start(double money, params HexCoord[] owned)
        {
            HexWorld world = HexWorld.CreateNew(12345, TestFacilityConfigs.BlankMap());
            foreach (HexCoord coord in owned)
            {
                Assert.That(world.TryClaim(coord), Is.True);
            }

            _economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 0d, money, TestMaterials.Plenty());
            var development = new ResourceDevelopment(world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _facilities = new NationFacilities(world, _economy, development, TestCapitals.CreateFullyUnlocked(_economy), TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            _placement = new FacilityPlacement(_facilities, new FacilitySiteSelector(world, development, _facilities), PickIndex, () => _isAutoPlaceUnlocked, false);
            _changedCount = 0;
            _autoPlaceChangedCount = 0;
            _pickCallCount = 0;
            _candidateCount = 0;
            _placement.AutoPlaceChanged += () => _autoPlaceChangedCount++;
            _placement.Changed += () => _changedCount++;
        }

        // 배치 안내의 버튼은 자동 배치 옵션과 상관없이 쓸 수 있다.
        [Test]
        public void TryPurchase_WhenAutoPlaceLocked_KeepsManualPlacement()
        {
            _isAutoPlaceUnlocked = false;
            Start(1000d, s_blank);
            _placement.SetAutoPlaceEnabled(true);

            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.True);
            Assert.That(_placement.SelectedKind, Is.EqualTo(FacilityKind.Farm));
            Assert.That(_facilities.GetPlacedFacilities(), Is.Empty);

            Assert.That(_placement.TryPlaceAutomatically(), Is.True);
            Assert.That(_facilities.GetPlacedFacilities().Single().Kind, Is.EqualTo(FacilityKind.Farm));
        }

        [Test]
        public void TryPurchase_WhenNotPurchasable_StaysInactive()
        {
            Start(99d, s_blank);
            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.False);
            Assert.That(_placement.SelectedKind, Is.Null);

            Start(100d);
            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.False);
            Assert.That(_placement.SelectedKind, Is.Null);
            Assert.That(_changedCount, Is.EqualTo(0));
        }

        [Test]
        public void TryPlace_KeepsSelectionUntilPlaced()
        {
            Start(100d, s_blank);

            Assert.That(_placement.TryPlace(s_blank), Is.False);
            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.True);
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
            _placement.TryPurchase(FacilityKind.Farm);

            _placement.Cancel();
            _placement.Cancel();

            Assert.That(_placement.SelectedKind, Is.Null);
            Assert.That(_economy.Money, Is.EqualTo(100d));
            Assert.That(_changedCount, Is.EqualTo(2));
        }

        [Test]
        public void TryPurchase_WithAnotherKind_SwitchesSelection()
        {
            Start(1000d, s_blank);
            _placement.TryPurchase(FacilityKind.Farm);

            Assert.That(_placement.TryPurchase(FacilityKind.Temple), Is.True);
            Assert.That(_placement.SelectedKind, Is.EqualTo(FacilityKind.Temple));
        }

        // VS-004 S-02
        [Test]
        public void TryPlaceAutomatically_EquallyGoodTiles_CanPickEveryOne()
        {
            var placed = new List<HexCoord>();
            for (_pickedIndex = 0; _pickedIndex < 3; _pickedIndex++)
            {
                Start(100d, s_blank, new HexCoord(0, 1), new HexCoord(0, -1));
                _placement.TryPurchase(FacilityKind.Farm);

                Assert.That(_placement.TryPlaceAutomatically(), Is.True);
                Assert.That(_candidateCount, Is.EqualTo(3));
                Assert.That(_placement.SelectedKind, Is.Null);
                Assert.That(_economy.Money, Is.EqualTo(0d));
                placed.Add(_facilities.GetPlacedFacilities().Single().Coord);
            }

            _pickedIndex = 0;
            Assert.That(placed, Is.EquivalentTo(new[] { s_blank, new HexCoord(0, 1), new HexCoord(0, -1) }));
        }

        // VS-004 S-03
        [Test]
        public void TryPurchase_WithAutoPlace_PlacesWithoutSelection()
        {
            Start(100d, s_blank);
            _placement.SetAutoPlaceEnabled(true);

            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.True);
            Assert.That(_facilities.TryGetFacility(s_blank, out _), Is.True);
            Assert.That(_changedCount, Is.EqualTo(0));
        }

        // VS-004 S-03
        [Test]
        public void TryPurchase_WithAutoPlaceDuringSelection_PlacesNewKindAndEnds()
        {
            Start(1000d, s_blank);
            _placement.TryPurchase(FacilityKind.Temple);
            _placement.SetAutoPlaceEnabled(true);

            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.True);
            Assert.That(_facilities.GetPlacedFacilities().Single().Kind, Is.EqualTo(FacilityKind.Farm));
            Assert.That(_placement.SelectedKind, Is.Null);
        }

        // VS-004 S-04
        [Test]
        public void AutoPlace_WhenNotPurchasable_ChangesNothing()
        {
            Start(99d, s_blank);
            _placement.SetAutoPlaceEnabled(true);
            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.False);
            Assert.That(_economy.Money, Is.EqualTo(99d));

            Start(100d);
            _placement.SetAutoPlaceEnabled(true);
            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.False);
            Assert.That(_placement.TryPlaceAutomatically(), Is.False);
            Assert.That(_economy.Money, Is.EqualTo(100d));
            Assert.That(_facilities.GetPlacedFacilities(), Is.Empty);
            Assert.That(_pickCallCount, Is.EqualTo(0));
        }

        // VS-004 S-05
        [Test]
        public void SetAutoPlaceEnabled_KeepsSelectionAndNotifiesOnce()
        {
            Start(100d, s_blank);
            _placement.TryPurchase(FacilityKind.Farm);

            _placement.SetAutoPlaceEnabled(true);
            _placement.SetAutoPlaceEnabled(true);

            Assert.That(_placement.IsAutoPlaceEnabled, Is.True);
            Assert.That(_autoPlaceChangedCount, Is.EqualTo(1));
            Assert.That(_changedCount, Is.EqualTo(1));
            Assert.That(_placement.SelectedKind, Is.EqualTo(FacilityKind.Farm));
        }
    }
}
