using System;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Economy
{
    public sealed class NationMaterialsTests
    {
        [Test]
        public void New_WithoutAmounts_StartsEmpty()
        {
            var materials = new NationMaterials();

            Assert.That(materials.GetAmount(MaterialKind.Wheat), Is.Zero);
            Assert.That(materials.GetAmount(MaterialKind.Iron), Is.Zero);
        }

        [TestCase(-1d, 0d, "wheat")]
        [TestCase(double.NaN, 0d, "wheat")]
        [TestCase(0d, -1d, "iron")]
        [TestCase(0d, double.PositiveInfinity, "iron")]
        public void New_WithInvalidAmount_Throws(double wheat, double iron, string paramName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new NationMaterials(wheat, iron));
            Assert.That(exception.ParamName, Is.EqualTo(paramName));
        }

        [Test]
        public void TrySpend_UsesOnlyThatKind()
        {
            var materials = new NationMaterials(10d, 20d);
            int changedCount = 0;
            materials.Changed += () => changedCount++;

            Assert.That(materials.TrySpend(MaterialKind.Wheat, 10.1d), Is.False);
            Assert.That(changedCount, Is.Zero);
            Assert.That(materials.TrySpend(MaterialKind.Wheat, 10d), Is.True);

            Assert.That(materials.GetAmount(MaterialKind.Wheat), Is.Zero);
            Assert.That(materials.GetAmount(MaterialKind.Iron), Is.EqualTo(20d));
            Assert.That(changedCount, Is.EqualTo(1));
        }

        [Test]
        public void Advance_AddsOutputOfElapsedTime()
        {
            HexWorld world = HexWorld.CreateNew(1, TestFacilityConfigs.BlankMap());
            var economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 0d, 0d, new NationMaterials(5d, 0d));
            economy.SetFacilityEffects(new FacilityEffects(0d, 0d, 0d, 0d, 1.5d, 2d));

            economy.Advance(10d);

            Assert.That(economy.Materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(20d));
            Assert.That(economy.Materials.GetAmount(MaterialKind.Iron), Is.EqualTo(20d));
        }

        [Test]
        public void Earn_AddsAmount()
        {
            var materials = new NationMaterials(1d, 2d);

            materials.Earn(MaterialKind.Iron, 3d);

            Assert.That(materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(1d));
            Assert.That(materials.GetAmount(MaterialKind.Iron), Is.EqualTo(5d));
        }
    }
}
