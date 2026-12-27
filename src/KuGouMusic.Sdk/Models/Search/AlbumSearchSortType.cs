namespace KuGouMusic.Sdk.Models.Search;

/// <summary>
/// Sort order for KuGou album search (<c>sorttype</c>).
/// Ported from KuGouMusicApi/module/search.js.
/// </summary>
public enum AlbumSearchSortType
{
    /// <summary>
    /// All matching albums (<c>0</c>).
    /// </summary>
    All = 0,

    /// <summary>
    /// Latest albums first (<c>1</c>).
    /// </summary>
    Latest = 1,
}
