using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace Hexpanse.Network
{
    // 리플렉션으로만 쓰는 멤버가 IL2CPP 빌드에서 제거되지 않게 [Preserve]를 붙인다.
    [Preserve]
    internal sealed class CredentialsRequestDto
    {
        [Preserve, JsonProperty("email")] public string Email { get; set; }
        [Preserve, JsonProperty("password")] public string Password { get; set; }
    }

    [Preserve]
    internal sealed class RefreshRequestDto
    {
        [Preserve, JsonProperty("refresh_token")] public string RefreshToken { get; set; }
    }

    [Preserve]
    internal sealed class SessionResponseDto
    {
        [Preserve, JsonProperty("access_token")] public string AccessToken { get; set; }
        [Preserve, JsonProperty("refresh_token")] public string RefreshToken { get; set; }
    }
}
