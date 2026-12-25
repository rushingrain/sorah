using System.Text.Json.Serialization;
using KuGouMusic.Sdk.Configuration;

namespace KuGouMusic.Sdk.Models.Auth;

/// <summary>
/// Result returned when generating a QR code login key.
/// </summary>
public sealed class QrCodeKeyResult
{
    [JsonPropertyName("qrcode")]
    public string Key { get; init; } = string.Empty;

    [JsonPropertyName("qrcode_img")]
    public string? QrcodeImageUrl { get; init; }

    /// <summary>
    /// Login URL to encode into a QR code image for scanning.
    /// </summary>
    [JsonIgnore]
    public string LoginUrl =>
        $"{KuGouProtocolConstants.QrLoginBaseUrl}?qrcode={Uri.EscapeDataString(Key)}";
}
