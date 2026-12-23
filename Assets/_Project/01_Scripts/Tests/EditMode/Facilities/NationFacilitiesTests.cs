using System;
using System.Collections.Generic;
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
    public sealed class NationFacilitiesTests
    {
        private const int Seed = 12345;

        private static readonly HexCoord s_east = new(1, 0);
        private static readonly HexCoord s_southEast = new(0, 1);
        private static readonly HexCoord s_west = new(-1, 0);
        private static readonly HexCoord s_far = new(2, 0);

        // 기본 지도의 나무 (2, 0)과 거기에 이웃한 빈 타일들. (1, 0)도 빈 이웃이다.
        private static readonly HexCoord s_wood = new(2, 0);
        private static readonly HexCoord s_northOfWood = new(2, -1);
        private static readonly HexCoord s_eastOfWood = new(3, 0);

        private HexWorld _world;
        private NationEconomy _economy;
        private ResourceDevelopment _development;
        private NationFacilities _facilities;

        private void Start(double population, double money, params HexCoord[] owned)
        {
            Start(TestFacilityConfigs.BlankMap(), population, money, owned);
        }

        private void Start(MapConfig map, double population, double money, params HexCoord[] owned)
        {
            StartCore(map, TestMaterials.Plenty(), population, money, owned);
        }

        private void StartCore(MapConfig map, NationMaterials materials, double population, double money, HexCoord[] owned)
        {
            _world = HexWorld.CreateNew(Seed, map);
            foreach (HexCoord coord in owned)
            {
                Assert.That(_world.TryClaim(coord), Is.True);
            }

            _economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), population, money, materials);
            _development = new ResourceDevelopment(_world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _facilities = new NationFacilities(_world, _economy, _development, TestCapitals.CreateFullyUnlocked(_economy), TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
        }

        private void Start(NationMaterials materials, double population, double money, params HexCoord[] owned)
        {
            StartCore(TestFacilityConfigs.BlankMap(), materials, population, money, owned);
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

        // 신전의 목재 비용은 30이고 돈과 같은 비율로 늘어난다.
        [Test]
        public void TryPlace_WithMaterialCost_SpendsGrowingMaterial()
        {
            Start(new NationMaterials(new MaterialAmount(MaterialKind.Wood, 75d)), 0d, 500d, s_east, s_southEast);

            Assert.That(_facilities.TryPlace(FacilityKind.Temple, s_east), Is.True);
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wood), Is.EqualTo(45d));
            Assert.That(_facilities.GetNextMaterialCosts(FacilityKind.Temple), Is.EqualTo(new[] { new MaterialAmount(MaterialKind.Wood, 45d) }));
            Assert.That(_facilities.TryPlace(FacilityKind.Temple, s_southEast), Is.True);

            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wood), Is.Zero);
            Assert.That(_economy.Money, Is.Zero);
        }

        [Test]
        public void TryPlace_WithoutEnoughMaterial_ChangesNothing()
        {
            Start(new NationMaterials(new MaterialAmount(MaterialKind.Wood, 29.9d), new MaterialAmount(MaterialKind.Wheat, 1000d)), 0d, 1000d, s_east);

            Assert.That(_facilities.CanPurchase(FacilityKind.Temple), Is.False);
            Assert.That(_facilities.TryPlace(FacilityKind.Temple, s_east), Is.False);
            Assert.That(_economy.Money, Is.EqualTo(1000d));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wood), Is.EqualTo(29.9d));
            Assert.That(_facilities.CanPurchase(FacilityKind.Farm), Is.True);
        }

        // 이웃한 농장은 서로 25%씩 더 만들고, 광산은 이웃이 없어도 철을 만든다.
        [Test]
        public void TryPlace_ProducesMaterialsPerSecond()
        {
            Start(new NationMaterials(new MaterialAmount(MaterialKind.Stone, 60d)), 0d, 100000d, s_east, s_southEast, s_west);
            PlaceFarms(s_east, s_southEast);
            Assert.That(_facilities.TryPlace(FacilityKind.Mine, s_west), Is.True);

            Assert.That(_facilities.CalculateMaterialOutput(FacilityKind.Farm, s_east), Is.EqualTo(1.25d));
            Assert.That(_economy.Materials.GetOutputPerSecond(MaterialKind.Wheat), Is.EqualTo(2.5d));
            Assert.That(_economy.Materials.GetOutputPerSecond(MaterialKind.Iron), Is.EqualTo(1d));
            _economy.Advance(4d);
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(10d));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Iron), Is.EqualTo(4d));
        }

        // 벌목장은 이웃한 나무, 대장간은 광산, 도서관은 신전마다 25%씩 더 만든다. (1, 0)의 이웃에는 나무가 (2, 0)과 (1, -1)에 있다.
        [TestCase(FacilityKind.Lumberyard, 1.5d)]
        [TestCase(FacilityKind.Ranch, 1d)]
        [TestCase(FacilityKind.Smithy, 1.25d)]
        [TestCase(FacilityKind.Library, 1.25d)]
        public void CalculateMaterialOutput_GrowsWithFavoredNeighbors(FacilityKind kind, double expected)
        {
            StartNextToWood(0d, 100000d);
            Assert.That(_world.TryClaim(s_southEast), Is.True);
            Place(FacilityKind.Mine, s_northOfWood);
            Place(FacilityKind.Temple, s_southEast);

            Assert.That(_facilities.CalculateMaterialOutput(kind, s_east), Is.EqualTo(expected));
        }

        // 인구, 돈 수입, 자원이 한꺼번에 늘어난다. 벌목장과 채석장은 자원만 만든다.
        [Test]
        public void TryPlace_LaterFacilities_ApplyEveryEffect()
        {
            Start(100d, 100000d, s_east, s_southEast, s_west, s_far);
            Place(FacilityKind.Lumberyard, s_east);
            Assert.That((_economy.IncomePerSecond, _economy.Materials.GetOutputPerSecond(MaterialKind.Wood)), Is.EqualTo((2d, 1d)));

            Place(FacilityKind.Fishery, s_southEast);
            Place(FacilityKind.Library, s_west);
            Place(FacilityKind.Smithy, s_far);
            Assert.That(_economy.IncomePerSecond, Is.EqualTo(2.1d).Within(1e-9d));

            _economy.Advance(1d);
            Assert.That(_economy.Population, Is.EqualTo(110d).Within(1e-9d));
            Assert.That(_facilities.GetCount(FacilityKind.Fishery), Is.EqualTo(1));
            Assert.That(_facilities.GetCount(FacilityKind.Farm), Is.Zero);
        }

        // 강이나 산으로만 된 지도. 이웃 보너스와 지형 보너스는 더한다.
        [Test]
        public void CalculateOutput_OnRiver_BoostsFarmAndFishery()
        {
            Start(new MapConfig(4, Array.Empty<ResourceSpawnRule>(), new TerrainConfig(1d, 0.5d)), 0d, 100000d, s_east, s_southEast, s_west);
            PlaceFarms(s_east, s_southEast);
            Assert.That(_facilities.TryPlace(FacilityKind.Mine, s_west), Is.True);

            Assert.That(_facilities.CalculateOutput(FacilityKind.Farm, s_east), Is.EqualTo(1.75d));
            Assert.That(_facilities.CalculateMaterialOutput(FacilityKind.Farm, s_east), Is.EqualTo(1.75d));
            Assert.That(_facilities.CalculateMaterialOutput(FacilityKind.Mine, s_west), Is.EqualTo(1d));
            Assert.That(_facilities.CalculateOutput(FacilityKind.Fishery, s_west), Is.EqualTo(7.5d));
        }

        [Test]
        public void CalculateOutput_OnMountain_BoostsMineAndQuarry()
        {
            var rules = new[] { new ResourceSpawnRule(2, 2, ResourceTier.Tier1, 1d, 0) };
            Start(new MapConfig(4, rules, new TerrainConfig(0d, 0d)), 0d, 100000d, s_east, s_far);
            Assert.That(_development.TryDevelop(s_far), Is.True);

            Assert.That(_facilities.CalculateOutput(FacilityKind.Mine, s_east), Is.EqualTo(1d));
            Assert.That(_facilities.CalculateMaterialOutput(FacilityKind.Mine, s_east), Is.EqualTo(2d));
            Assert.That(_facilities.CalculateMaterialOutput(FacilityKind.Quarry, s_east), Is.EqualTo(2d));
            Assert.That(_facilities.CalculateOutput(FacilityKind.Farm, s_east), Is.EqualTo(1d));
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

            Assert.That(_facilities.TryPlace(FacilityKind.Farm, s_east), Is.False);
            Assert.That(_development.TryDevelop(s_east), Is.True);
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

        private void Place(FacilityKind kind, HexCoord coord)
        {
            Assert.That(_facilities.TryPlace(kind, coord), Is.True);
        }

        // 자원은 나무 하나만 소유한다.
        private void StartNextToWood(double population, double money)
        {
            Start(TestMapConfigs.Default(), population, money, s_east, s_wood, s_northOfWood, s_eastOfWood);
            Assert.That(_world.TryGetTile(s_wood, out ResourceTier tier), Is.True);
            Assert.That(tier, Is.EqualTo(ResourceTier.Tier1));
        }

        private static IEnumerable<TestCaseData> TempleLayouts()
        {
            yield return new TestCaseData(new[] { s_far }, 2d).SetName("Temple_AwayFromCapital");
            yield return new TestCaseData(new[] { s_east }, 3d).SetName("Temple_NextToCapital");
            yield return new TestCaseData(new[] { s_east, s_far }, 4d).SetName("Temples_Both");
        }

        // VS-002 S-02 / AC-004
        [TestCaseSource(nameof(TempleLayouts))]
        public void Temples_AddPopulationPerClick(HexCoord[] temples, double expected)
        {
            Start(0d, 100000d, s_east, s_far);
            foreach (HexCoord coord in temples)
            {
                Place(FacilityKind.Temple, coord);
            }

            Assert.That(_economy.TryClickTile(HexCoord.Zero), Is.True);
            Assert.That(_economy.Population, Is.EqualTo(expected));
        }

        // VS-002 S-03 / AC-005
        [Test]
        public void MineAndMarket_RaiseIncomeOfDevelopedNeighbor()
        {
            StartNextToWood(100d, 100000d);
            Assert.That(_development.TryDevelop(s_wood), Is.True);

            Place(FacilityKind.Mine, s_northOfWood);
            Place(FacilityKind.Market, s_eastOfWood);
            Assert.That(_economy.IncomePerSecond, Is.EqualTo(4.55d).Within(1e-9d));

            Place(FacilityKind.Mine, s_east);
            Assert.That(_economy.IncomePerSecond, Is.EqualTo(5.2d).Within(1e-9d));
        }

        // VS-002 S-04 / AC-006, EC-008
        [Test]
        public void MineAndMarket_FollowLaterDevelopment()
        {
            StartNextToWood(100d, 100000d);
            Place(FacilityKind.Mine, s_northOfWood);
            Place(FacilityKind.Market, s_eastOfWood);
            Assert.That(_economy.IncomePerSecond, Is.EqualTo(2.5d).Within(1e-9d));

            Assert.That(_development.TryDevelop(s_wood), Is.True);
            Assert.That(_economy.IncomePerSecond, Is.EqualTo(4.55d).Within(1e-9d));

            Assert.That(_development.TryDevelop(s_wood), Is.True);
            Assert.That(_economy.IncomePerSecond, Is.EqualTo(8.45d).Within(1e-9d));
        }

        // VS-002 S-05 / AC-007
        [Test]
        public void Advance_WithEveryEffect_IsIndependentOfStepCount()
        {
            (double Population, double Money) Run(int stepCount)
            {
                StartNextToWood(100d, 100000d);
                Assert.That(_world.TryClaim(s_southEast), Is.True);
                Assert.That(_development.TryDevelop(s_wood), Is.True);
                Place(FacilityKind.Mine, s_northOfWood);
                Place(FacilityKind.Market, s_eastOfWood);
                Place(FacilityKind.Farm, s_southEast);
                for (int i = 0; i < stepCount; i++)
                {
                    _economy.Advance(100d / stepCount);
                }

                return (_economy.Population, _economy.Money);
            }

            (double Population, double Money) once = Run(1);
            (double Population, double Money) divided = Run(1000);

            Assert.That(divided.Population, Is.EqualTo(once.Population).Within(1e-9d).Percent);
            Assert.That(divided.Money, Is.EqualTo(once.Money).Within(1e-9d).Percent);
        }

        // VS-002 S-06
        [Test]
        public void TryPlace_NotifiesIncomeOnlyWhenItChanges()
        {
            Start(100d, 100000d, s_east, s_far);
            var notified = new List<double>();
            _economy.IncomeChanged += income =>
            {
                Assert.That(_economy.IncomePerSecond, Is.EqualTo(income));
                notified.Add(income);
            };

            Place(FacilityKind.Temple, s_far);
            Assert.That(notified, Is.Empty);

            Place(FacilityKind.Market, s_east);
            Assert.That(notified, Is.EqualTo(new[] { 2.5d }));
        }

        // 이미 시작한 게임에 시설 기록을 복원한다.
        private NationFacilities RestoreFacilities(params PlacedFacility[] placedFacilities)
        {
            return new NationFacilities(_world, _economy, _development, TestCapitals.CreateFullyUnlocked(_economy), TestFacilityConfigs.Default(), placedFacilities);
        }

        // VS-003 S-03
        [Test]
        public void New_WithPlacedFacility_AppliesEffectWithoutSpending()
        {
            Start(0d, 0d, s_east);

            NationFacilities restored = RestoreFacilities(new PlacedFacility(s_east, FacilityKind.Farm));
            _economy.Advance(1d);

            Assert.That(restored.TryGetFacility(s_east, out _), Is.True);
            Assert.That(restored.GetNextCost(FacilityKind.Farm), Is.EqualTo(150d));
            Assert.That(_economy.Population, Is.EqualTo(1d));
            Assert.That(_economy.Money, Is.EqualTo(0.01d).Within(1e-12d));
        }

        // VS-003 S-04 / AC-015. 소유하지 않은 타일, 수도, 정의되지 않은 종류.
        [TestCase(-1, 0, FacilityKind.Farm)]
        [TestCase(0, 0, FacilityKind.Farm)]
        [TestCase(1, 0, (FacilityKind)10)]
        public void New_WithInvalidRecord_Throws(int q, int r, FacilityKind kind)
        {
            Start(0d, 0d, s_east);

            Assert.Throws<ArgumentException>(() => RestoreFacilities(new PlacedFacility(new HexCoord(q, r), kind)));
        }

        // VS-003 S-04 / AC-015. 빈 타일과 자원 타일.
        [TestCase(1, 0)]
        [TestCase(2, 0)]
        public void New_WithDuplicateCoord_Throws(int q, int r)
        {
            StartNextToWood(0d, 0d);
            var coord = new HexCoord(q, r);

            Assert.Throws<ArgumentException>(() => RestoreFacilities(new PlacedFacility(coord, FacilityKind.Farm), new PlacedFacility(coord, FacilityKind.Mine)));
        }

        // VS-003 S-05 / AC-015
        [Test]
        public void New_WithRecordOnResourceTile_DropsOnlyThatRecord()
        {
            StartNextToWood(0d, 7d);

            NationFacilities restored = RestoreFacilities(new PlacedFacility(s_wood, FacilityKind.Farm), new PlacedFacility(s_east, FacilityKind.Temple));

            PlacedFacility[] facilities = restored.GetPlacedFacilities();
            Assert.That(facilities, Has.Length.EqualTo(1));
            Assert.That((facilities[0].Coord, facilities[0].Kind), Is.EqualTo((s_east, FacilityKind.Temple)));
            Assert.That(_economy.Money, Is.EqualTo(7d));
        }

        // VS-005 S-02 / AC-011
        [TestCase(FacilityKind.Farm, 1.25d)]
        [TestCase(FacilityKind.Temple, 2d)]
        [TestCase(FacilityKind.Market, 0.3d)]
        [TestCase(FacilityKind.Mine, 0.5d)]
        [TestCase(FacilityKind.Fishery, 5d)]
        [TestCase(FacilityKind.Ranch, 3.75d)]
        public void CalculateOutput_BeforePlacing_EqualsPlacedOutput(FacilityKind kind, double expected)
        {
            // 농장 (0, 1)과 1단계 나무 (2, 0)이 (1, 0)의 이웃이다.
            Start(TestMapConfigs.Default(), 0d, 100000d, s_east, s_southEast, s_wood);
            Assert.That(_development.TryDevelop(s_wood), Is.True);
            PlaceFarms(s_southEast);
            double money = _economy.Money;

            double preview = _facilities.CalculateOutput(kind, s_east);
            Assert.That(preview, Is.EqualTo(expected).Within(1e-9d));
            Assert.That(_economy.Money, Is.EqualTo(money));
            Assert.That(_facilities.TryGetFacility(s_east, out _), Is.False);

            Assert.That(_facilities.TryPlace(kind, s_east), Is.True);
            Assert.That(_facilities.CalculateOutput(kind, s_east), Is.EqualTo(preview));
        }

        [Test]
        public void TrySell_PlacedFacility_RefundsHalfOfLastCostAndRemovesEffect()
        {
            Start(new NationMaterials(new MaterialAmount(MaterialKind.Wheat, 50d)), 0d, 375d, s_east, s_southEast);
            Assert.That(_facilities.TryPlace(FacilityKind.Lumberyard, s_east), Is.True);
            Assert.That(_facilities.TryPlace(FacilityKind.Lumberyard, s_southEast), Is.True);
            HexCoord? removed = null;
            _facilities.FacilityRemoved += coord => removed = coord;

            // 두 번째 벌목장의 비용은 돈 225, 밀 30이다.
            Assert.That(_facilities.TrySell(s_east), Is.True);

            Assert.That(removed, Is.EqualTo(s_east));
            Assert.That(_economy.Money, Is.EqualTo(112.5d));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(15d));
            Assert.That(_facilities.GetCount(FacilityKind.Lumberyard), Is.EqualTo(1));
            Assert.That(_facilities.CanPlaceAt(s_east), Is.True);
            Assert.That(_economy.Materials.GetOutputPerSecond(MaterialKind.Wood), Is.EqualTo(1d));
        }

        [Test]
        public void TrySell_WithoutFacility_ChangesNothing()
        {
            Start(0d, 100d, s_east);

            Assert.That(_facilities.TrySell(s_east), Is.False);

            Assert.That(_economy.Money, Is.EqualTo(100d));
        }

        [Test]
        public void TileLost_WithFacility_RemovesItWithoutRefund()
        {
            Start(0d, 100d, s_east);
            PlaceFarms(s_east);
            int removedCount = 0;
            _facilities.FacilityRemoved += _ => removedCount++;

            Assert.That(_world.TryLose(s_east, 0), Is.True);

            Assert.That(_facilities.TryGetFacility(s_east, out _), Is.False);
            Assert.That(_economy.Money, Is.Zero);
            Assert.That(removedCount, Is.EqualTo(1));
            _economy.Advance(10d);
            Assert.That(_economy.Population, Is.Zero);
        }
    }
}
