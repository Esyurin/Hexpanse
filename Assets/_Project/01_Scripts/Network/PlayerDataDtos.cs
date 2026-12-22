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
    }

    [Preserve]
    internal sealed class PlayerDataDto
    {
        [Preserve, JsonProperty("save_version", Required = Required.Always)] public int SaveVersion { get; set; }
        [Preserve, JsonProperty("population", Required = Required.Always)] public double Population { get; set; }
        [Preserve, JsonProperty("money", Required = Required.Always)] public double Money { get; set; }
        [Preserve, JsonProperty("map", Required = Required.Always)] public PlayerMapDto Map { get; set; }
        [Preserve, JsonProperty("owned_tiles", Required = Required.Always)] public List<TileCoordDto> OwnedTiles { get; set; }
        [Preserve, JsonProperty("resources", Required = Required.Always)] public List<DevelopedTileDto> Resources { get; set; }
        [Preserve, JsonProperty("facilities", Required = Required.Always)] public List<PlacedFacilityDto> Facilities { get; set; }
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
    internal sealed class PlayerSettingsDto
    {
        // 아직 게임에 없는 상태라 기본값을 쓰기만 한다. set이 없어 읽은 값은 무시한다.
        [Preserve, JsonProperty("auto_expand")] public bool AutoExpand => false;
        [Preserve, JsonProperty("auto_place", Required = Required.Always)] public bool AutoPlace { get; set; }
    }

    [Preserve]
    internal sealed class TileCoordDto
    {
        [Preserve, JsonProperty("q", Required = Required.Always)] public int Q { get; set; }
        [Preserve, JsonProperty("r", Required = Required.Always)] public int R { get; set; }
    }
}
