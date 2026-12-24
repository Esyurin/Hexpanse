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
using Newtonsoft.Json;

namespace Hexpanse.Network
{
    /// <summary>
    /// GET /tables 응답을 도메인 설정으로 바꾼다. 하나라도 잘못되면 전체를 쓰지 않는다 (DesignData ADR-001).
    /// </summary>
    public static class DesignDataParser
    {
        private const string StartRadiusKey = "start_radius";
        private const string PopulationPerClickKey = "population_per_click";
        private const string IncomePerPopulationKey = "income_per_population";
        private const string ExpansionBaseKey = "expansion_population_base";
        private const string ExpansionExponentKey = "expansion_population_exponent";
        private const string InfluenceClaimSecondsKey = "influence_claim_seconds";
        private const string InfluenceGrowthBaseKey = "influence_growth_base";
        private const string InfluencePerTileKey = "influence_per_tile";
        private const string InfluenceFacilityBonusKey = "influence_facility_bonus";
        private const string InfluenceCapitalLevelBonusKey = "influence_capital_level_bonus";
        private const string InfluenceCapitalBonusMaxKey = "influence_capital_bonus_max";
        private const string InfluenceNeutralBonusRateKey = "influence_neutral_bonus_rate";
        private const string InfluenceNeutralBonusMaxKey = "influence_neutral_bonus_max";
        private const string InfluenceDefenseRateKey = "influence_defense_rate";
        private const string RivalCountKey = "rival_count";
        private const string RivalDistanceKey = "rival_distance";
        private const string RivalClaimSecondsKey = "rival_claim_seconds";
        private const string RivalMaxTilesKey = "rival_max_tiles";
        private const string RivalInfluencePerTileKey = "rival_influence_per_tile";
        private const string DefenseClickCountKey = "defense_click_count";
        private const string DefenseHoldSecondsKey = "defense_hold_seconds";
        private const string FestivalUnlockLevelKey = "festival_unlock_level";
        private const string FestivalDurationKey = "festival_duration_seconds";
        private const string FestivalPopulationBonusKey = "festival_population_bonus";
        private const string FestivalCostRateKey = "festival_cost_rate";
        private const string FacilityRefundRateKey = "facility_refund_rate";
        private const string CapitalBaseCostKey = "capital_base_cost";
        private const string CapitalCostRateKey = "capital_cost_rate";
        private const string CapitalPopulationBonusKey = "capital_population_bonus";
        private const string TerrainMountainThresholdKey = "terrain_mountain_threshold";
        private const string TerrainRiverWidthKey = "terrain_river_half_width";
        private const string EventIntervalKey = "event_interval_seconds";
        private const string EventDurationKey = "event_duration_seconds";
        private const string EventRewardSecondsKey = "event_reward_seconds";
        private const string EventRewardMinimumKey = "event_reward_minimum";
        private const string EventStormChanceKey = "event_storm_chance";
        private const string EventStormFacilityCountKey = "event_storm_facility_count";
        private const string EventRebellionChanceKey = "event_rebellion_chance";
        private const string EventRebellionMinimumTilesKey = "event_rebellion_min_tiles";
        private const string RebelExpandSecondsKey = "rebel_expand_seconds";
        private const string OfflineMaxHoursKey = "offline_max_hours";
        private const string OfflineEfficiencyKey = "offline_efficiency";

        private static readonly string[] s_milestoneKeys = { "milestone_tiles_1", "milestone_tiles_2", "milestone_tiles_3" };

        private static double GetConstant(IReadOnlyDictionary<string, double> valueByKey, string key)
        {
            if (!valueByKey.TryGetValue(key, out double value))
            {
                throw new ArgumentException($"constants에 {key}가 없다");
            }

            return value;
        }

        private static int GetIntegerConstant(IReadOnlyDictionary<string, double> valueByKey, string key)
        {
            double value = GetConstant(valueByKey, key);
            // int 범위를 벗어난 값도 변환하면 달라지므로 함께 걸러진다.
            if ((int)value != value)
            {
                throw new ArgumentException($"{key}는 정수여야 한다: {value}");
            }

            return (int)value;
        }

        private static MapConfig CreateMapConfig(IReadOnlyDictionary<string, double> valueByKey, IReadOnlyList<ResourceSpawnDto> spawns)
        {
            int startRadius = GetIntegerConstant(valueByKey, StartRadiusKey);

            // 도메인은 빈 규칙을 허용하지만 서버의 빈 테이블은 설정 실수다.
            if (spawns.Count == 0)
            {
                throw new ArgumentException("resource_spawns가 비어 있다");
            }

            IEnumerable<ResourceSpawnRule> rules = spawns.Select(spawn =>
                new ResourceSpawnRule(spawn.MinRing, spawn.MaxRing, (ResourceTier)spawn.Tier, spawn.Chance, spawn.Guaranteed));
            var terrain = new TerrainConfig(GetConstant(valueByKey, TerrainMountainThresholdKey), GetConstant(valueByKey, TerrainRiverWidthKey));
            return new MapConfig(startRadius, rules, terrain);
        }

        private static InfluenceConfig CreateInfluenceConfig(IReadOnlyDictionary<string, double> valueByKey)
        {
            return new InfluenceConfig(
                GetConstant(valueByKey, InfluenceClaimSecondsKey), GetConstant(valueByKey, InfluenceGrowthBaseKey),
                GetConstant(valueByKey, InfluencePerTileKey), GetConstant(valueByKey, InfluenceFacilityBonusKey),
                GetConstant(valueByKey, InfluenceCapitalLevelBonusKey), GetConstant(valueByKey, InfluenceCapitalBonusMaxKey),
                GetConstant(valueByKey, InfluenceDefenseRateKey), GetConstant(valueByKey, RivalInfluencePerTileKey),
                GetConstant(valueByKey, InfluenceNeutralBonusRateKey), GetConstant(valueByKey, InfluenceNeutralBonusMaxKey));
        }

        private static RivalConfig CreateRivalConfig(IReadOnlyDictionary<string, double> valueByKey)
        {
            return new RivalConfig(
                GetIntegerConstant(valueByKey, RivalCountKey), GetIntegerConstant(valueByKey, RivalDistanceKey),
                GetConstant(valueByKey, RivalClaimSecondsKey), GetIntegerConstant(valueByKey, RivalMaxTilesKey));
        }

        private static DefenseConfig CreateDefenseConfig(IReadOnlyDictionary<string, double> valueByKey)
        {
            var reinforceCosts = new[]
            {
                new MaterialAmount(MaterialKind.Wood, GetConstant(valueByKey, "defense_wood_cost")),
                new MaterialAmount(MaterialKind.Stone, GetConstant(valueByKey, "defense_stone_cost")),
                new MaterialAmount(MaterialKind.Iron, GetConstant(valueByKey, "defense_iron_cost")),
            };
            return new DefenseConfig(GetIntegerConstant(valueByKey, DefenseClickCountKey), GetConstant(valueByKey, DefenseHoldSecondsKey), reinforceCosts);
        }

        private static FestivalConfig CreateFestivalConfig(IReadOnlyDictionary<string, double> valueByKey)
        {
            var costs = new[]
            {
                new MaterialAmount(MaterialKind.Wheat, GetConstant(valueByKey, "festival_wheat_cost")),
                new MaterialAmount(MaterialKind.Fish, GetConstant(valueByKey, "festival_fish_cost")),
                new MaterialAmount(MaterialKind.Leather, GetConstant(valueByKey, "festival_leather_cost")),
            };
            return new FestivalConfig(
                GetIntegerConstant(valueByKey, FestivalUnlockLevelKey), GetConstant(valueByKey, FestivalDurationKey),
                GetConstant(valueByKey, FestivalPopulationBonusKey), costs, GetConstant(valueByKey, FestivalCostRateKey));
        }

        // 빈 테이블과 빠진 단계는 도메인이 거부한다.
        private static DevelopmentConfig CreateDevelopmentConfig(IReadOnlyList<ResourceLevelDto> levels)
        {
            return new DevelopmentConfig(levels.Select(level =>
                new ResourceLevel((ResourceTier)level.Tier, level.Level, level.Cost, level.Income)));
        }

        private static CapitalMaterialCost CreateCapitalMaterialCost(IReadOnlyDictionary<string, double> valueByKey, string id, MaterialKind kind)
        {
            return new CapitalMaterialCost(
                kind,
                GetIntegerConstant(valueByKey, $"capital_{id}_start_level"),
                GetConstant(valueByKey, $"capital_{id}_base_cost"),
                GetConstant(valueByKey, $"capital_{id}_cost_rate"));
        }

        private static CapitalConfig CreateCapitalConfig(IReadOnlyDictionary<string, double> valueByKey)
        {
            return new CapitalConfig(
                GetConstant(valueByKey, CapitalBaseCostKey), GetConstant(valueByKey, CapitalCostRateKey), GetConstant(valueByKey, CapitalPopulationBonusKey),
                MaterialIds.KindById.Select(pair => CreateCapitalMaterialCost(valueByKey, pair.Key, pair.Value)).ToArray());
        }

        private static MaterialAmount ToMaterialAmount(FacilityCostDto row)
        {
            if (!MaterialIds.TryGetKind(row.Material, out MaterialKind kind))
            {
                throw new ArgumentException($"모르는 자원이다: {row.Material}");
            }

            return new MaterialAmount(kind, row.Amount);
        }

        private static FacilityStats ToFacilityStats(FacilityStatsDto row, IEnumerable<FacilityCostDto> costs)
        {
            if (!FacilityIds.TryGetKind(row.Id, out FacilityKind kind))
            {
                throw new ArgumentException($"모르는 시설이다: {row.Id}");
            }

            return new FacilityStats(
                kind, row.BaseCost, row.CostRate, row.EffectValue, row.AdjacencyValue, row.UnlockLevel, costs.Select(ToMaterialAmount).ToArray(),
                row.MaterialOutput, row.TerrainBonus);
        }

        // 빈 테이블과 빠진 종류는 도메인이 거부한다.
        private static FacilityConfig CreateFacilityConfig(
            IReadOnlyList<FacilityStatsDto> rows, IReadOnlyList<FacilityCostDto> costs, double refundRate)
        {
            // 시설 이름을 잘못 적은 비용이 조용히 빠지지 않게 한다.
            FacilityCostDto unknown = costs.FirstOrDefault(cost => rows.All(row => row.Id != cost.FacilityId));
            if (unknown != null)
            {
                throw new ArgumentException($"facility_costs에 없는 시설이 있다: {unknown.FacilityId}");
            }

            return new FacilityConfig(rows.Select(row => ToFacilityStats(row, costs.Where(cost => cost.FacilityId == row.Id))), refundRate);
        }

        private static TileEventConfig CreateTileEventConfig(IReadOnlyDictionary<string, double> valueByKey)
        {
            return new TileEventConfig(
                GetConstant(valueByKey, EventIntervalKey), GetConstant(valueByKey, EventDurationKey),
                GetConstant(valueByKey, EventRewardSecondsKey), GetConstant(valueByKey, EventRewardMinimumKey),
                GetConstant(valueByKey, EventStormChanceKey), GetIntegerConstant(valueByKey, EventStormFacilityCountKey),
                new RebellionConfig(
                    GetConstant(valueByKey, EventRebellionChanceKey), GetIntegerConstant(valueByKey, EventRebellionMinimumTilesKey),
                    GetConstant(valueByKey, RebelExpandSecondsKey)));
        }

        // 업적은 없어도 게임을 할 수 있으므로 빠진 목표를 거부하지 않는다. 단계는 1부터 이어진 것까지만 읽는다.
        private static AchievementConfig CreateAchievementConfig(IReadOnlyDictionary<string, double> valueByKey)
        {
            var goalsByKind = new Dictionary<AchievementKind, double[]>();
            foreach (KeyValuePair<AchievementKind, string> pair in AchievementIds.IdByKind)
            {
                var goals = new List<double>();
                while (valueByKey.TryGetValue($"achievement_{pair.Value}_{goals.Count + 1}", out double goal))
                {
                    goals.Add(goal);
                }

                goalsByKind.Add(pair.Key, goals.ToArray());
            }

            return new AchievementConfig(goalsByKind);
        }

        private static GameDesignData Convert(DesignTablesDto tables)
        {
            // 필수 표시는 목록의 원소가 null인지까지 검사하지 않는다.
            if (tables.Constants.Contains(null) || tables.ResourceSpawns.Contains(null)
                || tables.ResourceLevels.Contains(null) || tables.Facilities.Contains(null) || tables.FacilityCosts.Contains(null))
            {
                throw new ArgumentException("테이블에 null인 줄이 있다");
            }

            Dictionary<string, double> valueByKey = tables.Constants.ToDictionary(constant => constant.Key, constant => constant.Value);
            return new GameDesignData(
                CreateMapConfig(valueByKey, tables.ResourceSpawns),
                new EconomyConfig(GetConstant(valueByKey, PopulationPerClickKey), GetConstant(valueByKey, IncomePerPopulationKey)),
                new ExpansionConfig(GetConstant(valueByKey, ExpansionBaseKey), GetConstant(valueByKey, ExpansionExponentKey)),
                CreateInfluenceConfig(valueByKey),
                CreateRivalConfig(valueByKey),
                CreateDefenseConfig(valueByKey),
                CreateDevelopmentConfig(tables.ResourceLevels),
                CreateCapitalConfig(valueByKey),
                CreateFestivalConfig(valueByKey),
                CreateFacilityConfig(tables.Facilities, tables.FacilityCosts, GetConstant(valueByKey, FacilityRefundRateKey)),
                CreateTileEventConfig(valueByKey),
                new OfflineIncomeConfig(GetConstant(valueByKey, OfflineMaxHoursKey), GetConstant(valueByKey, OfflineEfficiencyKey)),
                new MilestoneConfig(s_milestoneKeys.Select(key => GetIntegerConstant(valueByKey, key))),
                CreateAchievementConfig(valueByKey));
        }

        /// <summary>응답을 읽는다. 쓸 수 없으면 예외 없이 false와 이유를 돌려준다.</summary>
        public static bool TryRead(string responseBody, out GameDesignData designData, out string error)
        {
            designData = null;
            error = null;
            try
            {
                DesignResponseDto response = JsonConvert.DeserializeObject<DesignResponseDto>(responseBody);
                if (response == null)
                {
                    error = "응답이 비어 있다";
                    return false;
                }

                designData = Convert(response.Tables);
                return true;
            }
            catch (Exception exception) when (exception is JsonException or ArgumentException)
            {
                error = exception.Message;
                return false;
            }
        }
    }
}
