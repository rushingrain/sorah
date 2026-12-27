using System.Text.Json;
using System.Text.Json.Serialization;
using KuGouMusic.Sdk.Internal.Http;

namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Response payload returned by the KuGou complex search endpoint.
/// Ported from KuGouMusicApi/module/search_complex.js.
/// </summary>
public sealed class ComplexSearchResult
{
    [JsonPropertyName("total")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int Total { get; init; }

    [JsonPropertyName("page")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int Page { get; init; }

    [JsonPropertyName("pagesize")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int PageSize { get; init; }

    [JsonPropertyName("is_tag")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int IsTag { get; init; }

    [JsonPropertyName("istagresult")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int IsTagResult { get; init; }

    [JsonPropertyName("allowerr")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int AllowError { get; init; }

    [JsonPropertyName("correctiontype")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int CorrectionType { get; init; }

    [JsonPropertyName("correctiontip")]
    public string? CorrectionTip { get; init; }

    [JsonPropertyName("correctionforce")]
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int CorrectionForce { get; init; }

    [JsonPropertyName("tab")]
    public JsonElement? Tab { get; init; }

    [JsonPropertyName("aggregation")]
    public JsonElement? Aggregation { get; init; }

    [JsonPropertyName("lists")]
    [JsonConverter(typeof(FlexibleJsonElementListConverter))]
    public IReadOnlyList<JsonElement> Lists { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }

    /// <summary>
    /// Raw JSON <c>data</c> object returned by the complex search endpoint.
    /// </summary>
    [JsonIgnore]
    public JsonElement RawData { get; internal set; }
}
