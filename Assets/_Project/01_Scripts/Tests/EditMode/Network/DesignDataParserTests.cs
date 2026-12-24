using System;
using System.Linq;
using Hexpanse.Domain.Achievements;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
using Hexpanse.Network;
using Hexpanse.Tests.EditMode.Capital;
using Hexpanse.Tests.EditMode.Development;
using Hexpanse.Tests.EditMode.Facilities;
using Hexpanse.Tests.EditMode.Festivals;
using Hexpanse.Tests.EditMode.Map;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Hexpanse.Tests.EditMode.Network
{
    public sealed class DesignDataParserTests
    {
        private static JObject CreateTables()
        {
            return (JObject)JObject.Parse(TestDesignData.ValidBody)["tables"];
        }

        private static JObject GetConstant(JObject tables, string key)
        {
            return (JObject)tables["constants"].Single(row => (string)row["key"] == key);
        }

        private static string ToBody(JObject tables)
        {
            return new JObject { ["version"] = 2, ["tables"] = tables }.ToString();
        }

        private static GameDesignData Read(string body)
        {
            Assert.That(DesignDataParser.TryRead(body, out GameDesignData data, out string error), Is.True, error);
            Assert.That(error, Is.Null);
            return data;
        }

        private static void AssertRejected(string body)
        {
            Assert.That(DesignDataParser.TryRead(body, out GameDesignData data, out string error), Is.False);
            Assert.That(data, Is.Null);
            Assert.That(error, Is.Not.Empty);
        }

        private static void AssertRejected(Action<JObject> change)
        {
            JObject tables = CreateTables();
            change(tables);
            AssertRejected(ToBody(tables));
        }

        [Test]
        public void TryRead_WithConfirmedValues_CreatesConfigs()
        {
            GameDesignData data = Read(TestDesignData.ValidBody);

            Assert.That(data.Map.StartRadius, Is.EqualTo(4));
            Assert.That(data.Map.Rules.Count, Is.EqualTo(6));
            Assert.That(data.Economy.PopulationPerClick, Is.EqualTo(1d));
            Assert.That(data.Economy.IncomePerPopulation, Is.EqualTo(0.02d));
            Assert.That(data.Expansion.PopulationBase, Is.EqualTo(20d));
            Assert.That(data.Expansion.PopulationExponent, Is.EqualTo(1.9d));
            Assert.That((data.Defense.RequiredClicks, data.Defense.HoldSeconds), Is.EqualTo((100, 300d)));
            Assert.That(data.Defense.ReinforceCosts, Is.EqualTo(new[]
            {
                new MaterialAmount(MaterialKind.Wood, 100d), new MaterialAmount(MaterialKind.Stone, 100d), new MaterialAmount(MaterialKind.Iron, 200d),
            }));
            Assert.That((data.Festival.UnlockLevel, data.Festival.DurationSeconds, data.Festival.PopulationBonus, data.Festival.CostRate), Is.EqualTo((6, 300d, 0.5d, 1.5d)));
            Assert.That(data.Festival.BaseCosts, Is.EqualTo(TestFestivals.DefaultCosts()));
            Assert.That((data.Influence.ClaimSeconds, data.Influence.GrowthBase, data.Influence.TileInfluence), Is.EqualTo((60d, 2d, 1d)));
            Assert.That((data.Capital.BaseCost, data.Capital.CostRate, data.Capital.PopulationBonus), Is.EqualTo((150d, 2.5d, 0.1d)));
            Assert.That(data.Capital.MaterialCosts.Select(cost => (cost.Kind, cost.StartLevel, cost.BaseCost, cost.CostRate)),
                Is.EqualTo(TestCapitals.DefaultConfig().MaterialCosts.Select(cost => (cost.Kind, cost.StartLevel, cost.BaseCost, cost.CostRate))));
            RebellionConfig rebellion = data.TileEvents.Rebellion;
            Assert.That((rebellion.Chance, rebellion.MinimumTiles, rebellion.ExpandSeconds), Is.EqualTo((0.15d, 10, 60d)));
            Assert.That(data.OfflineIncome.MaxHours, Is.EqualTo(8d));
            Assert.That(data.OfflineIncome.Efficiency, Is.EqualTo(1d));
            foreach (ResourceLevel expected in TestDevelopmentConfigs.DefaultLevels())
            {
                ResourceLevel actual = data.Development.GetLevel(expected.Tier, expected.Level);
                Assert.That(data.Development.GetMaxLevel(expected.Tier), Is.EqualTo(3));
                Assert.That((actual.Cost, actual.Income), Is.EqualTo((expected.Cost, expected.Income)));
            }
        }

        // ResourceDevelopment VS-001 S-11
        [Test]
        public void TryRead_WithFewerLevels_LowersMaxLevel()
        {
            JObject tables = CreateTables();
            tables["resource_levels"][2].Remove();

            GameDesignData data = Read(ToBody(tables));

            Assert.That(data.Development.GetMaxLevel(ResourceTier.Tier1), Is.EqualTo(2));
            Assert.That(data.Development.GetMaxLevel(ResourceTier.Tier2), Is.EqualTo(3));
        }

        // ResourceDevelopment VS-001 S-11
        [TestCase("tier", 4)]
        [TestCase("level", 0)]
        [TestCase("cost", 0)]
        [TestCase("income", -1)]
        public void TryRead_WithInvalidLevel_ReturnsError(string field, int value)
        {
            AssertRejected(tables => tables["resource_levels"].Last[field] = value);
        }

        // ResourceDevelopment VS-001 S-11
        [Test]
        public void TryRead_WithoutMiddleLevelOrRows_ReturnsError()
        {
            AssertRejected(tables => tables["resource_levels"][1].Remove());
            AssertRejected(tables => tables["resource_levels"] = new JArray());
        }

        // Facility VS-001 S-12
        [Test]
        public void TryRead_WithConfirmedValues_CreatesFacilityConfig()
        {
            FacilityConfig facilities = Read(TestDesignData.ValidBody).Facilities;

            foreach (FacilityStats expected in TestFacilityConfigs.DefaultStats())
            {
                FacilityStats actual = facilities.GetStats(expected.Kind);
                Assert.That((actual.BaseCost, actual.CostRate, actual.Effect, actual.AdjacencyBonus, actual.UnlockLevel),
                    Is.EqualTo((expected.BaseCost, expected.CostRate, expected.Effect, expected.AdjacencyBonus, expected.UnlockLevel)));
                Assert.That((actual.MaterialOutput, actual.TerrainBonus), Is.EqualTo((expected.MaterialOutput, expected.TerrainBonus)));
                Assert.That(actual.BaseMaterialCosts, Is.EquivalentTo(expected.BaseMaterialCosts));
            }
        }

        // Facility VS-001 S-12
        [Test]
        public void TryRead_WithChangedFacility_UsesServerValues()
        {
            JObject tables = CreateTables();
            tables["facilities"][0]["base_cost"] = 50;
            tables["facilities"][0]["effect_value"] = 3;

            FacilityStats farm = Read(ToBody(tables)).Facilities.GetStats(FacilityKind.Farm);

            Assert.That((farm.BaseCost, farm.Effect), Is.EqualTo((50d, 3d)));
        }

        // Facility VS-001 S-12
        [TestCase("id", "castle")]
        [TestCase("id", "farm")]
        [TestCase("base_cost", 0)]
        [TestCase("cost_rate", 0.5)]
        [TestCase("effect_value", -1)]
        [TestCase("adj_value", -1)]
        [TestCase("unlock_level", 0)]
        public void TryRead_WithInvalidFacility_ReturnsError(string field, object value)
        {
            AssertRejected(tables => tables["facilities"].Last[field] = JToken.FromObject(value));
        }

        [TestCase("facility_id", "castle")]
        [TestCase("material", "gold")]
        [TestCase("amount", 0)]
        public void TryRead_WithInvalidFacilityCost_ReturnsError(string field, object value)
        {
            AssertRejected(tables => tables["facility_costs"].Last[field] = JToken.FromObject(value));
        }

        // Facility VS-001 S-12
        [Test]
        public void TryRead_WithMissingFacility_ReturnsError()
        {
            AssertRejected(tables => tables["facilities"].Last.Remove());
            AssertRejected(tables => tables["facilities"] = new JArray());
        }

        // Facility VS-001 S-12
        [Test]
        public void TryRead_WithDuplicateFacility_ReturnsError()
        {
            AssertRejected(tables => ((JArray)tables["facilities"]).Add(tables["facilities"][0].DeepClone()));
        }

        [TestCase(12345)]
        [TestCase(-777)]
        public void TryRead_WithConfirmedValues_CreatesSameMapAsDesignDocument(int seed)
        {
            // 링 8까지 비교해 상한이 없는 규칙도 확인한다.
            HexWorld actual = HexWorld.Restore(seed, 8, new[] { HexCoord.Zero }, Read(TestDesignData.ValidBody).Map);
            HexWorld expected = HexWorld.Restore(seed, 8, new[] { HexCoord.Zero }, TestMapConfigs.Default());

            for (int q = -8; q <= 8; q++)
            {
                for (int r = Math.Max(-8, -q - 8); r <= Math.Min(8, -q + 8); r++)
                {
                    var coord = new HexCoord(q, r);
                    Assert.That(actual.TryGetTile(coord, out ResourceTier actualTier), Is.True);
                    Assert.That(expected.TryGetTile(coord, out ResourceTier expectedTier), Is.True);
                    Assert.That(actualTier, Is.EqualTo(expectedTier), coord.ToString());
                }
            }
        }

        [Test]
        public void TryRead_WithChangedValues_UsesServerValues()
        {
            JObject tables = CreateTables();
            GetConstant(tables, "start_radius")["value"] = 5;
            GetConstant(tables, "population_per_click")["value"] = 3;
            GetConstant(tables, "income_per_population")["value"] = 1;
            GetConstant(tables, "expansion_population_base")["value"] = 6;
            GetConstant(tables, "expansion_population_exponent")["value"] = 1.5;
            GetConstant(tables, "offline_max_hours")["value"] = 12;
            GetConstant(tables, "offline_efficiency")["value"] = 0.5;
            GetConstant(tables, "milestone_tiles_1")["value"] = 10;
            tables["resource_spawns"] = JArray.Parse("[{\"min_ring\":2,\"max_ring\":null,\"tier\":3,\"chance\":0.4,\"guaranteed\":2}]");

            GameDesignData data = Read(ToBody(tables));

            Assert.That(data.Map.StartRadius, Is.EqualTo(5));
            ResourceSpawnRule rule = data.Map.Rules.Single();
            Assert.That((rule.MinRing, rule.MaxRing, rule.Tier, rule.Chance, rule.Guaranteed), Is.EqualTo((2, (int?)null, ResourceTier.Tier3, 0.4d, 2)));
            Assert.That(data.Economy.PopulationPerClick, Is.EqualTo(3d));
            Assert.That(data.Economy.IncomePerPopulation, Is.EqualTo(1d));
            Assert.That(data.Expansion.PopulationBase, Is.EqualTo(6d));
            Assert.That(data.Expansion.PopulationExponent, Is.EqualTo(1.5d));
            Assert.That(data.OfflineIncome.MaxHours, Is.EqualTo(12d));
            Assert.That(data.OfflineIncome.Efficiency, Is.EqualTo(0.5d));
            Assert.That(new[] { 10, 25, 50, 100 }.Where(data.Milestones.Contains), Is.EqualTo(new[] { 10, 50, 100 }));
        }

        [Test]
        public void TryRead_WithoutAchievements_HasNoGoal()
        {
            Assert.That(Read(ToBody(CreateTables())).Achievements.GoalCount, Is.Zero);
        }

        // 3단계가 없으므로 4단계는 읽지 않는다.
        [Test]
        public void TryRead_WithAchievements_ReadsConsecutiveStages()
        {
            JObject tables = CreateTables();
            var constants = (JArray)tables["constants"];
            constants.Add(new JObject { ["key"] = "achievement_tiles_2", ["value"] = 25 });
            constants.Add(new JObject { ["key"] = "achievement_tiles_1", ["value"] = 10 });
            constants.Add(new JObject { ["key"] = "achievement_tiles_4", ["value"] = 100 });
            constants.Add(new JObject { ["key"] = "achievement_library_1", ["value"] = 1 });

            AchievementConfig achievements = Read(ToBody(tables)).Achievements;

            Assert.That(achievements.Kinds, Is.EqualTo(new[] { AchievementKind.Tiles, AchievementKind.Libraries }));
            Assert.That(achievements.GetGoals(AchievementKind.Tiles), Is.EqualTo(new[] { 10d, 25d }));
        }

        [TestCase("")]
        [TestCase("null")]
        [TestCase("<html></html>")]
        [TestCase("{}")]
        [TestCase("{\"version\":1,\"tables\":{}}")]
        public void TryRead_WithUnreadableBody_ReturnsError(string body)
        {
            AssertRejected(body);
        }

        [TestCase("start_radius")]
        [TestCase("population_per_click")]
        [TestCase("income_per_population")]
        [TestCase("expansion_population_base")]
        [TestCase("expansion_population_exponent")]
        [TestCase("influence_claim_seconds")]
        [TestCase("influence_growth_base")]
        [TestCase("influence_per_tile")]
        [TestCase("influence_facility_bonus")]
        [TestCase("influence_capital_level_bonus")]
        [TestCase("influence_capital_bonus_max")]
        [TestCase("influence_neutral_bonus_rate")]
        [TestCase("influence_neutral_bonus_max")]
        [TestCase("influence_defense_rate")]
        [TestCase("facility_refund_rate")]
        [TestCase("rival_count")]
        [TestCase("rival_distance")]
        [TestCase("rival_claim_seconds")]
        [TestCase("rival_max_tiles")]
        [TestCase("rival_influence_per_tile")]
        [TestCase("defense_click_count")]
        [TestCase("defense_hold_seconds")]
        [TestCase("defense_wood_cost")]
        [TestCase("defense_stone_cost")]
        [TestCase("defense_iron_cost")]
        [TestCase("festival_unlock_level")]
        [TestCase("festival_duration_seconds")]
        [TestCase("festival_population_bonus")]
        [TestCase("festival_wheat_cost")]
        [TestCase("festival_fish_cost")]
        [TestCase("festival_leather_cost")]
        [TestCase("festival_cost_rate")]
        [TestCase("capital_base_cost")]
        [TestCase("capital_cost_rate")]
        [TestCase("capital_population_bonus")]
        [TestCase("capital_wheat_start_level")]
        [TestCase("capital_tools_base_cost")]
        [TestCase("capital_iron_start_level")]
        [TestCase("capital_iron_base_cost")]
        [TestCase("capital_iron_cost_rate")]
        [TestCase("capital_knowledge_start_level")]
        [TestCase("capital_knowledge_base_cost")]
        [TestCase("capital_knowledge_cost_rate")]
        [TestCase("terrain_mountain_threshold")]
        [TestCase("terrain_river_half_width")]
        [TestCase("event_duration_seconds")]
        [TestCase("event_interval_seconds")]
        [TestCase("event_reward_minimum")]
        [TestCase("event_reward_seconds")]
        [TestCase("event_storm_chance")]
        [TestCase("event_storm_facility_count")]
        [TestCase("event_rebellion_chance")]
        [TestCase("event_rebellion_min_tiles")]
        [TestCase("rebel_expand_seconds")]
        [TestCase("offline_max_hours")]
        [TestCase("offline_efficiency")]
        [TestCase("milestone_tiles_1")]
        [TestCase("milestone_tiles_3")]
        public void TryRead_WithoutUsedConstant_ReturnsError(string key)
        {
            AssertRejected(tables => GetConstant(tables, key).Remove());
        }

        [TestCase("constants")]
        [TestCase("resource_spawns")]
        [TestCase("resource_levels")]
        [TestCase("facilities")]
        [TestCase("facility_costs")]
        public void TryRead_WithoutUsedTable_ReturnsError(string table)
        {
            AssertRejected(tables => tables.Remove(table));
        }

        [TestCase("constants", "key")]
        [TestCase("constants", "value")]
        [TestCase("resource_spawns", "min_ring")]
        [TestCase("resource_spawns", "max_ring")]
        [TestCase("resource_spawns", "tier")]
        [TestCase("resource_spawns", "chance")]
        [TestCase("resource_spawns", "guaranteed")]
        [TestCase("resource_levels", "tier")]
        [TestCase("resource_levels", "level")]
        [TestCase("resource_levels", "cost")]
        [TestCase("resource_levels", "income")]
        [TestCase("facilities", "id")]
        [TestCase("facilities", "base_cost")]
        [TestCase("facilities", "cost_rate")]
        [TestCase("facilities", "effect_value")]
        [TestCase("facilities", "adj_value")]
        [TestCase("facilities", "unlock_level")]
        [TestCase("facilities", "material_output")]
        [TestCase("facilities", "terrain_bonus")]
        [TestCase("facility_costs", "facility_id")]
        [TestCase("facility_costs", "material")]
        [TestCase("facility_costs", "amount")]
        public void TryRead_WithoutField_ReturnsError(string table, string field)
        {
            AssertRejected(tables => ((JObject)tables[table].Last).Remove(field));
        }

        [TestCase("constants")]
        [TestCase("resource_spawns")]
        [TestCase("resource_levels")]
        [TestCase("facilities")]
        [TestCase("facility_costs")]
        public void TryRead_WithNullRow_ReturnsError(string table)
        {
            AssertRejected(tables => ((JArray)tables[table]).Add(JValue.CreateNull()));
        }

        [Test]
        public void TryRead_WithoutSpawnRows_ReturnsError()
        {
            AssertRejected(tables => tables["resource_spawns"] = new JArray());
        }

        [Test]
        public void TryRead_WithDuplicateConstant_ReturnsError()
        {
            AssertRejected(tables => ((JArray)tables["constants"]).Add(GetConstant(tables, "start_radius").DeepClone()));
        }

        [TestCase("start_radius", 4.5)]
        [TestCase("start_radius", 0)]
        [TestCase("start_radius", 1e12)]
        [TestCase("population_per_click", 0)]
        [TestCase("income_per_population", -1)]
        [TestCase("expansion_population_base", 0)]
        [TestCase("expansion_population_exponent", -1)]
        [TestCase("influence_claim_seconds", 0)]
        [TestCase("influence_growth_base", 0.5)]
        [TestCase("influence_per_tile", 0)]
        [TestCase("influence_facility_bonus", -1)]
        [TestCase("defense_click_count", 0)]
        [TestCase("defense_click_count", 1.5)]
        [TestCase("defense_hold_seconds", 0)]
        [TestCase("defense_iron_cost", 0)]
        [TestCase("festival_unlock_level", 1.5)]
        [TestCase("festival_duration_seconds", 0)]
        [TestCase("festival_wheat_cost", -1)]
        [TestCase("festival_cost_rate", 0.5)]
        [TestCase("facility_refund_rate", 1.5)]
        [TestCase("rival_count", 1.5)]
        [TestCase("rival_distance", 0)]
        [TestCase("rival_claim_seconds", 0)]
        [TestCase("event_rebellion_chance", 0.9)]
        [TestCase("event_rebellion_min_tiles", 1.5)]
        [TestCase("rebel_expand_seconds", 0)]
        [TestCase("offline_max_hours", -1)]
        [TestCase("offline_efficiency", -1)]
        [TestCase("milestone_tiles_1", 25.5)]
        [TestCase("milestone_tiles_1", 0)]
        [TestCase("milestone_tiles_2", 25)]
        public void TryRead_WithInvalidConstant_ReturnsError(string key, double value)
        {
            AssertRejected(tables => GetConstant(tables, key)["value"] = value);
        }

        [TestCase("chance", 0.9)]
        [TestCase("tier", 4)]
        [TestCase("min_ring", 0)]
        public void TryRead_WithInvalidSpawn_ReturnsError(string field, double value)
        {
            // 정수 필드에 실수를 넣으면 도메인 검증 전에 형식 오류로 거부된다.
            AssertRejected(tables => tables["resource_spawns"].Last[field] = field == "chance" ? new JValue(value) : new JValue((int)value));
        }
    }
}
