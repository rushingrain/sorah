using System.Text.Json;
using KuGouMusic.Sdk.Models.Search;

namespace KuGouMusic.Sdk.Services;

/// <summary>
/// Search operations for KuGou Music.
/// </summary>
public interface ISearchService
{
    /// <summary>
    /// Performs a comprehensive search across songs, artists, albums, and playlists.
    /// Ported from KuGouMusicApi/module/search_complex.js.
    /// </summary>
    Task<ComplexSearchResult> SearchComplexAsync(
        string keywords,
        int page = 1,
        int pageSize = 30,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches KuGou Music by category and returns raw JSON items.
    /// Ported from KuGouMusicApi/module/search.js.
    /// </summary>
    Task<SearchResult<JsonElement>> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches KuGou Music by category and deserializes items into <typeparamref name="TItem"/>.
    /// Ported from KuGouMusicApi/module/search.js.
    /// </summary>
    Task<SearchResult<TItem>> SearchAsync<TItem>(
        SearchRequest request,
        CancellationToken cancellationToken = default);
}
