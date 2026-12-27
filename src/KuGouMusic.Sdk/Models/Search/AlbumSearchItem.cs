using System.Text.Json;
using System.Text.Json.Serialization;
using KuGouMusic.Sdk.Internal.Http;

namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Album item returned by <see cref="SearchType.Album"/> searches.
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public sealed class AlbumSearchItem
{
    [JsonPropertyName("albumid")]
    public string? AlbumId { get; init; }

    [JsonPropertyName("albumname")]
    public string? AlbumName { get; init; }

    [JsonPropertyName("singer")]
    public string? Singer { get; init; }

    [JsonPropertyName("img")]
    public string? Img { get; init; }

    [JsonPropertyName("publish_time")]
    public string? PublishTime { get; init; }

    [JsonPropertyName("songcount")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int SongCount { get; init; }

    [JsonPropertyName("company")]
    public string? Company { get; init; }

    [JsonPropertyName("intro")]
    public string? Intro { get; init; }

    [JsonPropertyName("language")]
    public string? Language { get; init; }

    [JsonPropertyName("category")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int Category { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}
