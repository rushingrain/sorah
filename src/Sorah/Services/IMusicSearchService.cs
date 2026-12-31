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
}
