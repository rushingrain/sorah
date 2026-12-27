using System.Text.Json;
using System.Text.Json.Serialization;
using KuGouMusic.Sdk.Internal.Http;

namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Singer reference included in a song search result item.
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public sealed class SearchSingerInfo
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("ip_id")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long IpId { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}

/// <summary>
/// Song item returned by <see cref="SearchType.Song"/> searches.
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public sealed class SongSearchItem
{
    [JsonPropertyName("SongName")]
    public string? SongName { get; init; }

    [JsonPropertyName("OriSongName")]
    public string? OriSongName { get; init; }

    [JsonPropertyName("FileName")]
    public string? FileName { get; init; }

    [JsonPropertyName("SingerName")]
    public string? SingerName { get; init; }

    [JsonPropertyName("Singers")]
    public IReadOnlyList<SearchSingerInfo>? Singers { get; init; }

    [JsonPropertyName("AlbumName")]
    public string? AlbumName { get; init; }

    [JsonPropertyName("AlbumID")]
    public string? AlbumId { get; init; }

    [JsonPropertyName("FileHash")]
    public string? FileHash { get; init; }

    [JsonPropertyName("HQFileHash")]
    public string? HqFileHash { get; init; }

    [JsonPropertyName("SQFileHash")]
    public string? SqFileHash { get; init; }

    [JsonPropertyName("ResFileHash")]
    public string? ResFileHash { get; init; }

    [JsonPropertyName("MvHash")]
    public string? MvHash { get; init; }

    [JsonPropertyName("Duration")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int Duration { get; init; }

    [JsonPropertyName("FileSize")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long FileSize { get; init; }

    [JsonPropertyName("HQFileSize")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long HqFileSize { get; init; }

    [JsonPropertyName("SQFileSize")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long SqFileSize { get; init; }

    [JsonPropertyName("MixSongID")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long MixSongId { get; init; }

    [JsonPropertyName("EMixSongID")]
    public string? EMixSongId { get; init; }

    [JsonPropertyName("Audioid")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long AudioId { get; init; }

    [JsonPropertyName("Image")]
    public string? Image { get; init; }

    [JsonPropertyName("Privilege")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int Privilege { get; init; }

    [JsonPropertyName("PayType")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int PayType { get; init; }

    [JsonPropertyName("PublishAge")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int PublishAge { get; init; }

    [JsonPropertyName("Grp")]
    public IReadOnlyList<SongSearchItem>? Grp { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}
