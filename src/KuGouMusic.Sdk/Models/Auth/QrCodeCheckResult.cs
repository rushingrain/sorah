using System.Text.Json.Serialization;

namespace KuGouMusic.Sdk.Models.Auth;

/// <summary>
/// Polling result for a QR code login session.
/// </summary>
public sealed class QrCodeCheckResult
{
    [JsonPropertyName("status")]
    public QrCodeLoginStatus Status { get; init; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; init; }

    [JsonPropertyName("pic")]
    public string? AvatarUrl { get; init; }

    [JsonPropertyName("token")]
    public string? Token { get; init; }

    [JsonPropertyName("userid")]
    public long UserId { get; init; }
}
