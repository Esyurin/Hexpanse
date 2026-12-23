using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace Hexpanse.Network
{
    // GET /tables 응답 중 게임이 쓰는 테이블만 읽는다. 나머지 테이블, 필드, version은 무시한다.
    // 리플렉션으로만 쓰는 멤버가 IL2CPP 빌드에서 제거되지 않게 [Preserve]를 붙인다.
    [Preserve]
    internal sealed class DesignResponseDto
    {
        [Preserve, JsonProperty("tables", Required = Required.Always)] public DesignTablesDto Tables { get; set; }
    }

    [Preserve]
    internal sealed class DesignTablesDto
    {
        [Preserve, JsonProperty("constants", Required = Required.Always)] public List<DesignConstantDto> Constants { get; set; }
        [Preserve, JsonProperty("resource_spawns", Required = Required.Always)] public List<ResourceSpawnDto> ResourceSpawns { get; set; }
        [Preserve, JsonProperty("resource_levels", Required = Required.Always)] public List<ResourceLevelDto> ResourceLevels { get; set; }
        [Preserve, JsonProperty("facilities", Required = Required.Always)] public List<FacilityStatsDto> Facilities { get; set; }
        [Preserve, JsonProperty("facility_costs", Required = Required.Always)] public List<FacilityCostDto> FacilityCosts { get; set; }
    }

    [Preserve]
    internal sealed class DesignConstantDto
    {
        [Preserve, JsonProperty("key", Required = Required.Always)] public string Key { get; set; }
        [Preserve, JsonProperty("value", Required = Required.Always)] public double Value { get; set; }
    }

    [Preserve]
    internal sealed class ResourceSpawnDto
    {
        [Preserve, JsonProperty("min_ring", Required = Required.Always)] public int MinRing { get; set; }
        // null이면 상한이 없다. 필드가 아예 없으면 형식 오류다.
        [Preserve, JsonProperty("max_ring", Required = Required.AllowNull)] public int? MaxRing { get; set; }
        [Preserve, JsonProperty("tier", Required = Required.Always)] public int Tier { get; set; }
        [Preserve, JsonProperty("chance", Required = Required.Always)] public double Chance { get; set; }
        [Preserve, JsonProperty("guaranteed", Required = Required.Always)] public int Guaranteed { get; set; }
    }

    [Preserve]
    internal sealed class ResourceLevelDto
    {
        [Preserve, JsonProperty("tier", Required = Required.Always)] public int Tier { get; set; }
        [Preserve, JsonProperty("level", Required = Required.Always)] public int Level { get; set; }
        [Preserve, JsonProperty("cost", Required = Required.Always)] public double Cost { get; set; }
        [Preserve, JsonProperty("income", Required = Required.Always)] public double Income { get; set; }
    }

    [Preserve]
    internal sealed class FacilityStatsDto
    {
        [Preserve, JsonProperty("id", Required = Required.Always)] public string Id { get; set; }
        [Preserve, JsonProperty("base_cost", Required = Required.Always)] public double BaseCost { get; set; }
        [Preserve, JsonProperty("cost_rate", Required = Required.Always)] public double CostRate { get; set; }
        [Preserve, JsonProperty("effect_value", Required = Required.Always)] public double EffectValue { get; set; }
        [Preserve, JsonProperty("adj_value", Required = Required.Always)] public double AdjacencyValue { get; set; }
        [Preserve, JsonProperty("unlock_level", Required = Required.Always)] public int UnlockLevel { get; set; }
        [Preserve, JsonProperty("material_output", Required = Required.Always)] public double MaterialOutput { get; set; }
        [Preserve, JsonProperty("terrain_bonus", Required = Required.Always)] public double TerrainBonus { get; set; }
    }

    [Preserve]
    internal sealed class FacilityCostDto
    {
        [Preserve, JsonProperty("facility_id", Required = Required.Always)] public string FacilityId { get; set; }
        [Preserve, JsonProperty("material", Required = Required.Always)] public string Material { get; set; }
        [Preserve, JsonProperty("amount", Required = Required.Always)] public double Amount { get; set; }
    }
}
