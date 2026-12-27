using System.Globalization;
using System.Text.Json;
using KuGouMusic.Sdk.Configuration;
using KuGouMusic.Sdk.Exceptions;
using KuGouMusic.Sdk.Internal.Crypto;
using KuGouMusic.Sdk.Internal.Http;
using KuGouMusic.Sdk.Models;
using KuGouMusic.Sdk.Models.Search;

namespace KuGouMusic.Sdk.Services;

/// <summary>
/// Search service implementation for KuGou Music.
/// </summary>
internal sealed class SearchService : ISearchService
{
    private readonly KuGouRequestExecutor _executor;
    private readonly KuGouClientOptions _options;

    public SearchService(KuGouRequestExecutor executor, KuGouClientOptions options)
    {
        _executor = executor;
        _options = options;
    }

    /// <inheritdoc />
    /// <remarks>Ported from KuGouMusicApi/module/search_complex.js.</remarks>
    public async Task<ComplexSearchResult> SearchComplexAsync(
        string keywords,
        int page = 1,
        int pageSize = 30,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keywords);

        int effectivePage = page > 0 ? page : 1;
        int effectivePageSize = pageSize > 0 ? pageSize : 30;

        var query = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["platform"] = KuGouProtocolConstants.DefaultSearchPlatform,
            ["keyword"] = keywords,
            ["page"] = effectivePage.ToString(CultureInfo.InvariantCulture),
            ["pagesize"] = effectivePageSize.ToString(CultureInfo.InvariantCulture),
            ["cursor"] = "0",
        };

        var request = new KuGouRequest(
            Method: HttpMethod.Get,
            Path: "/v6/search/complex",
            BaseUri: _options.ComplexSearchBaseUri,
            QueryParameters: query,
            EncryptType: KuGouEncryptType.Android);

        KuGouApiResponse<JsonElement> response = await _executor
            .SendAsync<JsonElement>(request, cancellationToken)
            .ConfigureAwait(false);

        if (response.Data.ValueKind != JsonValueKind.Object)
        {
            throw new KuGouApiException("Complex search endpoint returned empty or invalid data.");
        }

        string rawJson = response.Data.GetRawText();
        ComplexSearchResult? result;
        try
        {
            result = JsonSerializer.Deserialize<ComplexSearchResult>(rawJson, KuGouJsonOptions.Response);
        }
        catch (JsonException ex)
        {
            throw new KuGouApiException(
                "Failed to deserialize complex search response.",
                rawBody: rawJson,
                innerException: ex);
        }

        if (result is null)
        {
            throw new KuGouApiException("Complex search endpoint returned empty data.", rawBody: rawJson);
        }

        result.RawData = response.Data.Clone();
        return result;
    }

    /// <inheritdoc />
    /// <remarks>Ported from KuGouMusicApi/module/search.js.</remarks>
    public Task<SearchResult<JsonElement>> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default)
    {
        return SearchAsync<JsonElement>(request, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>Ported from KuGouMusicApi/module/search.js.</remarks>
    public async Task<SearchResult<TItem>> SearchAsync<TItem>(
        SearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Keywords);

        if (!Enum.IsDefined(request.Type))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.Type,
                "Unsupported KuGou search type.");
        }

        (string path, Dictionary<string, string> query) = BuildSearchRequestParameters(request, _options.Platform);

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["x-router"] = KuGouProtocolConstants.ComplexSearchRouterHost,
        };

        var httpRequest = new KuGouRequest(
            Method: HttpMethod.Get,
            Path: path,
            QueryParameters: query,
            Headers: headers,
            EncryptType: KuGouEncryptType.Android);

        KuGouApiResponse<JsonElement> response = await _executor
            .SendAsync<JsonElement>(httpRequest, cancellationToken)
            .ConfigureAwait(false);

        if (response.Data.ValueKind != JsonValueKind.Object)
        {
            throw new KuGouApiException("Search endpoint returned empty or invalid data.");
        }

        string rawJson = response.Data.GetRawText();
        SearchResult<TItem>? result;
        try
        {
            result = JsonSerializer.Deserialize<SearchResult<TItem>>(rawJson, KuGouJsonOptions.Response);
        }
        catch (JsonException ex)
        {
            throw new KuGouApiException(
                "Failed to deserialize search response.",
                rawBody: rawJson,
                innerException: ex);
        }

        if (result is null)
        {
            throw new KuGouApiException("Search endpoint returned empty data.", rawBody: rawJson);
        }

        if (!response.Data.TryGetProperty("lists", out _)
            && response.Data.TryGetProperty("list", out JsonElement listElement)
            && listElement.ValueKind == JsonValueKind.Array)
        {
            try
            {
                result.Lists = JsonSerializer.Deserialize<IReadOnlyList<TItem>>(
                        listElement.GetRawText(),
                        KuGouJsonOptions.Response)
                    ?? [];
            }
            catch (JsonException ex)
            {
                throw new KuGouApiException(
                    "Failed to deserialize search list items.",
                    rawBody: rawJson,
                    innerException: ex);
            }
        }
        else if (result.Lists is null)
        {
            result.Lists = [];
        }

        result.RawData = response.Data.Clone();
        return result;
    }

    private static (string Path, Dictionary<string, string> Query) BuildSearchRequestParameters(
        SearchRequest request,
        KuGouPlatform platform)
    {
        int effectivePage = request.Page > 0 ? request.Page : 1;
        bool isLite = platform == KuGouPlatform.Lite;

        if (request.Type == SearchType.Song)
        {
            int effectivePageSize = request.PageSize is > 0 ? request.PageSize.Value : 30;
            int effectiveIsCorrection = request.IsCorrection ?? 1;
            int effectivePrivilegeFilter = request.PrivilegeFilter ?? 0;
            int effectiveAreaCode = request.AreaCode is > 0 ? request.AreaCode.Value : 1;

            var query = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["keyword"] = request.Keywords,
                ["page"] = effectivePage.ToString(CultureInfo.InvariantCulture),
                ["pagesize"] = effectivePageSize.ToString(CultureInfo.InvariantCulture),
                ["platform"] = KuGouProtocolConstants.DefaultSearchPlatform,
                ["iscorrection"] = effectiveIsCorrection.ToString(CultureInfo.InvariantCulture),
                ["privilegefilter"] = effectivePrivilegeFilter.ToString(CultureInfo.InvariantCulture),
                ["area_code"] = effectiveAreaCode.ToString(CultureInfo.InvariantCulture),
                ["dopicfull"] = "1",
            };

            if (!string.IsNullOrEmpty(request.Tag))
            {
                query["tag"] = request.Tag;
            }

            if (isLite)
            {
                query["clientver"] = KuGouProtocolConstants.LiteSearchClientVer.ToString(CultureInfo.InvariantCulture);
            }

            return ("/v2/search/song", query);
        }

        if (request.Type == SearchType.Album)
        {
            int effectivePageSize = request.PageSize is > 0 ? request.PageSize.Value : 20;
            int effectiveIsCorrection = request.IsCorrection ?? 1;
            string effectiveCategory = !string.IsNullOrEmpty(request.Category) ? request.Category : "1";
            string effectiveSortType = request.SortType == AlbumSearchSortType.Latest ? "1" : "0";
            string effectiveSearchSong = request.SearchSong ? "1" : "0";

            var query = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["keyword"] = request.Keywords,
                ["page"] = effectivePage.ToString(CultureInfo.InvariantCulture),
                ["pagesize"] = effectivePageSize.ToString(CultureInfo.InvariantCulture),
                ["platform"] = KuGouProtocolConstants.DefaultSearchPlatform,
                ["iscorrection"] = effectiveIsCorrection.ToString(CultureInfo.InvariantCulture),
                ["category"] = effectiveCategory,
                ["sorttype"] = effectiveSortType,
                ["searchsong"] = effectiveSearchSong,
            };

            if (!string.IsNullOrEmpty(request.Tag))
            {
                query["tag"] = request.Tag;
            }

            if (isLite)
            {
                query["clientver"] = KuGouProtocolConstants.LiteSearchClientVer.ToString(CultureInfo.InvariantCulture);
            }

            return ("/v1/search/album", query);
        }

        string typeSlug = request.Type switch
        {
            SearchType.Special => "special",
            SearchType.Lyric => "lyric",
            SearchType.Author => "author",
            SearchType.Mv => "mv",
            _ => throw new ArgumentOutOfRangeException(
                nameof(request),
                request.Type,
                "Unsupported KuGou search type."),
        };

        int defaultPageSize = request.PageSize is > 0 ? request.PageSize.Value : 30;
        var fallbackQuery = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["albumhide"] = "0",
            ["iscorrection"] = "1",
            ["keyword"] = request.Keywords,
            ["nocollect"] = "0",
            ["page"] = effectivePage.ToString(CultureInfo.InvariantCulture),
            ["pagesize"] = defaultPageSize.ToString(CultureInfo.InvariantCulture),
            ["platform"] = KuGouProtocolConstants.DefaultSearchPlatform,
        };

        return ($"/v1/search/{typeSlug}", fallbackQuery);
    }
}
