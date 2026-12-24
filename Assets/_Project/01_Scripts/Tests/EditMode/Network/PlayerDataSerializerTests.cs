using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Achievements;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Festivals;
using Hexpanse.Domain.Map;
using Hexpanse.Domain.Rivals;
using Hexpanse.Network;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Economy;
using Hexpanse.Tests.EditMode.Facilities;
using Hexpanse.Tests.EditMode.Festivals;
using Hexpanse.Tests.EditMode.Map;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class PlayerDataSerializerTests
    {
        private const string ValidBody =
            "{\"data\":{\"save_version\":1,\"population\":12.5,\"money\":3,\"map\":{\"seed\":-2147483648,\"radius\":5}," +
            "\"owned_tiles\":[{\"q\":0,\"r\":0},{\"q\":-1,\"r\":1}],\"resources\":[{\"q\":-1,\"r\":1,\"level\":2}],\"facilities\":[{\"type\":\"mine\",\"q\":3,\"r\":-2}],\"settings\":{\"auto_expand\":true,\"auto_place\":true}},\"offline_seconds\":10}";

        private static NationFestival CreateFestival(NationEconomy economy, NationCapital capital)
        {
            return new NationFestival(economy, capital, TestFestivals.DefaultConfig(), default);
        }

        private static AutoExpansion CreateAutoExpansion(HexWorld world, NationEconomy economy, bool isEnabled)
        {
            var expansion = new TerritoryExpansion(world, economy, new ExpansionConfig(20d, 1.9d));
            return new AutoExpansion(world, economy, expansion, _ => 0, () => true, isEnabled);
        }

        private static TerritoryInfluence CreateInfluence(HexWorld world, NationFacilities facilities, NationCapital capital)
        {
            var influence = new TerritoryInfluence(world, new InfluenceConfig(60d, 2d, 1d, 0d, 0d, 0d, 1d, 1d, 0.25d, 0.5d), facilities, capital, Array.Empty<TileInfluence>());
            influence.Advance(48d);
            return influence;
        }

        private static RivalNations CreateRivals(HexWorld world)
        {
            return new RivalNations(world, new RivalConfig(2, 8, 30d, 90), Array.Empty<RivalTerritory>(), _ => 0);
        }

        [Test]
        public void TryRead_WithoutRivals_HasNoRival()
        {
            Assert.That(PlayerDataSerializer.TryRead(ValidBody, out PlayerSaveData saveData, out _), Is.True);

            Assert.That(saveData.Rivals, Is.Empty);
        }

        [TestCase("[null]")]
        [TestCase("[{\"capital\":{\"q\":8,\"r\":0}}]")]
        [TestCase("[{\"capital\":{\"q\":8,\"r\":0},\"tiles\":[null]}]")]
        public void TryRead_WithBrokenRivals_ReturnsFalse(string rivals)
        {
            AssertRejected(ValidBody.Replace(",\"settings\"", $",\"rivals\":{rivals},\"settings\""));
        }

        [Test]
        public void TryRead_WithoutInfluence_HasNoInfluencedTile()
        {
            Assert.That(PlayerDataSerializer.TryRead(ValidBody, out PlayerSaveData saveData, out _), Is.True);

            Assert.That(saveData.InfluencedTiles, Is.Empty);
        }

        [Test]
        public void TryRead_WithValidBody_ReadsEveryValue()
        {
            Assert.That(PlayerDataSerializer.TryRead(ValidBody, out PlayerSaveData saveData, out _), Is.True);

            Assert.That(saveData.Seed, Is.EqualTo(int.MinValue));
            Assert.That(saveData.Radius, Is.EqualTo(5));
            Assert.That(saveData.OwnedTiles, Is.EqualTo(new[] { HexCoord.Zero, new HexCoord(-1, 1) }));
            Assert.That(saveData.Population, Is.EqualTo(12.5d));
            Assert.That(saveData.Money, Is.EqualTo(3d));
            DevelopedTile developed = saveData.DevelopedTiles.Single();
            Assert.That((developed.Coord, developed.Level), Is.EqualTo((new HexCoord(-1, 1), 2)));
            PlacedFacility facility = saveData.PlacedFacilities.Single();
            Assert.That((facility.Coord, facility.Kind), Is.EqualTo((new HexCoord(3, -2), FacilityKind.Mine)));
            Assert.That(saveData.IsAutoPlaceEnabled, Is.True);
            Assert.That(saveData.IsAutoExpandEnabled, Is.True);
            Assert.That(saveData.IsAutoDevelopEnabled, Is.False);
        }

        // OfflineIncome VS-001 S-06 / AC-003
        [TestCase(10)]
        [TestCase(-5)]
        public void TryRead_WithOfflineSeconds_ReadsValueAsIs(int offlineSeconds)
        {
            string body = ValidBody.Replace("\"offline_seconds\":10", $"\"offline_seconds\":{offlineSeconds}");

            Assert.That(PlayerDataSerializer.TryRead(body, out _, out int actual), Is.True);
            Assert.That(actual, Is.EqualTo(offlineSeconds));
        }

        [Test]
        public void TryRead_WithMaximumSeed_ReadsSeed()
        {
            string body = ValidBody.Replace("-2147483648", "2147483647");

            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData, out _), Is.True);
            Assert.That(saveData.Seed, Is.EqualTo(int.MaxValue));
        }

        [TestCase("\"save_version\":1,", "")]
        [TestCase("\"population\":12.5,", "")]
        [TestCase("\"money\":3,", "")]
        [TestCase("\"seed\":-2147483648,", "")]
        [TestCase(",\"radius\":5", "")]
        [TestCase("\"map\":{\"seed\":-2147483648,\"radius\":5},", "")]
        [TestCase(",\"owned_tiles\":[{\"q\":0,\"r\":0},{\"q\":-1,\"r\":1}]", "")]
        [TestCase(",\"resources\":[{\"q\":-1,\"r\":1,\"level\":2}]", "")]
        [TestCase("[{\"q\":-1,\"r\":1,\"level\":2}]", "null")]
        [TestCase("{\"q\":-1,\"r\":1,\"level\":2}", "null")]
        [TestCase("\"q\":-1,\"r\":1,\"level\":2", "\"r\":1,\"level\":2")]
        [TestCase("\"q\":-1,\"r\":1,\"level\":2", "\"q\":-1,\"level\":2")]
        [TestCase(",\"level\":2", "")]
        [TestCase("\"level\":2", "\"level\":1.5")]
        [TestCase("{\"q\":-1,\"r\":1}", "{\"q\":-1}")]
        [TestCase("{\"q\":-1,\"r\":1}", "null")]
        [TestCase(",\"facilities\":[{\"type\":\"mine\",\"q\":3,\"r\":-2}]", "")]
        [TestCase("[{\"type\":\"mine\",\"q\":3,\"r\":-2}]", "null")]
        [TestCase("[{\"type\":\"mine\",\"q\":3,\"r\":-2}]", "\"x\"")]
        [TestCase("{\"type\":\"mine\",\"q\":3,\"r\":-2}", "null")]
        [TestCase("\"type\":\"mine\",", "")]
        [TestCase("\"type\":\"mine\"", "\"type\":\"castle\"")]
        [TestCase("\"q\":3,", "")]
        [TestCase(",\"r\":-2", "")]
        [TestCase(",\"settings\":{\"auto_expand\":true,\"auto_place\":true}", "")]
        [TestCase("{\"auto_expand\":true,\"auto_place\":true}", "null")]
        [TestCase(",\"auto_place\":true", "")]
        [TestCase("\"auto_place\":true", "\"auto_place\":null")]
        [TestCase("\"auto_place\":true", "\"auto_place\":\"x\"")]
        [TestCase("\"auto_place\":true", "\"auto_place\":[]")]
        [TestCase("\"auto_expand\":true,", "")]
        [TestCase("\"auto_expand\":true", "\"auto_expand\":null")]
        [TestCase("\"auto_expand\":true", "\"auto_expand\":\"x\"")]
        [TestCase("\"auto_expand\":true", "\"auto_expand\":[]")]
        [TestCase("12.5", "null")]
        [TestCase("{\"seed\":-2147483648,\"radius\":5}", "null")]
        [TestCase("[{\"q\":0,\"r\":0},{\"q\":-1,\"r\":1}]", "null")]
        [TestCase("\"save_version\":1", "\"save_version\":2")]
        [TestCase(",\"offline_seconds\":10", "")]
        [TestCase("\"offline_seconds\":10", "\"offline_seconds\":null")]
        [TestCase("\"offline_seconds\":10", "\"offline_seconds\":\"x\"")]
        [TestCase("\"offline_seconds\":10", "\"offline_seconds\":[]")]
        [TestCase("-2147483648", "2147483648")]
        [TestCase("-2147483648", "99999999999999999999")]
        public void TryRead_WithBrokenField_ReturnsFalse(string original, string replacement)
        {
            Assert.That(ValidBody, Does.Contain(original));

            AssertRejected(ValidBody.Replace(original, replacement));
        }

        [TestCase("{\"data\":{},\"offline_seconds\":0}")]
        [TestCase("{\"data\":null}")]
        [TestCase("{}")]
        [TestCase("[]")]
        [TestCase("null")]
        [TestCase("")]
        [TestCase("<html></html>")]
        [TestCase("{\"data\":{\"save_version\":1")]
        public void TryRead_WithUnreadableBody_ReturnsFalse(string body)
        {
            AssertRejected(body);
        }

        [Test]
        public void TryRead_WithoutFestival_HasNeverHeldOne()
        {
            Assert.That(PlayerDataSerializer.TryRead(ValidBody, out PlayerSaveData saveData, out _), Is.True);

            Assert.That((saveData.Festival.HeldCount, saveData.Festival.RemainingSeconds), Is.EqualTo((0, 0d)));
        }

        [Test]
        public void Write_WithFestival_RestoresCountAndRemainingSeconds()
        {
            var saveData = new PlayerSaveData(7, 4, new[] { HexCoord.Zero }, 0d, 0d, Array.Empty<MaterialAmount>(), 1, Array.Empty<DevelopedTile>(), Array.Empty<PlacedFacility>(),
                Array.Empty<TileInfluence>(), Array.Empty<RivalTerritory>(), Array.Empty<HexCoord>(), new FestivalRecord(3, 120.5d), Array.Empty<AchievementRecord>(), false, false, false, false);

            string json = PlayerDataSerializer.Write(saveData);

            Assert.That(PlayerDataSerializer.TryRead($"{{\"data\":{json},\"offline_seconds\":0}}", out PlayerSaveData loaded, out _), Is.True);
            Assert.That((loaded.Festival.HeldCount, loaded.Festival.RemainingSeconds), Is.EqualTo((3, 120.5d)));
        }

        private static NationAchievements CreateAchievements(
            HexWorld world, NationEconomy economy, ResourceDevelopment development, NationCapital capital, NationFacilities facilities)
        {
            TerritoryInfluence influence = CreateInfluence(world, facilities, capital);
            var defense = new TerritoryDefense(world, influence, economy.Materials, new DefenseConfig(100, 300d, new[] { new MaterialAmount(MaterialKind.Wood, 1d) }));
            var events = new TileEvents(
                world, economy, facilities, new TileEventConfig(60d, 30d, 20d, 20d, 0d, 1, new RebellionConfig(0d, 10, 60d)), _ => 0, () => 0d);
            return new NationAchievements(
                new AchievementConfig(Array.Empty<KeyValuePair<AchievementKind, double[]>>()), Array.Empty<AchievementRecord>(),
                world, economy, development, capital, facilities, CreateFestival(economy, capital), defense, events);
        }

        // 나중에 없앤 업적이 저장돼 있어도 게임은 이어진다.
        [Test]
        public void TryRead_WithUnknownAchievement_SkipsIt()
        {
            string body = ValidBody.Replace("\"settings\"", "\"achievements\":[{\"id\":\"removed\",\"value\":3},{\"id\":\"clicks\",\"value\":7}],\"settings\"");

            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData, out _), Is.True);

            Assert.That(saveData.Achievements.Select(record => (record.Kind, record.Value)), Is.EqualTo(new[] { (AchievementKind.Clicks, 7d) }));
        }

        [Test]
        public void TryRead_WithoutAchievements_HasNoRecord()
        {
            Assert.That(PlayerDataSerializer.TryRead(ValidBody, out PlayerSaveData saveData, out _), Is.True);

            Assert.That(saveData.Achievements, Is.Empty);
        }

        [Test]
        public void Write_WithRebels_RestoresTilesAndOmitsEmptyList()
        {
            HexCoord[] rebelTiles = { new(2, 0), new(3, -1) };
            PlayerSaveData CreateSave(IReadOnlyList<HexCoord> rebels)
            {
                return new PlayerSaveData(7, 4, new[] { HexCoord.Zero }, 0d, 0d, Array.Empty<MaterialAmount>(), 1, Array.Empty<DevelopedTile>(), Array.Empty<PlacedFacility>(),
                    Array.Empty<TileInfluence>(), Array.Empty<RivalTerritory>(), rebels, default, Array.Empty<AchievementRecord>(), false, false, false, false);
            }

            string json = PlayerDataSerializer.Write(CreateSave(rebelTiles));

            Assert.That(PlayerDataSerializer.TryRead($"{{\"data\":{json},\"offline_seconds\":0}}", out PlayerSaveData loaded, out _), Is.True);
            Assert.That(loaded.RebelTiles, Is.EqualTo(rebelTiles));
            Assert.That(PlayerDataSerializer.Write(CreateSave(Array.Empty<HexCoord>())), Does.Not.Contain("rebels"));
        }

        [Test]
        public void TryRead_WithoutRebels_HasNoRebelTile()
        {
            Assert.That(PlayerDataSerializer.TryRead(ValidBody, out PlayerSaveData saveData, out _), Is.True);

            Assert.That(saveData.RebelTiles, Is.Empty);
        }

        // AutoExpand VS-002 S-04 / AC-008, EC-005
        [TestCase(false, true, false, false)]
        [TestCase(true, false, false, false)]
        [TestCase(false, false, true, false)]
        [TestCase(false, false, false, true)]
        public void Write_WithSettings_RestoresEachSetting(bool isAutoPlaceEnabled, bool isAutoExpandEnabled, bool isAutoDevelopEnabled, bool isAutoConstructEnabled)
        {
            var saveData = new PlayerSaveData(7, 4, new[] { HexCoord.Zero }, 0d, 0d, Array.Empty<MaterialAmount>(), 1, Array.Empty<DevelopedTile>(), Array.Empty<PlacedFacility>(),
                Array.Empty<TileInfluence>(), Array.Empty<RivalTerritory>(), Array.Empty<HexCoord>(), default, Array.Empty<AchievementRecord>(), isAutoPlaceEnabled, isAutoExpandEnabled, isAutoDevelopEnabled, isAutoConstructEnabled);

            string json = PlayerDataSerializer.Write(saveData);

            Assert.That(PlayerDataSerializer.TryRead($"{{\"data\":{json},\"offline_seconds\":0}}", out PlayerSaveData loaded, out _), Is.True);
            Assert.That(loaded.IsAutoPlaceEnabled, Is.EqualTo(isAutoPlaceEnabled));
            Assert.That(loaded.IsAutoExpandEnabled, Is.EqualTo(isAutoExpandEnabled));
            Assert.That(loaded.IsAutoDevelopEnabled, Is.EqualTo(isAutoDevelopEnabled));
            Assert.That(loaded.IsAutoConstructEnabled, Is.EqualTo(isAutoConstructEnabled));
        }

        [Test]
        public void Write_WithSaveData_FollowsSaveFormat()
        {
            var saveData = new PlayerSaveData(-5, 4, new[] { HexCoord.Zero, new HexCoord(1, -1) }, 1.5d, 0d,
                new[] { new MaterialAmount(MaterialKind.Wheat, 12.5d), new MaterialAmount(MaterialKind.Iron, 4d), new MaterialAmount(MaterialKind.Knowledge, 7d) }, 3,
                new[] { new DevelopedTile(new HexCoord(1, -1), 2) },
                new[] { new PlacedFacility(new HexCoord(0, 1), FacilityKind.Farm), new PlacedFacility(new HexCoord(-1, 0), FacilityKind.Market) },
                new[] { new TileInfluence(new HexCoord(2, -1), 0.25d), new TileInfluence(new HexCoord(1, -1), 0d, 120d) },
                new[] { new RivalTerritory(new HexCoord(8, 0), new[] { new HexCoord(8, 0), new HexCoord(7, 0) }) }, new[] { new HexCoord(3, 0) }, new FestivalRecord(2, 45.5d),
                new[] { new AchievementRecord(AchievementKind.Clicks, 12d), new AchievementRecord(AchievementKind.Farms, 1d) }, true, false, true, true);

            Assert.That(PlayerDataSerializer.Write(saveData), Is.EqualTo(
                "{\"save_version\":1,\"population\":1.5,\"money\":0.0,\"capital_level\":3,\"wheat\":12.5,\"iron\":4.0,\"wood\":0.0,\"stone\":0.0,\"fish\":0.0,\"leather\":0.0,\"tools\":0.0,\"knowledge\":7.0,\"map\":{\"seed\":-5,\"radius\":4}," +
                "\"owned_tiles\":[{\"q\":0,\"r\":0},{\"q\":1,\"r\":-1}],\"resources\":[{\"q\":1,\"r\":-1,\"level\":2}],\"facilities\":[{\"type\":\"farm\",\"q\":0,\"r\":1},{\"type\":\"market\",\"q\":-1,\"r\":0}]," +
                "\"influence\":[{\"q\":2,\"r\":-1,\"progress\":0.25},{\"q\":1,\"r\":-1,\"progress\":0.0,\"hold_seconds\":120.0}],\"rivals\":[{\"capital\":{\"q\":8,\"r\":0},\"tiles\":[{\"q\":8,\"r\":0},{\"q\":7,\"r\":0}]}],\"rebels\":[{\"q\":3,\"r\":0}],\"festival\":{\"count\":2,\"remaining_seconds\":45.5},\"achievements\":[{\"id\":\"clicks\",\"value\":12.0},{\"id\":\"farm\",\"value\":1.0}],\"settings\":{\"auto_expand\":false,\"auto_place\":true,\"auto_develop\":true,\"auto_construct\":true}}"));
        }

        [Test]
        public void Write_AfterPlaying_RestoresSameState()
        {
            MapConfig config = TestDevelopmentConfigs.TierByRing();
            HexWorld world = HexWorld.CreateNew(77, config);
            for (int q = 1; q <= 3; q++)
            {
                Assert.That(world.TryClaim(new HexCoord(q, 0)), Is.True);
            }

            var economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 1234.5678901234567d, 2000.1d + 0.2d, TestMaterials.Plenty());

            var development = new ResourceDevelopment(world, economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            Assert.That(development.TryDevelop(new HexCoord(1, 0)), Is.True);
            Assert.That(development.TryDevelop(new HexCoord(1, 0)), Is.True);
            Assert.That(development.TryDevelop(new HexCoord(2, 0)), Is.True);
            NationCapital capital = TestCapitals.CreateFullyUnlocked(economy);
            var facilities = new NationFacilities(world, economy, development, capital, TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            var placement = new FacilityPlacement(facilities, new FacilitySiteSelector(world, development, facilities), _ => 0, () => true, false);
            PlayerSaveData captured = PlayerSaveData.Capture(
                world, economy, development, capital, facilities, CreateInfluence(world, facilities, capital), CreateRivals(world), CreateFestival(economy, capital),
                CreateAchievements(world, economy, development, capital, facilities), placement,
                CreateAutoExpansion(world, economy, false), new AutoDevelopment(world, economy, development, placement, () => true, false),
                new AutoConstruction(world, economy, capital, facilities, placement, () => true, false));
            double capturedMoney = economy.Money;

            // 담은 뒤에 더 개발해도 담은 값은 바뀌지 않는다.
            Assert.That(development.TryDevelop(new HexCoord(2, 0)), Is.True);
            string json = PlayerDataSerializer.Write(captured);

            Assert.That(PlayerDataSerializer.TryRead($"{{\"data\":{json},\"offline_seconds\":0}}", out PlayerSaveData loaded, out _), Is.True);
            HexWorld restored = HexWorld.Restore(loaded.Seed, loaded.Radius, loaded.OwnedTiles, config);
            Assert.That(restored.Seed, Is.EqualTo(77));
            Assert.That(restored.Radius, Is.EqualTo(5).And.EqualTo(world.Radius));
            Assert.That(restored.OwnedTiles, Is.EquivalentTo(world.OwnedTiles));
            Assert.That(loaded.Population, Is.EqualTo(economy.Population));
            Assert.That(loaded.Money, Is.EqualTo(capturedMoney));

            // (3, 0)의 바깥 이웃은 이웃한 내 타일이 하나라 32분, 옆 이웃은 둘이라 16분이 걸린다.
            Assert.That(loaded.InfluencedTiles, Is.EqualTo(captured.InfluencedTiles));
            Assert.That(loaded.Rivals.Select(rival => rival.Capital), Is.EqualTo(world.RivalCapitals));
            Assert.That(loaded.Achievements, Is.EquivalentTo(captured.Achievements).And.Not.Empty);
            Assert.That(loaded.Rivals[0].Tiles, Is.EquivalentTo(world.GetRivalTiles(0)));
            Assert.That(loaded.InfluencedTiles.Single(tile => tile.Coord == new HexCoord(4, 0)).Progress, Is.EqualTo(0.025d).Within(1e-12d));
            Assert.That(loaded.InfluencedTiles.Single(tile => tile.Coord == new HexCoord(3, -1)).Progress, Is.EqualTo(0.05d).Within(1e-12d));

            var restoredEconomy = new NationEconomy(restored, new EconomyConfig(1d, 0.02d), loaded.Population, loaded.Money);
            var restoredDevelopment = new ResourceDevelopment(restored, restoredEconomy, TestDevelopmentConfigs.Default(), loaded.DevelopedTiles);
            Assert.That(restoredDevelopment.GetLevel(new HexCoord(1, 0)), Is.EqualTo(2));
            Assert.That(restoredDevelopment.GetLevel(new HexCoord(2, 0)), Is.EqualTo(1));
            Assert.That(restoredDevelopment.GetDevelopedTiles(), Has.Length.EqualTo(2));
            Assert.That(restoredEconomy.ResourceIncomePerSecond, Is.EqualTo(7d));
        }

        // ResourceDevelopment VS-002 S-07 / EC-007
        [Test]
        public void TryRead_WithEmptyResources_HasNoDevelopedTile()
        {
            string body = ValidBody.Replace("[{\"q\":-1,\"r\":1,\"level\":2}]", "[]");

            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData, out _), Is.True);
            Assert.That(saveData.DevelopedTiles, Is.Empty);
        }

        // Facility VS-003 S-02 / AC-014
        [Test]
        public void Write_WithFacilities_RestoresSameEffects()
        {
            var wood = new HexCoord(2, 0);
            var farm = new HexCoord(0, 1);
            HexWorld world = HexWorld.CreateNew(12345, TestMapConfigs.Default());
            foreach (HexCoord coord in new[] { new HexCoord(1, 0), farm, wood, new HexCoord(2, -1), new HexCoord(3, 0), new HexCoord(0, -1) })
            {
                Assert.That(world.TryClaim(coord), Is.True);
            }

            var economy = new NationEconomy(world, new EconomyConfig(1d, 0.02d), 100d, 5000d, TestMaterials.Plenty());
            var development = new ResourceDevelopment(world, economy, TestDevelopmentConfigs.Default(), Array.Empty<DevelopedTile>());
            NationCapital capital = TestCapitals.CreateFullyUnlocked(economy);
            var facilities = new NationFacilities(world, economy, development, capital, TestFacilityConfigs.Default(), Array.Empty<PlacedFacility>());
            Assert.That(development.TryDevelop(wood), Is.True);
            Assert.That(facilities.TryPlace(FacilityKind.Farm, farm), Is.True);
            Assert.That(facilities.TryPlace(FacilityKind.Temple, new HexCoord(1, 0)), Is.True);
            Assert.That(facilities.TryPlace(FacilityKind.Market, new HexCoord(3, 0)), Is.True);
            Assert.That(facilities.TryPlace(FacilityKind.Mine, new HexCoord(2, -1)), Is.True);
            var placement = new FacilityPlacement(facilities, new FacilitySiteSelector(world, development, facilities), _ => 0, () => true, true);
            PlayerSaveData captured = PlayerSaveData.Capture(
                world, economy, development, capital, facilities, CreateInfluence(world, facilities, capital), CreateRivals(world), CreateFestival(economy, capital),
                CreateAchievements(world, economy, development, capital, facilities), placement,
                CreateAutoExpansion(world, economy, true), new AutoDevelopment(world, economy, development, placement, () => true, true),
                new AutoConstruction(world, economy, capital, facilities, placement, () => false, true));
            string json = PlayerDataSerializer.Write(captured);

            Assert.That(PlayerDataSerializer.TryRead($"{{\"data\":{json},\"offline_seconds\":0}}", out PlayerSaveData loaded, out _), Is.True);
            HexWorld restoredWorld = HexWorld.Restore(loaded.Seed, loaded.Radius, loaded.OwnedTiles, TestMapConfigs.Default());
            var restoredEconomy = new NationEconomy(restoredWorld, new EconomyConfig(1d, 0.02d), loaded.Population, loaded.Money);
            var restoredDevelopment = new ResourceDevelopment(restoredWorld, restoredEconomy, TestDevelopmentConfigs.Default(), loaded.DevelopedTiles);
            var restored = new NationFacilities(restoredWorld, restoredEconomy, restoredDevelopment, TestCapitals.CreateFullyUnlocked(restoredEconomy), TestFacilityConfigs.Default(), loaded.PlacedFacilities);

            Assert.That(loaded.CapitalLevel, Is.EqualTo(11));
            Assert.That(loaded.Materials, Is.EqualTo(economy.Materials.GetAmounts()));
            Assert.That(loaded.GetMaterial(MaterialKind.Wood), Is.EqualTo(1000000d - 30d - 40d));
            Assert.That(loaded.GetMaterial(MaterialKind.Stone), Is.EqualTo(1000000d - 20d - 60d));
            Assert.That(loaded.IsAutoPlaceEnabled, Is.True);
            Assert.That(loaded.IsAutoExpandEnabled, Is.True);
            Assert.That(loaded.IsAutoDevelopEnabled, Is.True);
            Assert.That(loaded.IsAutoConstructEnabled, Is.True);
            Assert.That(restored.GetPlacedFacilities(), Is.EquivalentTo(facilities.GetPlacedFacilities()));
            Assert.That(restoredEconomy.Money, Is.EqualTo(economy.Money));
            Assert.That(restoredEconomy.IncomePerSecond, Is.EqualTo(economy.IncomePerSecond).And.EqualTo(4.55d).Within(1e-9d));
            Assert.That(restoredEconomy.PopulationPerClick, Is.EqualTo(economy.PopulationPerClick).And.EqualTo(3d));
            foreach (FacilityKind kind in Enum.GetValues(typeof(FacilityKind)))
            {
                Assert.That(restored.GetNextCost(kind), Is.EqualTo(facilities.GetNextCost(kind)));
            }

            economy.Advance(1d);
            restoredEconomy.Advance(1d);
            Assert.That(restoredEconomy.Population, Is.EqualTo(economy.Population).And.EqualTo(101d));

            // 담은 뒤에 더 놓아도 담은 값은 바뀌지 않는다.
            Assert.That(facilities.TryPlace(FacilityKind.Farm, new HexCoord(0, -1)), Is.True);
            Assert.That(captured.PlacedFacilities.Count, Is.EqualTo(4));
        }

        // Facility VS-003 S-06 / EC-011
        [Test]
        public void TryRead_WithEmptyFacilities_HasNoFacility()
        {
            string body = ValidBody.Replace("[{\"type\":\"mine\",\"q\":3,\"r\":-2}]", "[]");

            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData, out _), Is.True);
            Assert.That(saveData.PlacedFacilities, Is.Empty);
        }

        // 수도 업그레이드가 없던 때의 저장 데이터도 읽는다.
        [Test]
        public void TryRead_WithoutCapitalLevel_ReadsNull()
        {
            Assert.That(PlayerDataSerializer.TryRead(ValidBody, out PlayerSaveData saveData, out _), Is.True);
            Assert.That(saveData.CapitalLevel, Is.Null);
        }

        [Test]
        public void TryRead_WithCapitalLevel_ReadsLevel()
        {
            string body = ValidBody.Replace("\"money\":3,", "\"money\":3,\"capital_level\":7,");

            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData, out _), Is.True);
            Assert.That(saveData.CapitalLevel, Is.EqualTo(7));
        }

        // 시설 자원이 없던 때의 저장 데이터는 자원 없이 시작한다.
        [Test]
        public void TryRead_WithoutMaterials_ReadsZero()
        {
            Assert.That(PlayerDataSerializer.TryRead(ValidBody, out PlayerSaveData saveData, out _), Is.True);
            Assert.That(saveData.Materials.Select(material => material.Amount), Is.All.Zero);
        }

        [Test]
        public void TryRead_WithMaterials_ReadsAmounts()
        {
            string body = ValidBody.Replace("\"money\":3,", "\"money\":3,\"wheat\":12.5,\"iron\":4,\"tools\":2,");

            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData, out _), Is.True);
            Assert.That(
                (saveData.GetMaterial(MaterialKind.Wheat), saveData.GetMaterial(MaterialKind.Iron), saveData.GetMaterial(MaterialKind.Tools), saveData.GetMaterial(MaterialKind.Fish)),
                Is.EqualTo((12.5d, 4d, 2d, 0d)));
        }

        private static void AssertRejected(string body)
        {
            Assert.That(PlayerDataSerializer.TryRead(body, out PlayerSaveData saveData, out _), Is.False);
            Assert.That(saveData, Is.Null);
        }
    }
}
