using System;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Festivals;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Festivals
{
    public sealed class NationFestivalTests
    {
        private static readonly HexCoord s_farm = new(1, 0);

        private NationEconomy _economy;
        private NationFestival _festival;

        // 농장 하나가 초당 인구 1을 만들고, 클릭 한 번에 인구 1이 늘어난다.
        [SetUp]
        public void SetUp()
        {
            Start(TestMaterials.Plenty(), default);
        }

        private void Start(NationMaterials materials, FestivalRecord record)
        {
            HexWorld world = HexWorld.Restore(12345, 4, new[] { HexCoord.Zero, s_farm }, TestFacilityConfigs.BlankMap());
            _economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 0d, 0d, materials);
            var development = new ResourceDevelopment(world, _economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            NationCapital capital = TestCapitals.CreateFullyUnlocked(_economy);
            _ = new NationFacilities(world, _economy, development, capital, TestFacilityConfigs.Default(), new[] { new PlacedFacility(s_farm, FacilityKind.Farm) });
            _festival = new NationFestival(_economy, capital, TestFestivals.DefaultConfig(), record);
        }

        [Test]
        public void TryStart_WithMaterials_SpendsAndBoostsPopulation()
        {
            Start(new NationMaterials(TestFestivals.DefaultCosts()), default);
            int startedCount = 0;
            _festival.Started += () => startedCount++;

            Assert.That(_festival.TryStart(), Is.True);

            Assert.That(startedCount, Is.EqualTo(1));
            Assert.That((_festival.HeldCount, _festival.RemainingSeconds, _festival.IsActive), Is.EqualTo((1, 300d, true)));
            Assert.That(_economy.Materials.GetAmounts().Select(material => material.Amount), Is.All.Zero);
            Assert.That(_economy.PopulationPerClick, Is.EqualTo(1.5d));
            _economy.Advance(10d);
            Assert.That(_economy.Population, Is.EqualTo(15d));
            Assert.That(_festival.RemainingSeconds, Is.EqualTo(290d));
        }

        // 한 번에 반영해도 끝나기 전과 뒤를 나눠 계산한다. 인구 0 → 450 → 550.
        [Test]
        public void Advance_PastEnd_BoostsOnlyFestivalTime()
        {
            Assert.That(_festival.TryStart(), Is.True);

            _economy.Advance(400d);

            Assert.That(_festival.IsActive, Is.False);
            Assert.That(_festival.RemainingSeconds, Is.Zero);
            Assert.That(_economy.Population, Is.EqualTo(550d).Within(1e-9d));
            Assert.That(_economy.Money, Is.EqualTo((225d * 0.02d * 300d) + (500d * 0.02d * 100d)).Within(1e-9d));
            Assert.That(_economy.PopulationPerClick, Is.EqualTo(1d));
        }

        [Test]
        public void TryStart_WhileActive_ReturnsFalse()
        {
            Assert.That(_festival.TryStart(), Is.True);
            double wheat = _economy.Materials.GetAmount(MaterialKind.Wheat);

            Assert.That(_festival.CanStart, Is.False);
            Assert.That(_festival.TryStart(), Is.False);
            Assert.That((_festival.HeldCount, _economy.Materials.GetAmount(MaterialKind.Wheat)), Is.EqualTo((1, wheat)));
        }

        [Test]
        public void GetNextCosts_AfterEachFestival_GrowsByRate()
        {
            for (int i = 0; i < 2; i++)
            {
                Assert.That(_festival.TryStart(), Is.True);
                _economy.Advance(300d);
            }

            Assert.That(_festival.GetNextCosts(), Is.EqualTo(new[]
            {
                new MaterialAmount(MaterialKind.Wheat, 2250d), new MaterialAmount(MaterialKind.Fish, 1350d), new MaterialAmount(MaterialKind.Leather, 675d),
            }));
        }

        [Test]
        public void TryStart_WithoutEnoughMaterials_ReturnsFalse()
        {
            Start(new NationMaterials(new MaterialAmount(MaterialKind.Wheat, 1000d), new MaterialAmount(MaterialKind.Fish, 600d)), default);

            Assert.That(_festival.TryStart(), Is.False);
            Assert.That((_festival.HeldCount, _festival.IsActive), Is.EqualTo((0, false)));
            Assert.That(_economy.Materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(1000d));
        }

        [TestCase(5, false)]
        [TestCase(6, true)]
        public void CanStart_DependsOnCapitalLevel(int level, bool expected)
        {
            var capital = new NationCapital(_economy, TestCapitals.DefaultConfig(), level);
            var festival = new NationFestival(_economy, capital, TestFestivals.DefaultConfig(), default);

            Assert.That((festival.IsUnlocked, festival.CanStart), Is.EqualTo((expected, expected)));
            Assert.That(festival.TryStart(), Is.EqualTo(expected));
        }

        [Test]
        public void Restore_WithActiveFestival_ContinuesRemainingTime()
        {
            Assert.That(_festival.TryStart(), Is.True);
            _economy.Advance(180d);

            Start(TestMaterials.Plenty(), _festival.GetRecord());

            Assert.That((_festival.HeldCount, _festival.RemainingSeconds, _festival.IsActive), Is.EqualTo((1, 120d, true)));
            Assert.That(_economy.PopulationPerClick, Is.EqualTo(1.5d));
            _economy.Advance(120d);
            Assert.That(_economy.Population, Is.EqualTo(180d));
            Assert.That(_festival.IsActive, Is.False);
        }

        [TestCase(-1, 0d)]
        [TestCase(1, -1d)]
        [TestCase(1, double.NaN)]
        [TestCase(1, double.PositiveInfinity)]
        public void Restore_WithInvalidRecord_Throws(int heldCount, double remainingSeconds)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => Start(TestMaterials.Plenty(), new FestivalRecord(heldCount, remainingSeconds)));

            Assert.That(exception.ParamName, Is.EqualTo("record"));
        }

        [TestCase(0, 300d, 0.5d, 1.5d, "unlockLevel")]
        [TestCase(6, 0d, 0.5d, 1.5d, "durationSeconds")]
        [TestCase(6, double.NaN, 0.5d, 1.5d, "durationSeconds")]
        [TestCase(6, 300d, -1d, 1.5d, "populationBonus")]
        [TestCase(6, 300d, 0.5d, 0.5d, "costRate")]
        public void CreateConfig_WithInvalidValue_Throws(int unlockLevel, double durationSeconds, double populationBonus, double costRate, string expectedParamName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new FestivalConfig(unlockLevel, durationSeconds, populationBonus, TestFestivals.DefaultCosts(), costRate));

            Assert.That(exception.ParamName, Is.EqualTo(expectedParamName));
        }

        [Test]
        public void CreateConfig_WithInvalidCosts_Throws()
        {
            foreach (MaterialAmount[] costs in new[]
            {
                Array.Empty<MaterialAmount>(),
                new[] { new MaterialAmount(MaterialKind.Wheat, 0d) },
                new[] { new MaterialAmount(MaterialKind.Wheat, double.NaN) },
                new[] { new MaterialAmount(MaterialKind.Wheat, 1d), new MaterialAmount(MaterialKind.Wheat, 2d) },
            })
            {
                ArgumentException exception = Assert.Throws<ArgumentException>(() => new FestivalConfig(6, 300d, 0.5d, costs, 1.5d));
                Assert.That(exception.ParamName, Is.EqualTo("baseCosts"));
            }
        }
    }
}
