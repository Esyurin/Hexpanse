using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Facilities
{
    public sealed class AutoConstructionTests
    {
        private readonly List<FacilityKind> _built = new();
        private HexWorld _world;
        private NationEconomy _economy;
        private NationCapital _capital;
        private NationFacilities _facilities;
        private FacilityPlacement _placement;
        private AutoConstruction _autoConstruction;
        private bool _isUnlocked;

        [SetUp]
        public void SetUp()
        {
            _isUnlocked = true;
        }

        // 인구가 0이라 돈은 직접 주는 만큼만 생긴다. 한 줄로 이어진 빈 타일을 가진다.
        private void Start(double money, bool isEnabled, int tileCount, NationMaterials materials = null, int capitalLevel = 0)
        {
            _built.Clear();
            _world = HexWorld.Restore(12345, 12, Enumerable.Range(0, tileCount + 1).Select(q => new HexCoord(q, 0)), TestFacilityConfigs.BlankMap());
            _economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), 0d, money, materials ?? TestMaterials.Plenty());
            var development = new ResourceDevelopment(_world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _capital = capitalLevel == 0 ? TestCapitals.CreateFullyUnlocked(_economy) : new NationCapital(_economy, TestCapitals.DefaultConfig(), capitalLevel);
            _facilities = new NationFacilities(_world, _economy, development, _capital, TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            _placement = new FacilityPlacement(_facilities, new FacilitySiteSelector(_world, development, _facilities), _ => 0, () => true, true);
            _autoConstruction = new AutoConstruction(_world, _economy, _capital, _facilities, _placement, () => _isUnlocked, isEnabled);
            _facilities.FacilityPlaced += coord =>
            {
                Assert.That(_facilities.TryGetFacility(coord, out FacilityKind kind), Is.True);
                _built.Add(kind);
            };
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void MoneyChanged_WhenDisabledOrLocked_DoesNotBuild(bool isEnabled, bool isUnlocked)
        {
            _isUnlocked = isUnlocked;
            Start(0d, isEnabled, 3);

            _economy.Earn(1000d);

            Assert.That(_built, Is.Empty);
            Assert.That(_economy.Money, Is.EqualTo(1000d));
        }

        [Test]
        public void MoneyChanged_BelowCost_WaitsForEnoughMoney()
        {
            Start(0d, true, 3);

            _economy.Earn(99d);
            Assert.That(_built, Is.Empty);

            _economy.Earn(1d);
            Assert.That(_built, Is.EqualTo(new[] { FacilityKind.Farm }));
            Assert.That(_economy.Money, Is.Zero);
        }

        // 농장 100, 농장 150, 벌목장 150, 신전 200, 농장 225, 벌목장 225 순서로 싸다.
        [Test]
        public void MoneyChanged_BuildsCheapestFirstUntilMoneyRunsOut()
        {
            Start(0d, true, 8);

            _economy.Earn(1050d);

            Assert.That(_built.Take(4), Is.EquivalentTo(new[] { FacilityKind.Farm, FacilityKind.Farm, FacilityKind.Lumberyard, FacilityKind.Temple }));
            Assert.That(_built, Has.Count.EqualTo(6));
            Assert.That(_economy.Money, Is.Zero);
        }

        [Test]
        public void MoneyChanged_WithoutMaterials_SkipsToAffordableKind()
        {
            Start(0d, true, 3, new NationMaterials());

            _economy.Earn(400d);

            Assert.That(_built, Is.EqualTo(new[] { FacilityKind.Farm, FacilityKind.Farm }));
            Assert.That(_economy.Money, Is.EqualTo(150d));
        }

        [Test]
        public void MoneyChanged_BuildsOnlyUnlockedKinds()
        {
            Start(0d, true, 4, null, 1);

            _economy.Earn(1000d);

            Assert.That(_built, Is.Not.Empty.And.All.EqualTo(FacilityKind.Farm));
        }

        // 특수 시설을 살 돈이 넉넉해도 짓지 않고, 빈자리를 다 쓰면 멈춘다.
        [Test]
        public void MoneyChanged_WithPlentyOfMoney_FillsTilesWithoutSpecialFacilities()
        {
            Start(0d, true, 10);

            _economy.Earn(1e9d);

            Assert.That(_built, Has.Count.EqualTo(10));
            Assert.That(_built.Any(kind => _facilities.GetStats(kind).IsSpecial), Is.False);
        }

        [Test]
        public void MoneyChanged_AfterClaimingTile_BuildsOnIt()
        {
            Start(0d, true, 1);
            _economy.Earn(1000d);
            Assert.That(_built, Has.Count.EqualTo(1));

            Assert.That(_world.TryClaim(new HexCoord(2, 0)), Is.True);
            _economy.Earn(1d);

            Assert.That(_built, Has.Count.EqualTo(2));
        }

        [Test]
        public void MoneyChanged_WhilePlacing_WaitsUntilCancelled()
        {
            Start(0d, true, 3);
            _placement.SetAutoPlaceEnabled(false);
            _isUnlocked = false;
            _economy.Earn(100d);
            Assert.That(_placement.TryPurchase(FacilityKind.Farm), Is.True);
            _isUnlocked = true;

            _economy.Earn(1000d);
            Assert.That(_built, Is.Empty);

            _placement.Cancel();
            _economy.Earn(1d);
            Assert.That(_built, Is.Not.Empty);
        }

        [Test]
        public void SetEnabled_WhenAlreadyReady_BuildsAndNotifiesOnce()
        {
            Start(100d, false, 3);
            int changedCount = 0;
            _autoConstruction.EnabledChanged += () => changedCount++;

            _autoConstruction.SetEnabled(true);
            _autoConstruction.SetEnabled(true);

            Assert.That(_built, Is.EqualTo(new[] { FacilityKind.Farm }));
            Assert.That(changedCount, Is.EqualTo(1));
        }

        [Test]
        public void IsBuilding_IsTrueOnlyForAutomaticPlacement()
        {
            Start(0d, false, 3);
            var wasBuilding = new List<bool>();
            _facilities.FacilityPlaced += _ => wasBuilding.Add(_autoConstruction.IsBuilding);
            _economy.Earn(100d);
            Assert.That(_facilities.TryPlace(FacilityKind.Farm, new HexCoord(1, 0)), Is.True);

            _autoConstruction.SetEnabled(true);
            _economy.Earn(150d);

            Assert.That(wasBuilding, Is.EqualTo(new[] { false, true }));
            Assert.That(_autoConstruction.IsBuilding, Is.False);
        }

        // 직접 살 때 돈이 줄었다는 알림에서 자동 건설이 끼어들어도 같은 자리나 이미 쓴 자원을 다시 쓰지 않는다.
        [Test]
        public void TryPurchase_WhileAutoConstructionReacts_KeepsSitesAndMaterialsConsistent()
        {
            _isUnlocked = false;
            Start(2000d, true, 4, new NationMaterials(new MaterialAmount(MaterialKind.Wood, 30d)));
            _isUnlocked = true;

            Assert.That(_placement.TryPurchase(FacilityKind.Temple), Is.True);

            Assert.That(_facilities.GetCount(FacilityKind.Temple), Is.EqualTo(1));
            Assert.That(_facilities.GetCount(FacilityKind.Farm), Is.EqualTo(3));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wood), Is.Zero);
            Assert.That(_economy.Money, Is.EqualTo(2000d - 200d - 100d - 150d - 225d));
        }

        [Test]
        public void TryUpgrade_WhileAutoConstructionReacts_SpendsMaterialsForCapital()
        {
            _isUnlocked = false;
            Start(1000d, true, 4, new NationMaterials(new MaterialAmount(MaterialKind.Wheat, 20d)), 1);
            _isUnlocked = true;

            Assert.That(_capital.TryUpgrade(), Is.True);

            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wheat), Is.Zero);
            Assert.That(_built, Is.Not.Empty.And.All.EqualTo(FacilityKind.Farm));
        }
    }
}
