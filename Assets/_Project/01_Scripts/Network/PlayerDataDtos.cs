using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace Hexpanse.Network
{
    // 리플렉션으로만 쓰는 멤버가 IL2CPP 빌드에서 제거되지 않게 [Preserve]를 붙인다.
    // 필수 필드가 없거나 null이면 읽기가 JsonException으로 실패한다.
    [Preserve]
    internal sealed class PlayerResponseDto
    {
        [Preserve, JsonProperty("data", Required = Required.Always)] public PlayerDataDto Data { get; set; }
        [Preserve, JsonProperty("offline_seconds", Required = Required.Always)] public int OfflineSeconds { get; set; }
    }

    [Preserve]
    internal sealed class PlayerDataDto
    {
        [Preserve, JsonProperty("save_version", Required = Required.Always)] public int SaveVersion { get; set; }
        [Preserve, JsonProperty("population", Required = Required.Always)] public double Population { get; set; }
        [Preserve, JsonProperty("money", Required = Required.Always)] public double Money { get; set; }
        // 수도 업그레이드가 없던 때의 저장 데이터에는 없다.
        [Preserve, JsonProperty("capital_level")] public int? CapitalLevel { get; set; }
        // 시설 자원이 없던 때의 저장 데이터에는 없다.
        [Preserve, JsonProperty("wheat")] public double? Wheat { get; set; }
        [Preserve, JsonProperty("iron")] public double? Iron { get; set; }
        // 시설이 4종이던 때의 저장 데이터에는 없다.
        [Preserve, JsonProperty("wood")] public double? Wood { get; set; }
        [Preserve, JsonProperty("stone")] public double? Stone { get; set; }
        [Preserve, JsonProperty("fish")] public double? Fish { get; set; }
        [Preserve, JsonProperty("leather")] public double? Leather { get; set; }
        [Preserve, JsonProperty("tools")] public double? Tools { get; set; }
        [Preserve, JsonProperty("knowledge")] public double? Knowledge { get; set; }
        [Preserve, JsonProperty("map", Required = Required.Always)] public PlayerMapDto Map { get; set; }
        [Preserve, JsonProperty("owned_tiles", Required = Required.Always)] public List<TileCoordDto> OwnedTiles { get; set; }
        [Preserve, JsonProperty("resources", Required = Required.Always)] public List<DevelopedTileDto> Resources { get; set; }
        [Preserve, JsonProperty("facilities", Required = Required.Always)] public List<PlacedFacilityDto> Facilities { get; set; }
        // 영향력이 없던 때의 저장 데이터에는 없다.
        [Preserve, JsonProperty("influence")] public List<TileInfluenceDto> Influence { get; set; }
        // 다른 국가가 없던 때의 저장 데이터에는 없다.
        [Preserve, JsonProperty("rivals")] public List<RivalTerritoryDto> Rivals { get; set; }
        // 반란군의 타일이 있는 저장 데이터에만 있다.
        [Preserve, JsonProperty("rebels", NullValueHandling = NullValueHandling.Ignore)] public List<TileCoordDto> Rebels { get; set; }
        // 축제를 한 번이라도 연 저장 데이터에만 있다.
        [Preserve, JsonProperty("festival", NullValueHandling = NullValueHandling.Ignore)] public FestivalDto Festival { get; set; }
        // 업적이 없던 때의 저장 데이터에는 없다.
        [Preserve, JsonProperty("achievements", NullValueHandling = NullValueHandling.Ignore)] public List<AchievementDto> Achievements { get; set; }
        [Preserve, JsonProperty("settings", Required = Required.Always)] public PlayerSettingsDto Settings { get; set; }
    }

    [Preserve]
    internal sealed class PlayerMapDto
    {
        [Preserve, JsonProperty("seed", Required = Required.Always)] public int Seed { get; set; }
        [Preserve, JsonProperty("radius", Required = Required.Always)] public int Radius { get; set; }
    }

    [Preserve]
    internal sealed class DevelopedTileDto
    {
        [Preserve, JsonProperty("q", Required = Required.Always)] public int Q { get; set; }
        [Preserve, JsonProperty("r", Required = Required.Always)] public int R { get; set; }
        [Preserve, JsonProperty("level", Required = Required.Always)] public int Level { get; set; }
    }

    [Preserve]
    internal sealed class PlacedFacilityDto
    {
        [Preserve, JsonProperty("type", Required = Required.Always)] public string Type { get; set; }
        [Preserve, JsonProperty("q", Required = Required.Always)] public int Q { get; set; }
        [Preserve, JsonProperty("r", Required = Required.Always)] public int R { get; set; }
    }

    [Preserve]
    internal sealed class TileInfluenceDto
    {
        [Preserve, JsonProperty("q", Required = Required.Always)] public int Q { get; set; }
        [Preserve, JsonProperty("r", Required = Required.Always)] public int R { get; set; }
        [Preserve, JsonProperty("progress", Required = Required.Always)] public double Progress { get; set; }
        // 고정한 내 타일에만 있다.
        [Preserve, JsonProperty("hold_seconds", DefaultValueHandling = DefaultValueHandling.Ignore)] public double HoldSeconds { get; set; }
    }

    [Preserve]
    internal sealed class RivalTerritoryDto
    {
        [Preserve, JsonProperty("capital", Required = Required.Always)] public TileCoordDto Capital { get; set; }
        [Preserve, JsonProperty("tiles", Required = Required.Always)] public List<TileCoordDto> Tiles { get; set; }
    }

    [Preserve]
    internal sealed class FestivalDto
    {
        [Preserve, JsonProperty("count", Required = Required.Always)] public int Count { get; set; }
        [Preserve, JsonProperty("remaining_seconds", Required = Required.Always)] public double RemainingSeconds { get; set; }
    }

    [Preserve]
    internal sealed class AchievementDto
    {
        [Preserve, JsonProperty("id", Required = Required.Always)] public string Id { get; set; }
        [Preserve, JsonProperty("value", Required = Required.Always)] public double Value { get; set; }
    }

    [Preserve]
    internal sealed class PlayerSettingsDto
    {
        [Preserve, JsonProperty("auto_expand", Required = Required.Always)] public bool AutoExpand { get; set; }
        [Preserve, JsonProperty("auto_place", Required = Required.Always)] public bool AutoPlace { get; set; }
        [Preserve, JsonProperty("auto_develop")] public bool AutoDevelop { get; set; }
        [Preserve, JsonProperty("auto_construct")] public bool AutoConstruct { get; set; }
    }

    [Preserve]
    internal sealed class TileCoordDto
    {
        [Preserve, JsonProperty("q", Required = Required.Always)] public int Q { get; set; }
        [Preserve, JsonProperty("r", Required = Required.Always)] public int R { get; set; }
    }
}
