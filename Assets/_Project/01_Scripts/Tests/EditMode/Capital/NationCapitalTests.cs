using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Capital
{
    public sealed class NationCapitalTests
    {
        private static readonly HexCoord s_nextToCapital = new(1, 0);
        private static readonly HexCoord s_far = new(2, 0);
        private static readonly HexCoord s_farther = new(3, 0);

        private NationEconomy _economy;
        private NationCapital _capital;
        private NationFacilities _facilities;

        private void Start(double money, int level = NationCapital.StartLevel, params PlacedFacility[] placedFacilities)
        {
            StartWithMaterials(TestMaterials.Plenty(), money, level, placedFacilities);
        }

        private void StartWithMaterials(NationMaterials materials, double money, int level, params PlacedFacility[] placedFacilities)
        {
            HexWorld world = HexWorld.CreateNew(12345, TestFacilityConfigs.BlankMap());
            foreach (HexCoord coord in new[] { s_nextToCapital, s_far, s_farther })
            {
                Assert.That(world.TryClaim(coord), Is.True);
            }

            _economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 0d, money, materials);
            var development = new ResourceDevelopment(world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            _capital = new NationCapital(_economy, TestCapitals.DefaultConfig(), level);
            _facilities = new NationFacilities(world, _economy, development, _capital, TestFacilityConfigs.Default(), placedFacilities);
        }

        private static NationMaterials CreateMaterials(double iron)
        {
            return new NationMaterials(
                new MaterialAmount(MaterialKind.Wheat, 100d), new MaterialAmount(MaterialKind.Wood, 100d),
                new MaterialAmount(MaterialKind.Stone, 100d), new MaterialAmount(MaterialKind.Iron, iron));
        }

        [Test]
        public void New_WithoutLevel_StartsAtFirstLevelWithoutBonus()
        {
            Start(0d);

            Assert.That(_capital.Level, Is.EqualTo(1));
            Assert.That(_capital.PopulationRate, Is.EqualTo(1d));
            Assert.That(_economy.PopulationPerClick, Is.EqualTo(1d));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void New_WithLevelBelowStart_Throws(int level)
        {
            Assert.Throws<ArgumentException>(() => Start(0d, level));
        }

        [TestCase(1, 150d)]
        [TestCase(2, 375d)]
        [TestCase(3, 937.5d)]
        [TestCase(5, 5859.375d)]
        public void NextCost_GrowsByRatePerLevel(int level, double expected)
        {
            Start(0d, level);

            Assert.That(_capital.NextCost, Is.EqualTo(expected));
        }

        [Test]
        public void TryUpgrade_WithExactMoney_SpendsAndRaisesClick()
        {
            Start(150d);

            Assert.That(_capital.CanUpgrade, Is.True);
            Assert.That(_capital.TryUpgrade(), Is.True);

            Assert.That(_capital.Level, Is.EqualTo(2));
            Assert.That(_economy.Money, Is.Zero);
            Assert.That(_economy.PopulationPerClick, Is.EqualTo(1.1d).Within(1e-12d));
        }

        // 쓰던 자원은 레벨마다 1.5배로 늘고, 그 앞 레벨에서 열린 시설이 만드는 자원이 하나씩 더해진다.
        [TestCase(1, 20d)]
        [TestCase(2, 30d, 20d)]
        [TestCase(3, 45d, 30d, 30d)]
        [TestCase(4, 67.5d, 45d, 45d, 30d)]
        [TestCase(8, 341.71875d, 227.8125d, 227.8125d, 151.875d, 202.5d, 202.5d, 180d, 60d)]
        [TestCase(9, 512.578125d, 341.71875d, 341.71875d, 227.8125d, 303.75d, 303.75d, 270d, 90d)]
        public void GetNextMaterialCosts_KeepsEarlierMaterialsAndAddsNewOne(int level, params double[] amounts)
        {
            MaterialKind[] kinds =
            {
                MaterialKind.Wheat, MaterialKind.Wood, MaterialKind.Stone, MaterialKind.Iron,
                MaterialKind.Fish, MaterialKind.Leather, MaterialKind.Tools, MaterialKind.Knowledge,
            };
            Start(0d, level);

            Assert.That(_capital.GetNextMaterialCosts(), Is.EqualTo(amounts.Select((amount, index) => new MaterialAmount(kinds[index], amount))));
        }

        // 자원을 만들 시설이 아직 열리지 않았다면 수도를 더 올릴 수 없다.
        [Test]
        public void GetNextMaterialCosts_EveryLevel_IsProducedByUnlockedFacility()
        {
            for (int level = NationCapital.StartLevel; level <= 12; level++)
            {
                Start(0d, level);

                foreach (MaterialAmount cost in _capital.GetNextMaterialCosts())
                {
                    Assert.That(
                        TestFacilityConfigs.DefaultStats().Any(stats => stats.Material == cost.Kind && stats.UnlockLevel <= level), Is.True, $"{level}레벨의 {cost.Kind}");
                }
            }
        }

        [Test]
        public void GetNextMaterialCosts_BeforeFirstStartLevel_IsEmpty()
        {
            var economy = new NationEconomy(HexWorld.CreateNew(12345, TestFacilityConfigs.BlankMap()), new EconomyConfig(1d, 0.02d), 0d, 0d);
            var config = new CapitalConfig(150d, 2.5d, 0.1d, new[] { new CapitalMaterialCost(MaterialKind.Iron, 5, 30d, 2d) });

            Assert.That(new NationCapital(economy, config).GetNextMaterialCosts(), Is.Empty);
        }

        [Test]
        public void NewConfig_WithSameMaterialTwice_Throws()
        {
            CapitalMaterialCost[] costs = { new(MaterialKind.Iron, 5, 30d, 2d), new(MaterialKind.Iron, 6, 30d, 2d) };

            Assert.That(() => new CapitalConfig(150d, 2.5d, 0.1d, costs), Throws.ArgumentException);
        }

        [Test]
        public void TryUpgrade_WithMaterialCosts_SpendsAll()
        {
            StartWithMaterials(CreateMaterials(iron: 30d), 100000d, 4);

            Assert.That(_capital.TryUpgrade(), Is.True);

            Assert.That(_capital.Level, Is.EqualTo(5));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(32.5d));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wood), Is.EqualTo(55d));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Stone), Is.EqualTo(55d));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Iron), Is.Zero);
        }

        [Test]
        public void TryUpgrade_WithoutEnoughIron_ChangesNothing()
        {
            StartWithMaterials(CreateMaterials(iron: 29.9d), 100000d, 4);

            Assert.That(_capital.CanUpgrade, Is.False);
            Assert.That(_capital.TryUpgrade(), Is.False);

            Assert.That(_capital.Level, Is.EqualTo(4));
            Assert.That(_economy.Money, Is.EqualTo(100000d));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(100d));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Iron), Is.EqualTo(29.9d));
        }

        [Test]
        public void TryUpgrade_WithoutEnoughMoney_ChangesNothing()
        {
            Start(149d);
            _capital.LevelChanged += _ => Assert.Fail("레벨이 오르지 않으면 알리지 않는다");

            Assert.That(_capital.CanUpgrade, Is.False);
            Assert.That(_capital.TryUpgrade(), Is.False);

            Assert.That(_capital.Level, Is.EqualTo(1));
            Assert.That(_economy.Money, Is.EqualTo(149d));
            Assert.That(_economy.PopulationPerClick, Is.EqualTo(1d));
        }

        // 배율은 레벨마다 더한다. 농장 1/초와 수도 옆 신전 +2에도 같은 배율을 곱한다.
        [Test]
        public void TryUpgrade_WithFacilities_RaisesFarmAndTempleOutput()
        {
            Start(100000d, 3, new PlacedFacility(s_far, FacilityKind.Farm), new PlacedFacility(s_nextToCapital, FacilityKind.Temple));
            Assert.That(_economy.PopulationPerClick, Is.EqualTo(3.6d).Within(1e-12d));

            Assert.That(_capital.TryUpgrade(), Is.True);

            Assert.That(_economy.PopulationPerClick, Is.EqualTo(3.9d).Within(1e-12d));
            Assert.That(_facilities.CalculateOutput(FacilityKind.Farm, s_far), Is.EqualTo(1.3d).Within(1e-12d));
            Assert.That(_facilities.CalculateOutput(FacilityKind.Temple, s_nextToCapital), Is.EqualTo(2.6d).Within(1e-12d));
            _economy.Advance(10d);
            Assert.That(_economy.Population, Is.EqualTo(13d).Within(1e-9d));
        }

        // 돈 수입에는 배율을 곱하지 않는다.
        [Test]
        public void GetBaseOutput_AppliesRateOnlyToPopulation()
        {
            Start(0d, 6);

            Assert.That(_facilities.GetBaseOutput(FacilityKind.Farm), Is.EqualTo(1.5d));
            Assert.That(_facilities.GetBaseOutput(FacilityKind.Temple), Is.EqualTo(1.5d));
            Assert.That(_facilities.GetBaseOutput(FacilityKind.Market), Is.EqualTo(0.25d));
            Assert.That(_facilities.GetBaseOutput(FacilityKind.Mine), Is.EqualTo(0.5d));
        }

        [TestCase(1, FacilityKind.Farm)]
        [TestCase(2, FacilityKind.Farm, FacilityKind.Lumberyard, FacilityKind.Temple)]
        [TestCase(3, FacilityKind.Farm, FacilityKind.Lumberyard, FacilityKind.Temple, FacilityKind.Quarry, FacilityKind.Market, FacilityKind.Outpost)]
        [TestCase(4, FacilityKind.Farm, FacilityKind.Lumberyard, FacilityKind.Temple, FacilityKind.Quarry, FacilityKind.Market, FacilityKind.Mine, FacilityKind.Outpost, FacilityKind.SurveyOffice)]
        public void CanPurchase_FollowsCapitalLevel(int level, params FacilityKind[] expected)
        {
            Start(100000d, level);

            IEnumerable<FacilityKind> kinds = Enum.GetValues(typeof(FacilityKind)).Cast<FacilityKind>();
            Assert.That(kinds.Where(_facilities.CanPurchase), Is.EquivalentTo(expected));
        }

        [Test]
        public void TryPlace_WhenLocked_ChangesNothingUntilUpgraded()
        {
            Start(1000d);

            Assert.That(_facilities.TryPlace(FacilityKind.Temple, s_far), Is.False);
            Assert.That(_economy.Money, Is.EqualTo(1000d));

            Assert.That(_capital.TryUpgrade(), Is.True);
            Assert.That(_facilities.TryPlace(FacilityKind.Temple, s_far), Is.True);
        }

        // 해금 레벨이 나중에 올라도 이미 지은 시설은 그대로 일한다.
        [Test]
        public void New_WithLockedFacilityRecord_KeepsFacility()
        {
            Start(0d, 1, new PlacedFacility(s_far, FacilityKind.Mine));

            Assert.That(_facilities.TryGetFacility(s_far, out FacilityKind kind), Is.True);
            Assert.That(kind, Is.EqualTo(FacilityKind.Mine));
            Assert.That(_facilities.IsUnlocked(FacilityKind.Mine), Is.False);
        }

        // 알림을 받은 쪽이 조회하면 모두 새 값이다.
        [Test]
        public void LevelChanged_IsRaisedAfterEveryValueChanged()
        {
            Start(150d, 1, new PlacedFacility(s_far, FacilityKind.Farm));
            var levels = new List<int>();
            _capital.LevelChanged += level =>
            {
                levels.Add(level);
                Assert.That(_economy.Money, Is.Zero);
                Assert.That(_economy.PopulationPerClick, Is.EqualTo(1.1d).Within(1e-12d));
                Assert.That(_facilities.CalculateOutput(FacilityKind.Farm, s_far), Is.EqualTo(1.1d).Within(1e-12d));
                Assert.That(_facilities.IsUnlocked(FacilityKind.Temple), Is.True);
            };

            Assert.That(_capital.TryUpgrade(), Is.True);
            Assert.That(levels, Is.EqualTo(new[] { 2 }));
        }

        [TestCase(0d, 2.5d, 0.1d, "baseCost")]
        [TestCase(double.NaN, 2.5d, 0.1d, "baseCost")]
        [TestCase(double.PositiveInfinity, 2.5d, 0.1d, "baseCost")]
        [TestCase(150d, 0.9d, 0.1d, "costRate")]
        [TestCase(150d, double.NaN, 0.1d, "costRate")]
        [TestCase(150d, 2.5d, -0.1d, "populationBonus")]
        [TestCase(150d, 2.5d, double.NaN, "populationBonus")]
        public void NewConfig_WithInvalidValue_Throws(double baseCost, double costRate, double populationBonus, string paramName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new CapitalConfig(baseCost, costRate, populationBonus, Array.Empty<CapitalMaterialCost>()));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }

        [TestCase(1, 30d, 2d, "startLevel")]
        [TestCase(5, -1d, 2d, "baseCost")]
        [TestCase(5, double.NaN, 2d, "baseCost")]
        [TestCase(5, 30d, 0.9d, "costRate")]
        [TestCase(5, 30d, double.PositiveInfinity, "costRate")]
        public void NewMaterialCost_WithInvalidValue_Throws(int startLevel, double baseCost, double costRate, string paramName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new CapitalMaterialCost(MaterialKind.Iron, startLevel, baseCost, costRate));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }
    }
}
