using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using Hexpanse.Tests.EditMode.Facilities;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Expansion
{
    public sealed class TerritoryDefenseTests
    {
        private const int RequiredClicks = 3;
        private const double HoldSeconds = 300d;

        private static readonly HexCoord s_target = new(3, 0);
        private static readonly HexCoord s_safe = new(-1, 0);

        private HexWorld _world;
        private TerritoryInfluence _influence;
        private NationMaterials _materials;
        private TerritoryDefense _defense;

        // 표적은 이웃 5칸이 다른 국가의 타일이라 유효 영향력 5 - 1 - 1 = 3, 480초 뒤에 빼앗긴다.
        [SetUp]
        public void SetUp()
        {
            Restore(HexCoord.Zero, new HexCoord(1, 0), new HexCoord(2, 0), s_target, s_safe);
        }

        private void Restore(params HexCoord[] owned)
        {
            _world = HexWorld.Restore(12345, 4, owned, TestFacilityConfigs.BlankMap());
            Assert.That(_world.TryAddRival(new HexCoord(9, 0), s_target.Neighbors().Where(coord => coord != new HexCoord(2, 0))), Is.True);
            CreateDefense();
        }

        private static MaterialAmount[] Costs()
        {
            return new[] { new MaterialAmount(MaterialKind.Wood, 100d), new MaterialAmount(MaterialKind.Iron, 200d) };
        }

        private void CreateDefense(params TileInfluence[] saved)
        {
            var economy = new NationEconomy(_world, new EconomyConfig(1d, 0.02d), 0d, 0d, new NationMaterials(new MaterialAmount(MaterialKind.Wood, 150d), new MaterialAmount(MaterialKind.Iron, 500d)));
            var development = new ResourceDevelopment(_world, economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            var capital = new NationCapital(economy, TestCapitals.DefaultConfig());
            var facilities = new NationFacilities(_world, economy, development, capital, TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            _influence = new TerritoryInfluence(_world, new InfluenceConfig(60d, 2d, 1d, 0d, 0d, 0d, 1d, 1d, 0.25d, 0.5d), facilities, capital, saved);
            _materials = economy.Materials;
            _defense = new TerritoryDefense(_world, _influence, _materials, new DefenseConfig(RequiredClicks, HoldSeconds, Costs()));
        }

        private void Click(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Assert.That(_defense.TryClick(s_target), Is.True);
            }
        }

        [Test]
        public void CopyTilesAtRiskTo_WithStrongerRival_ListsOnlyAttackedTile()
        {
            var tiles = new List<HexCoord> { HexCoord.Zero };

            _influence.CopyTilesAtRiskTo(tiles);

            Assert.That(tiles, Is.EqualTo(new[] { s_target }));
            Assert.That(_influence.GetRemainingSeconds(s_target), Is.EqualTo(480d));
        }

        [Test]
        public void CopyTilesAtRiskTo_WithSeveralTiles_ListsMostUrgentFirst()
        {
            var second = new HexCoord(-3, 0);
            _world = HexWorld.Restore(12345, 4, new[] { HexCoord.Zero, s_target, second }, TestFacilityConfigs.BlankMap());
            Assert.That(_world.TryAddRival(new HexCoord(9, 0), s_target.Neighbors().Take(3).Concat(second.Neighbors())), Is.True);
            CreateDefense();
            var tiles = new List<HexCoord>();

            _influence.CopyTilesAtRiskTo(tiles);

            Assert.That(tiles, Is.EqualTo(new[] { second, s_target }));
        }

        [Test]
        public void TryClick_BeforeRequiredClicks_CountsWithoutRestoring()
        {
            _influence.Advance(240d);

            Click(RequiredClicks - 1);

            Assert.That(_defense.GetClickCount(s_target), Is.EqualTo(RequiredClicks - 1));
            Assert.That(_influence.GetProgress(s_target), Is.EqualTo(0.5d).Within(1e-9d));
            Assert.That(_influence.IsAtRisk(s_target), Is.True);
        }

        [Test]
        public void TryClick_ReachingRequiredClicks_RestoresAndHoldsTile()
        {
            _influence.Advance(240d);

            Click(RequiredClicks);

            Assert.That(_influence.GetProgress(s_target), Is.Zero);
            Assert.That(_influence.GetHoldSeconds(s_target), Is.EqualTo(HoldSeconds));
            Assert.That(_influence.GetRemainingSeconds(s_target), Is.EqualTo(double.PositiveInfinity));
            Assert.That(_influence.IsAtRisk(s_target), Is.False);
            Assert.That(_defense.GetClickCount(s_target), Is.Zero);
            Assert.That(_defense.TryClick(s_target), Is.False);
        }

        [Test]
        public void TryReinforce_OnAttackedTile_SpendsAndHoldsTile()
        {
            _influence.Advance(240d);
            Click(1);
            var defended = new List<HexCoord>();
            _defense.Defended += defended.Add;

            Assert.That(_defense.TryReinforce(s_target), Is.True);

            Assert.That(defended, Is.EqualTo(new[] { s_target }));
            Assert.That((_influence.GetProgress(s_target), _influence.GetHoldSeconds(s_target)), Is.EqualTo((0d, HoldSeconds)));
            Assert.That(_defense.GetClickCount(s_target), Is.Zero);
            Assert.That((_materials.GetAmount(MaterialKind.Wood), _materials.GetAmount(MaterialKind.Iron)), Is.EqualTo((50d, 300d)));

            // 이미 고정한 타일에는 자원을 더 쓰지 않는다.
            Assert.That(_defense.TryReinforce(s_target), Is.False);
            Assert.That(_materials.GetAmount(MaterialKind.Iron), Is.EqualTo(300d));
        }

        [Test]
        public void TryReinforce_WithoutEnoughMaterials_ReturnsFalse()
        {
            Assert.That(_defense.TryReinforce(s_target), Is.True);
            _influence.Advance(HoldSeconds);

            Assert.That(_influence.IsAtRisk(s_target), Is.True);
            Assert.That(_defense.CanReinforce(s_target), Is.False);
            Assert.That(_defense.TryReinforce(s_target), Is.False);
            Assert.That((_materials.GetAmount(MaterialKind.Wood), _materials.GetAmount(MaterialKind.Iron)), Is.EqualTo((50d, 300d)));
        }

        [Test]
        public void TryReinforce_OnSafeTile_ReturnsFalse()
        {
            Assert.That(_defense.CanReinforce(s_safe), Is.False);
            Assert.That(_defense.TryReinforce(s_safe), Is.False);
            Assert.That(_materials.GetAmount(MaterialKind.Iron), Is.EqualTo(500d));
        }

        [Test]
        public void Advance_WhileHeld_KeepsTileUntilHoldEnds()
        {
            Click(RequiredClicks);

            _influence.Advance(HoldSeconds - 1d);
            Assert.That(_influence.GetProgress(s_target), Is.Zero);
            Assert.That(_influence.GetHoldSeconds(s_target), Is.EqualTo(1d));

            _influence.Advance(1d);
            Assert.That(_influence.GetHoldSeconds(s_target), Is.Zero);
            Assert.That(_influence.IsAtRisk(s_target), Is.True);

            _influence.Advance(481d);
            Assert.That(_world.IsOwned(s_target), Is.False);
        }

        [Test]
        public void TryClick_OnSafeTile_ReturnsFalse()
        {
            Assert.That(_defense.TryClick(s_safe), Is.False);
            Assert.That(_defense.TryClick(new HexCoord(4, 0)), Is.False);
            Assert.That(_defense.GetClickCount(s_safe), Is.Zero);
        }

        [Test]
        public void TileLost_WithClicks_ForgetsClicks()
        {
            Click(1);

            _influence.Advance(481d);

            Assert.That(_world.IsOwned(s_target), Is.False);
            Assert.That(_defense.GetClickCount(s_target), Is.Zero);
        }

        [Test]
        public void CopyTo_WithHeldTile_RestoresHold()
        {
            Click(RequiredClicks);
            _influence.Advance(100d);
            var saved = new List<TileInfluence>();
            _influence.CopyTo(saved);

            CreateDefense(saved.ToArray());

            Assert.That(_influence.GetHoldSeconds(s_target), Is.EqualTo(200d));
            Assert.That(_influence.IsAtRisk(s_target), Is.False);
        }

        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Restore_WithInvalidHold_IgnoresIt(double holdSeconds)
        {
            CreateDefense(new TileInfluence(s_target, 0d, holdSeconds));

            Assert.That(_influence.GetHoldSeconds(s_target), Is.Zero);
        }

        [Test]
        public void Restore_WithHoldOnUnownedTile_IgnoresIt()
        {
            CreateDefense(new TileInfluence(new HexCoord(4, 0), 0d, 100d));

            Assert.That(_influence.GetHoldSeconds(new HexCoord(4, 0)), Is.Zero);
        }

        [TestCase(0, 300d, "requiredClicks")]
        [TestCase(100, 0d, "holdSeconds")]
        [TestCase(100, double.NaN, "holdSeconds")]
        [TestCase(100, double.PositiveInfinity, "holdSeconds")]
        public void CreateConfig_WithInvalidValue_Throws(int requiredClicks, double holdSeconds, string expectedParamName)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new DefenseConfig(requiredClicks, holdSeconds, Costs()));

            Assert.That(exception.ParamName, Is.EqualTo(expectedParamName));
        }
    }
}
