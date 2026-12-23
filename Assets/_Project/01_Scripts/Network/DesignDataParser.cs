using System;
using System.Collections.Generic;
using System.Linq;
using Hexpanse.Domain.Capital;
using Hexpanse.Domain.Development;
using Hexpanse.Domain.Economy;
using Hexpanse.Domain.Events;
using Hexpanse.Domain.Expansion;
using Hexpanse.Domain.Facilities;
using Hexpanse.Domain.Map;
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
        private const string CapitalBaseCostKey = "capital_base_cost";
        private const string CapitalCostRateKey = "capital_cost_rate";
        private const string CapitalPopulationBonusKey = "capital_population_bonus";
        private const string CapitalIronStartLevelKey = "capital_iron_start_level";
        private const string CapitalIronBaseCostKey = "capital_iron_base_cost";
        private const string CapitalIronCostRateKey = "capital_iron_cost_rate";
        private const string TerrainMountainThresholdKey = "terrain_mountain_threshold";
        private const string TerrainRiverWidthKey = "terrain_river_half_width";
        private const string EventIntervalKey = "event_interval_seconds";
        private const string EventDurationKey = "event_duration_seconds";
        private const string EventRewardSecondsKey = "event_reward_seconds";
        private const string EventRewardMinimumKey = "event_reward_minimum";
        private const string EventStormChanceKey = "event_storm_chance";
        private const string EventStormFacilityCountKey = "event_storm_facility_count";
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

        // 빈 테이블과 빠진 단계는 도메인이 거부한다.
        private static DevelopmentConfig CreateDevelopmentConfig(IReadOnlyList<ResourceLevelDto> levels)
        {
            return new DevelopmentConfig(levels.Select(level =>
                new ResourceLevel((ResourceTier)level.Tier, level.Level, level.Cost, level.Income)));
        }

        private static FacilityStats ToFacilityStats(FacilityStatsDto row)
        {
            if (!FacilityIds.TryGetKind(row.Id, out FacilityKind kind))
            {
                throw new ArgumentException($"모르는 시설이다: {row.Id}");
            }

            return new FacilityStats(
                kind, row.BaseCost, row.CostRate, row.EffectValue, row.AdjacencyValue, row.UnlockLevel, row.WheatCost, row.MaterialOutput,
                row.TerrainBonus);
        }

        // 빈 테이블과 빠진 종류는 도메인이 거부한다.
        private static FacilityConfig CreateFacilityConfig(IReadOnlyList<FacilityStatsDto> rows)
        {
            return new FacilityConfig(rows.Select(ToFacilityStats));
        }

        private static TileEventConfig CreateTileEventConfig(IReadOnlyDictionary<string, double> valueByKey)
        {
            return new TileEventConfig(
                GetConstant(valueByKey, EventIntervalKey), GetConstant(valueByKey, EventDurationKey),
                GetConstant(valueByKey, EventRewardSecondsKey), GetConstant(valueByKey, EventRewardMinimumKey),
                GetConstant(valueByKey, EventStormChanceKey), GetIntegerConstant(valueByKey, EventStormFacilityCountKey));
        }

        private static GameDesignData Convert(DesignTablesDto tables)
        {
            // 필수 표시는 목록의 원소가 null인지까지 검사하지 않는다.
            if (tables.Constants.Contains(null) || tables.ResourceSpawns.Contains(null)
                || tables.ResourceLevels.Contains(null) || tables.Facilities.Contains(null))
            {
                throw new ArgumentException("테이블에 null인 줄이 있다");
            }

            Dictionary<string, double> valueByKey = tables.Constants.ToDictionary(constant => constant.Key, constant => constant.Value);
            return new GameDesignData(
                CreateMapConfig(valueByKey, tables.ResourceSpawns),
                new EconomyConfig(GetConstant(valueByKey, PopulationPerClickKey), GetConstant(valueByKey, IncomePerPopulationKey)),
                new ExpansionConfig(GetConstant(valueByKey, ExpansionBaseKey), GetConstant(valueByKey, ExpansionExponentKey)),
                CreateDevelopmentConfig(tables.ResourceLevels),
                new CapitalConfig(
                    GetConstant(valueByKey, CapitalBaseCostKey), GetConstant(valueByKey, CapitalCostRateKey), GetConstant(valueByKey, CapitalPopulationBonusKey),
                    GetIntegerConstant(valueByKey, CapitalIronStartLevelKey), GetConstant(valueByKey, CapitalIronBaseCostKey),
                    GetConstant(valueByKey, CapitalIronCostRateKey)),
                CreateFacilityConfig(tables.Facilities),
                CreateTileEventConfig(valueByKey),
                new OfflineIncomeConfig(GetConstant(valueByKey, OfflineMaxHoursKey), GetConstant(valueByKey, OfflineEfficiencyKey)),
                new MilestoneConfig(s_milestoneKeys.Select(key => GetIntegerConstant(valueByKey, key))));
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
