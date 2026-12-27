namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Request parameters for searching songs, albums, playlists, lyrics, artists, or MVs.
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public sealed class SearchRequest
{
    /// <summary>
    /// Search keywords.
    /// </summary>
    public required string Keywords { get; init; }

    /// <summary>
    /// Search category. Defaults to <see cref="SearchType.Song"/>.
    /// </summary>
    public SearchType Type { get; init; } = SearchType.Song;

    /// <summary>
    /// 1-based page number. Values &lt;= 0 default to 1.
    /// </summary>
    public int Page { get; init; } = 1;

    /// <summary>
    /// Number of items per page. When null or &lt;= 0, defaults to 20 for <see cref="SearchType.Album"/> and 30 for all other types.
    /// </summary>
    public int? PageSize { get; init; }

    /// <summary>
    /// Whether query auto-correction is enabled (used by <see cref="SearchType.Song"/> and <see cref="SearchType.Album"/>). Defaults to 1.
    /// </summary>
    public int? IsCorrection { get; init; }

    /// <summary>
    /// Privilege filter flag (used by <see cref="SearchType.Song"/>). Defaults to 0.
    /// </summary>
    public int? PrivilegeFilter { get; init; }

    /// <summary>
    /// Area code (used by <see cref="SearchType.Song"/>). Values null or &lt;= 0 default to 1.
    /// </summary>
    public int? AreaCode { get; init; }

    /// <summary>
    /// Optional highlight tag such as <c>"em"</c> (used by <see cref="SearchType.Song"/> and <see cref="SearchType.Album"/>).
    /// </summary>
    public string? Tag { get; init; }

    /// <summary>
    /// Album category filter (used by <see cref="SearchType.Album"/>). Defaults to <c>"1"</c>.
    /// </summary>
    public string? Category { get; init; }

    /// <summary>
    /// Album sort order (used by <see cref="SearchType.Album"/>). Defaults to <see cref="AlbumSearchSortType.All"/>.
    /// </summary>
    public AlbumSearchSortType SortType { get; init; } = AlbumSearchSortType.All;

    /// <summary>
    /// Whether to include matching song information in album search (used by <see cref="SearchType.Album"/>).
    /// </summary>
    public bool SearchSong { get; init; }
}
