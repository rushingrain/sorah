using System.Text.Json;
using System.Text.Json.Serialization;
using KuGouMusic.Sdk.Internal.Http;

namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Artist / author item returned by <see cref="SearchType.Author"/> searches.
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public sealed class AuthorSearchItem
{
    [JsonPropertyName("AuthorId")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long AuthorId { get; init; }

    [JsonPropertyName("AuthorName")]
    public string? AuthorName { get; init; }

    [JsonPropertyName("Avatar")]
    public string? Avatar { get; init; }

    [JsonPropertyName("AudioCount")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int AudioCount { get; init; }

    [JsonPropertyName("AlbumCount")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int AlbumCount { get; init; }

    [JsonPropertyName("VideoCount")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int VideoCount { get; init; }

    [JsonPropertyName("FansNum")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long FansNum { get; init; }

    [JsonPropertyName("Heat")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long Heat { get; init; }

    [JsonPropertyName("IsSettledAuthor")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int IsSettledAuthor { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}
