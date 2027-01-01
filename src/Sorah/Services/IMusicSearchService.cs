using System.Threading;
using System.Threading.Tasks;
using Sorah.Models;

namespace Sorah.Services;

/// <summary>
/// Application-layer search service wrapping <see cref="KuGouMusic.Sdk.KuGouClient"/>
/// and projecting API payloads into lean UI domain models.
/// </summary>
public interface IMusicSearchService
{
    Task<ComplexSearchSnapshot> SearchComplexAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        CancellationToken cancellationToken = default);

    Task<SearchPageResult<TrackItem>> SearchSongsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        int startIndex = 1,
        CancellationToken cancellationToken = default);

    Task<SearchPageResult<SearchPlaylistRowItem>> SearchPlaylistsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        int startIndex = 1,
        CancellationToken cancellationToken = default);

    Task<SearchPageResult<SearchAlbumItem>> SearchAlbumsAsync(
        string keyword,
        int page = 1,
        int pageSize = 20,
        int startIndex = 1,
        CancellationToken cancellationToken = default);

    Task<SearchPageResult<SearchArtistItem>> SearchArtistsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        CancellationToken cancellationToken = default);

    Task<SearchPageResult<SearchMvItem>> SearchMvsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        CancellationToken cancellationToken = default);

    Task<SearchPageResult<SearchLyricRowItem>> SearchLyricsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        int startIndex = 1,
        CancellationToken cancellationToken = default);
}
