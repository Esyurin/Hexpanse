namespace Hexpanse.Tests.EditMode.Network
{
    /// <summary>
    /// 확정 수치가 담긴 GET /tables 응답 (DesignData Spec 5.2).
    /// </summary>
    internal static class TestDesignData
    {
        public const string ValidBody = @"{
            ""version"": 7,
            ""tables"": {
                ""constants"": [
                    { ""key"": ""capital_base_cost"", ""value"": 150 },
                    { ""key"": ""capital_cost_rate"", ""value"": 2.5 },
                    { ""key"": ""capital_iron_base_cost"", ""value"": 30 },
                    { ""key"": ""capital_iron_cost_rate"", ""value"": 2 },
                    { ""key"": ""capital_iron_start_level"", ""value"": 5 },
                    { ""key"": ""capital_knowledge_base_cost"", ""value"": 60 },
                    { ""key"": ""capital_knowledge_cost_rate"", ""value"": 2 },
                    { ""key"": ""capital_knowledge_start_level"", ""value"": 9 },
                    { ""key"": ""capital_population_bonus"", ""value"": 0.1 },
                    { ""key"": ""event_duration_seconds"", ""value"": 30 },
                    { ""key"": ""event_interval_seconds"", ""value"": 60 },
                    { ""key"": ""event_reward_minimum"", ""value"": 20 },
                    { ""key"": ""event_reward_seconds"", ""value"": 20 },
                    { ""key"": ""event_storm_chance"", ""value"": 0.35 },
                    { ""key"": ""event_storm_facility_count"", ""value"": 3 },
                    { ""key"": ""expansion_population_base"", ""value"": 20 },
                    { ""key"": ""expansion_population_exponent"", ""value"": 1.9 },
                    { ""key"": ""income_per_population"", ""value"": 0.02 },
                    { ""key"": ""influence_claim_seconds"", ""value"": 60 },
                    { ""key"": ""influence_growth_base"", ""value"": 2 },
                    { ""key"": ""influence_per_tile"", ""value"": 1 },
                    { ""key"": ""influence_facility_bonus"", ""value"": 0.5 },
                    { ""key"": ""influence_capital_level_bonus"", ""value"": 0.05 },
                    { ""key"": ""influence_capital_bonus_max"", ""value"": 0.5 },
                    { ""key"": ""influence_defense_rate"", ""value"": 1 },
                    { ""key"": ""facility_refund_rate"", ""value"": 0.5 },
                    { ""key"": ""rival_count"", ""value"": 2 },
                    { ""key"": ""rival_distance"", ""value"": 8 },
                    { ""key"": ""rival_claim_seconds"", ""value"": 30 },
                    { ""key"": ""rival_max_tiles"", ""value"": 90 },
                    { ""key"": ""rival_influence_per_tile"", ""value"": 1.2 },
                    { ""key"": ""defense_click_count"", ""value"": 100 },
                    { ""key"": ""defense_hold_seconds"", ""value"": 300 },
                    { ""key"": ""milestone_tiles_1"", ""value"": 25 },
                    { ""key"": ""milestone_tiles_2"", ""value"": 50 },
                    { ""key"": ""milestone_tiles_3"", ""value"": 100 },
                    { ""key"": ""offline_efficiency"", ""value"": 1 },
                    { ""key"": ""offline_max_hours"", ""value"": 8 },
                    { ""key"": ""population_per_click"", ""value"": 1 },
                    { ""key"": ""start_radius"", ""value"": 4 },
                    { ""key"": ""terrain_mountain_threshold"", ""value"": 0.68 },
                    { ""key"": ""terrain_river_half_width"", ""value"": 0.06 }
                ],
                ""facilities"": [
                    { ""id"": ""farm"", ""base_cost"": 100, ""cost_rate"": 1.5, ""effect_value"": 1, ""adj_value"": 0.25, ""unlock_level"": 1, ""wheat_cost"": 0, ""material_output"": 1, ""terrain_bonus"": 0.5 },
                    { ""id"": ""temple"", ""base_cost"": 200, ""cost_rate"": 1.5, ""effect_value"": 1, ""adj_value"": 2, ""unlock_level"": 2, ""wheat_cost"": 30, ""material_output"": 0, ""terrain_bonus"": 0 },
                    { ""id"": ""market"", ""base_cost"": 400, ""cost_rate"": 1.5, ""effect_value"": 0.25, ""adj_value"": 0.05, ""unlock_level"": 3, ""wheat_cost"": 60, ""material_output"": 0, ""terrain_bonus"": 0 },
                    { ""id"": ""mine"", ""base_cost"": 600, ""cost_rate"": 1.5, ""effect_value"": 0.5, ""adj_value"": 0, ""unlock_level"": 4, ""wheat_cost"": 90, ""material_output"": 1, ""terrain_bonus"": 1 },
                    { ""id"": ""lumberyard"", ""base_cost"": 150, ""cost_rate"": 1.5, ""effect_value"": 0, ""adj_value"": 0.25, ""unlock_level"": 2, ""wheat_cost"": 0, ""material_output"": 1, ""terrain_bonus"": 0 },
                    { ""id"": ""quarry"", ""base_cost"": 300, ""cost_rate"": 1.5, ""effect_value"": 0, ""adj_value"": 0, ""unlock_level"": 3, ""wheat_cost"": 0, ""material_output"": 1, ""terrain_bonus"": 1 },
                    { ""id"": ""fishery"", ""base_cost"": 900, ""cost_rate"": 1.5, ""effect_value"": 5, ""adj_value"": 0, ""unlock_level"": 5, ""wheat_cost"": 0, ""material_output"": 1, ""terrain_bonus"": 0.5 },
                    { ""id"": ""ranch"", ""base_cost"": 1800, ""cost_rate"": 1.5, ""effect_value"": 3, ""adj_value"": 0.25, ""unlock_level"": 6, ""wheat_cost"": 0, ""material_output"": 1, ""terrain_bonus"": 0 },
                    { ""id"": ""smithy"", ""base_cost"": 3500, ""cost_rate"": 1.5, ""effect_value"": 0.05, ""adj_value"": 0.25, ""unlock_level"": 7, ""wheat_cost"": 0, ""material_output"": 1, ""terrain_bonus"": 0 },
                    { ""id"": ""library"", ""base_cost"": 7500, ""cost_rate"": 1.5, ""effect_value"": 5, ""adj_value"": 0.25, ""unlock_level"": 8, ""wheat_cost"": 0, ""material_output"": 1, ""terrain_bonus"": 0 },
                    { ""id"": ""fortress"", ""base_cost"": 12000, ""cost_rate"": 1, ""effect_value"": 2, ""adj_value"": 1, ""unlock_level"": 6, ""wheat_cost"": 0, ""material_output"": 0, ""terrain_bonus"": 0 },
                    { ""id"": ""lighthouse"", ""base_cost"": 40000, ""cost_rate"": 1, ""effect_value"": 1, ""adj_value"": 3, ""unlock_level"": 8, ""wheat_cost"": 0, ""material_output"": 0, ""terrain_bonus"": 0 },
                    { ""id"": ""pyramid"", ""base_cost"": 150000, ""cost_rate"": 1, ""effect_value"": 0.5, ""adj_value"": 0, ""unlock_level"": 10, ""wheat_cost"": 0, ""material_output"": 0, ""terrain_bonus"": 0 }
                ],
                ""facility_costs"": [
                    { ""facility_id"": ""temple"", ""material"": ""wood"", ""amount"": 30 },
                    { ""facility_id"": ""market"", ""material"": ""stone"", ""amount"": 20 },
                    { ""facility_id"": ""market"", ""material"": ""wood"", ""amount"": 40 },
                    { ""facility_id"": ""mine"", ""material"": ""stone"", ""amount"": 60 },
                    { ""facility_id"": ""lumberyard"", ""material"": ""wheat"", ""amount"": 20 },
                    { ""facility_id"": ""quarry"", ""material"": ""wheat"", ""amount"": 30 },
                    { ""facility_id"": ""quarry"", ""material"": ""wood"", ""amount"": 30 },
                    { ""facility_id"": ""fishery"", ""material"": ""iron"", ""amount"": 20 },
                    { ""facility_id"": ""fishery"", ""material"": ""wood"", ""amount"": 60 },
                    { ""facility_id"": ""ranch"", ""material"": ""fish"", ""amount"": 60 },
                    { ""facility_id"": ""ranch"", ""material"": ""wheat"", ""amount"": 200 },
                    { ""facility_id"": ""smithy"", ""material"": ""iron"", ""amount"": 100 },
                    { ""facility_id"": ""smithy"", ""material"": ""stone"", ""amount"": 200 },
                    { ""facility_id"": ""library"", ""material"": ""leather"", ""amount"": 120 },
                    { ""facility_id"": ""library"", ""material"": ""tools"", ""amount"": 80 },
                    { ""facility_id"": ""fortress"", ""material"": ""wood"", ""amount"": 150 },
                    { ""facility_id"": ""fortress"", ""material"": ""stone"", ""amount"": 150 },
                    { ""facility_id"": ""fortress"", ""material"": ""iron"", ""amount"": 80 },
                    { ""facility_id"": ""lighthouse"", ""material"": ""wood"", ""amount"": 300 },
                    { ""facility_id"": ""lighthouse"", ""material"": ""tools"", ""amount"": 60 },
                    { ""facility_id"": ""pyramid"", ""material"": ""stone"", ""amount"": 600 },
                    { ""facility_id"": ""pyramid"", ""material"": ""knowledge"", ""amount"": 100 }
                ],
                ""resource_levels"": [
                    { ""tier"": 1, ""level"": 1, ""cost"": 80, ""income"": 1 },
                    { ""tier"": 1, ""level"": 2, ""cost"": 320, ""income"": 3 },
                    { ""tier"": 1, ""level"": 3, ""cost"": 1280, ""income"": 9 },
                    { ""tier"": 2, ""level"": 1, ""cost"": 320, ""income"": 4 },
                    { ""tier"": 2, ""level"": 2, ""cost"": 1280, ""income"": 12 },
                    { ""tier"": 2, ""level"": 3, ""cost"": 5120, ""income"": 36 },
                    { ""tier"": 3, ""level"": 1, ""cost"": 1200, ""income"": 15 },
                    { ""tier"": 3, ""level"": 2, ""cost"": 4800, ""income"": 45 },
                    { ""tier"": 3, ""level"": 3, ""cost"": 19200, ""income"": 135 }
                ],
                ""resource_spawns"": [
                    { ""min_ring"": 1, ""max_ring"": 1, ""tier"": 1, ""chance"": 0.15, ""guaranteed"": 1 },
                    { ""min_ring"": 2, ""max_ring"": 3, ""tier"": 1, ""chance"": 0.15, ""guaranteed"": 0 },
                    { ""min_ring"": 3, ""max_ring"": 3, ""tier"": 2, ""chance"": 0.1, ""guaranteed"": 0 },
                    { ""min_ring"": 4, ""max_ring"": null, ""tier"": 1, ""chance"": 0.14, ""guaranteed"": 0 },
                    { ""min_ring"": 4, ""max_ring"": null, ""tier"": 2, ""chance"": 0.1, ""guaranteed"": 0 },
                    { ""min_ring"": 4, ""max_ring"": null, ""tier"": 3, ""chance"": 0.05, ""guaranteed"": 0 }
                ]
            }
        }";
    }
}
