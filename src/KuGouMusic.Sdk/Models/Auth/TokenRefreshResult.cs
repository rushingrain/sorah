using System.Text.Json.Serialization;

namespace KuGouMusic.Sdk.Models.Auth;

/// <summary>
/// Result returned when refreshing an authenticated session token.
/// Ported from KuGouMusicApi/module/login_token.js.
/// </summary>
public sealed class TokenRefreshResult
{
    [JsonPropertyName("userid")]
    public long UserId { get; init; }

    [JsonPropertyName("token")]
    public string Token { get; init; } = string.Empty;

    [JsonPropertyName("t1")]
    public string? T1 { get; init; }

    [JsonPropertyName("vip_type")]
    public int VipType { get; init; }

    [JsonPropertyName("vip_token")]
    public string? VipToken { get; init; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; init; }

    [JsonPropertyName("pic")]
    public string? AvatarUrl { get; init; }

    [JsonPropertyName("token_expire_time")]
    public long? TokenExpireTime { get; init; }
}
