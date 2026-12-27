using System.Text.Json;
using System.Text.Json.Serialization;
using KuGouMusic.Sdk.Internal.Http;

namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Music video item returned by <see cref="SearchType.Mv"/> searches.
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public sealed class MvSearchItem
{
    [JsonPropertyName("MvHash")]
    public string? MvHash { get; init; }

    [JsonPropertyName("MvName")]
    public string? MvName { get; init; }

    [JsonPropertyName("SingerName")]
    public string? SingerName { get; init; }

    [JsonPropertyName("Duration")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int Duration { get; init; }

    [JsonPropertyName("Pic")]
    public string? Pic { get; init; }

    [JsonPropertyName("VideoID")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long VideoId { get; init; }

    [JsonPropertyName("AlbumAudioID")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long AlbumAudioId { get; init; }

    [JsonPropertyName("PublishDate")]
    public string? PublishDate { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}
