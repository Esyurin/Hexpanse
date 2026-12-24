using System;
using System.Linq;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Economy
{
    public sealed class NationMaterialsTests
    {
        private static MaterialAmount Wheat(double amount)
        {
            return new MaterialAmount(MaterialKind.Wheat, amount);
        }

        private static MaterialAmount Iron(double amount)
        {
            return new MaterialAmount(MaterialKind.Iron, amount);
        }

        [Test]
        public void New_WithoutAmounts_StartsEmpty()
        {
            var materials = new NationMaterials();

            Assert.That(materials.GetAmounts().Select(material => material.Amount), Is.All.Zero);
        }

        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void New_WithInvalidAmount_Throws(double amount)
        {
            Assert.Throws<ArgumentException>(() => new NationMaterials(new MaterialAmount(MaterialKind.Tools, amount)));
        }

        [Test]
        public void TrySpend_WithEveryMaterial_SpendsThemOnce()
        {
            var materials = new NationMaterials(Wheat(10d), Iron(20d));
            int changedCount = 0;
            materials.Changed += () => changedCount++;

            Assert.That(materials.TrySpend(new[] { Wheat(10d), Iron(5d) }), Is.True);

            Assert.That(materials.GetAmount(MaterialKind.Wheat), Is.Zero);
            Assert.That(materials.GetAmount(MaterialKind.Iron), Is.EqualTo(15d));
            Assert.That(changedCount, Is.EqualTo(1));
        }

        // 하나만 모자라도 다른 자원까지 쓰지 않는다.
        [Test]
        public void TrySpend_WithoutOneMaterial_ChangesNothing()
        {
            var materials = new NationMaterials(Wheat(10d), Iron(20d));
            materials.Changed += () => Assert.Fail("쓰지 않았으면 알리지 않는다");

            Assert.That(materials.TrySpend(new[] { Wheat(10d), Iron(20.1d) }), Is.False);

            Assert.That(materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(10d));
            Assert.That(materials.GetAmount(MaterialKind.Iron), Is.EqualTo(20d));
        }

        [Test]
        public void Advance_AddsOutputOfElapsedTime()
        {
            HexWorld world = HexWorld.CreateNew(1, TestFacilityConfigs.BlankMap());
            var economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 0d, 0d, new NationMaterials(Wheat(5d)));
            economy.SetFacilityEffects(new FacilityEffects(0d, 0d, 0d, 0d, new[] { Wheat(1.5d), Iron(2d) }));

            economy.Advance(10d);

            Assert.That(economy.Materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(20d));
            Assert.That(economy.Materials.GetAmount(MaterialKind.Iron), Is.EqualTo(20d));
        }

        [Test]
        public void Earn_AddsAmount()
        {
            var materials = new NationMaterials(Wheat(1d), Iron(2d));

            materials.Earn(MaterialKind.Iron, 3d);

            Assert.That(materials.GetAmount(MaterialKind.Wheat), Is.EqualTo(1d));
            Assert.That(materials.GetAmount(MaterialKind.Iron), Is.EqualTo(5d));
        }
    }
}
