namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Supported search categories for the KuGou search endpoint.
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public enum SearchType
{
    /// <summary>
    /// Song search (<c>song</c>, routed to <c>/v2/search/song</c>).
    /// </summary>
    Song,

    /// <summary>
    /// Album search (<c>album</c>, routed to <c>/v1/search/album</c>).
    /// </summary>
    Album,

    /// <summary>
    /// Playlist / special search (<c>special</c>, routed to <c>/v1/search/special</c>).
    /// </summary>
    Special,

    /// <summary>
    /// Lyric search (<c>lyric</c>, routed to <c>/v1/search/lyric</c>).
    /// </summary>
    Lyric,

    /// <summary>
    /// Artist / author search (<c>author</c>, routed to <c>/v1/search/author</c>).
    /// </summary>
    Author,

    /// <summary>
    /// Music video search (<c>mv</c>, routed to <c>/v1/search/mv</c>).
    /// </summary>
    Mv,
}
