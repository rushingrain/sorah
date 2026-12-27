using System.Text.Json;
using System.Text.Json.Serialization;
using KuGouMusic.Sdk.Internal.Http;

namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Playlist (special) item returned by <see cref="SearchType.Special"/> searches.
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public sealed class SpecialSearchItem
{
    [JsonPropertyName("specialid")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long SpecialId { get; init; }

    [JsonPropertyName("specialname")]
    public string? SpecialName { get; init; }

    [JsonPropertyName("gid")]
    public string? Gid { get; init; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; init; }

    [JsonPropertyName("userid")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long UserId { get; init; }

    [JsonPropertyName("img")]
    public string? Img { get; init; }

    [JsonPropertyName("intro")]
    public string? Intro { get; init; }

    [JsonPropertyName("song_count")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int SongCount { get; init; }

    [JsonPropertyName("play_count")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long PlayCount { get; init; }

    [JsonPropertyName("collect_count")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long CollectCount { get; init; }

    [JsonPropertyName("publishtime")]
    public string? PublishTime { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}
