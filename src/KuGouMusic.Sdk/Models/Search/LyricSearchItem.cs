using System.Text.Json;
using System.Text.Json.Serialization;
using KuGouMusic.Sdk.Internal.Http;

namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Lyric item returned by <see cref="SearchType.Lyric"/> searches.
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public sealed class LyricSearchItem
{
    [JsonPropertyName("SongName")]
    public string? SongName { get; init; }

    [JsonPropertyName("SingerName")]
    public string? SingerName { get; init; }

    [JsonPropertyName("AlbumName")]
    public string? AlbumName { get; init; }

    [JsonPropertyName("AlbumID")]
    public string? AlbumId { get; init; }

    [JsonPropertyName("FileHash")]
    public string? FileHash { get; init; }

    [JsonPropertyName("Duration")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int Duration { get; init; }

    [JsonPropertyName("MixSongID")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long MixSongId { get; init; }

    [JsonPropertyName("lyric")]
    public string? Lyric { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}
