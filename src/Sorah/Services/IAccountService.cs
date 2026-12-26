using System;
using System.Threading;
using System.Threading.Tasks;
using KuGouMusic.Sdk.Models.Auth;
using Sorah.Models;

namespace Sorah.Services;

/// <summary>
/// Manages user authentication state, QR login, silent token refresh, and logout.
/// </summary>
public interface IAccountService : IDisposable
{
    AccountState CurrentState { get; }

    event EventHandler<AccountState>? StateChanged;

    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<QrCodeKeyResult> CreateQrCodeAsync(CancellationToken cancellationToken = default);
    Task<QrCodeCheckResult> CheckQrCodeAsync(string qrCodeKey, CancellationToken cancellationToken = default);
    Task LogoutAsync(CancellationToken cancellationToken = default);
    void ClearNotice();
}
