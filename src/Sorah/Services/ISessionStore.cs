using System.Threading;
using System.Threading.Tasks;
using Sorah.Models;

namespace Sorah.Services;

/// <summary>
/// Persists and loads local session state.
/// </summary>
public interface ISessionStore
{
    Task<PersistedSessionData?> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(PersistedSessionData data, CancellationToken cancellationToken = default);
}
