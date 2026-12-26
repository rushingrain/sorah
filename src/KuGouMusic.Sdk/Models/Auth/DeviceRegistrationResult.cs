using System.Text.Json.Serialization;

namespace KuGouMusic.Sdk.Models.Auth;

/// <summary>
/// Result returned when registering a device to obtain a dfid.
/// Ported from KuGouMusicApi/module/register_dev.js.
/// </summary>
public sealed class DeviceRegistrationResult
{
    [JsonPropertyName("dfid")]
    public string Dfid { get; init; } = string.Empty;
}
