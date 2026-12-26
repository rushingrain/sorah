using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using KuGouMusic.Sdk;
using KuGouMusic.Sdk.Exceptions;
using KuGouMusic.Sdk.Models.Auth;
using KuGouMusic.Sdk.Models.User;
using KuGouMusic.Sdk.Session;
using Sorah.Models;

namespace Sorah.Services;

/// <summary>
/// Singleton authentication lifecycle manager backed by <see cref="KuGouClient"/> and <see cref="ISessionStore"/>.
/// </summary>
public sealed class AccountService : IAccountService
{
    private const string UnsetDfid = "-";
    private const int ErrorCodeLoginExpired = 20017;
    private const int ErrorCodeLoginInvalid = 20018;
    private const int ErrorCodeAccountFrozen = 34105;

    private static readonly TimeSpan SessionTtl = TimeSpan.FromDays(14);
    private static readonly TimeSpan RefreshThreshold = TimeSpan.FromHours(12);
    private static readonly TimeSpan RefreshCheckInterval = TimeSpan.FromHours(6);

    private readonly KuGouClient _client;
    private readonly ISessionStore _sessionStore;
    private readonly Lock _stateLock = new();
    private readonly SemaphoreSlim _refreshGate = new(1, 1);

    private long _authVersion;
    private CancellationTokenSource? _sessionCts;
    private DateTimeOffset _lastRefreshedAtUtc;
    private DateTimeOffset _expiresAtUtc;
    private CancellationTokenSource? _timerCts;
    private Task? _timerTask;
    private bool _disposed;

    public AccountState CurrentState { get; private set; } = new(false, null);

    public event EventHandler<AccountState>? StateChanged;

    public AccountService(KuGouClient client, ISessionStore sessionStore)
    {
        _client = client;
        _sessionStore = sessionStore;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        PersistedSessionData? stored = await _sessionStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        string currentPlatform = _client.Options.Platform.ToString();
        bool hasValidStoredAuth = false;
        long authVersion = 0;
        CancellationToken sessionToken = CancellationToken.None;

        if (stored is not null)
        {
            RestoreDeviceFromStorage(stored.Device);

            if (stored.Auth is not null)
            {
                bool platformMatches = string.Equals(
                    stored.Platform,
                    currentPlatform,
                    StringComparison.OrdinalIgnoreCase);
                bool hasCredentials = stored.Auth.UserId > 0 && !string.IsNullOrWhiteSpace(stored.Auth.Token);
                bool notExpired = DateTimeOffset.UtcNow < stored.Auth.ExpiresAtUtc;

                if (platformMatches && hasCredentials && notExpired)
                {
                    KuGouSessionState currentDevice = _client.Session.ExportState();
                    _client.Session.Restore(currentDevice with
                    {
                        UserId = stored.Auth.UserId,
                        Token = stored.Auth.Token,
                        T1 = stored.Auth.T1,
                        VipType = stored.Auth.VipType,
                        VipToken = stored.Auth.VipToken,
                    });

                    lock (_stateLock)
                    {
                        _lastRefreshedAtUtc = stored.Auth.LastRefreshedAtUtc;
                        _expiresAtUtc = stored.Auth.ExpiresAtUtc;
                    }

                    (authVersion, sessionToken) = BeginNewAuthSession();

                    var cachedProfile = new UserProfile(
                        stored.Auth.UserId,
                        !string.IsNullOrWhiteSpace(stored.ProfileCache?.Nickname)
                            ? stored.ProfileCache.Nickname
                            : FormatFallbackNickname(stored.Auth.UserId),
                        NormalizeAvatarUrl(stored.ProfileCache?.AvatarUrl));

                    PublishState(new AccountState(true, cachedProfile));
                    StartRefreshTimer(authVersion);
                    hasValidStoredAuth = true;
                }
                else
                {
                    await SaveCurrentSessionAsync(profileCache: null, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        await RunStartupSyncAsync(hasValidStoredAuth, authVersion, sessionToken, cancellationToken).ConfigureAwait(false);
    }

    public async Task<QrCodeKeyResult> CreateQrCodeAsync(CancellationToken cancellationToken = default)
    {
        await EnsureDfidAsync(cancellationToken).ConfigureAwait(false);
        return await _client.Auth.CreateQrCodeKeyAsync(QrCodeLoginType.App, cancellationToken).ConfigureAwait(false);
    }

    public async Task<QrCodeCheckResult> CheckQrCodeAsync(string qrCodeKey, CancellationToken cancellationToken = default)
    {
        QrCodeCheckResult result = await _client.Auth
            .CheckQrCodeAsync(qrCodeKey, cancellationToken)
            .ConfigureAwait(false);

        if (result.Status == QrCodeLoginStatus.Confirmed && !string.IsNullOrWhiteSpace(result.Token))
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            lock (_stateLock)
            {
                _lastRefreshedAtUtc = now;
                _expiresAtUtc = now + SessionTtl;
            }

            (long authVersion, CancellationToken sessionToken) = BeginNewAuthSession();

            var profile = new UserProfile(
                result.UserId,
                !string.IsNullOrWhiteSpace(result.Nickname) ? result.Nickname : FormatFallbackNickname(result.UserId),
                NormalizeAvatarUrl(result.AvatarUrl));

            await SaveCurrentSessionAsync(profile, cancellationToken).ConfigureAwait(false);
            StartRefreshTimer(authVersion);
            PublishState(new AccountState(true, profile));

            _ = SyncUserProfileInBackgroundAsync(authVersion, sessionToken);
        }

        return result;
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        CancelActiveAuthSession();
        await StopRefreshTimerAsync(waitForLoop: true).ConfigureAwait(false);

        await _refreshGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _client.Session.ClearAuth();

            lock (_stateLock)
            {
                _lastRefreshedAtUtc = default;
                _expiresAtUtc = default;
            }

            await SaveCurrentSessionAsync(profileCache: null, cancellationToken).ConfigureAwait(false);
            PublishState(new AccountState(false, null, null));
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    public void ClearNotice()
    {
        AccountState current = CurrentState;
        if (current.NoticeMessage is null)
        {
            return;
        }

        PublishState(current with { NoticeMessage = null });
    }

    private (long Version, CancellationToken Token) BeginNewAuthSession()
    {
        CancellationTokenSource? previousCts;
        long version;
        CancellationToken token;

        lock (_stateLock)
        {
            version = Interlocked.Increment(ref _authVersion);
            previousCts = _sessionCts;
            _sessionCts = new CancellationTokenSource();
            token = _sessionCts.Token;
        }

        CancelAndDispose(previousCts);
        return (version, token);
    }

    private void CancelActiveAuthSession()
    {
        CancellationTokenSource? previousCts;
        lock (_stateLock)
        {
            Interlocked.Increment(ref _authVersion);
            previousCts = _sessionCts;
            _sessionCts = null;
        }

        CancelAndDispose(previousCts);
    }

    private bool IsAuthVersionCurrent(long expectedVersion)
        => Volatile.Read(ref _authVersion) == expectedVersion && _client.Session.IsAuthenticated;

    private static void CancelAndDispose(CancellationTokenSource? cts)
    {
        if (cts is null)
        {
            return;
        }

        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
        finally
        {
            cts.Dispose();
        }
    }

    private async Task RunStartupSyncAsync(
        bool isLoggedIn,
        long expectedVersion,
        CancellationToken sessionToken,
        CancellationToken cancellationToken)
    {
        try
        {
            bool dfidUpdated = await EnsureDfidAsync(cancellationToken).ConfigureAwait(false);
            if (dfidUpdated && !isLoggedIn)
            {
                await SaveCurrentSessionAsync(profileCache: null, cancellationToken).ConfigureAwait(false);
            }

            if (!isLoggedIn || !IsAuthVersionCurrent(expectedVersion))
            {
                return;
            }

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(sessionToken, cancellationToken);
            CancellationToken effectiveToken = linkedCts.Token;

            DateTimeOffset lastRefreshed;
            lock (_stateLock)
            {
                lastRefreshed = _lastRefreshedAtUtc;
            }

            if (DateTimeOffset.UtcNow - lastRefreshed >= RefreshThreshold)
            {
                bool refreshed = await RefreshTokenCoreAsync(
                        expectedVersion,
                        calledFromRefreshLoop: false,
                        effectiveToken)
                    .ConfigureAwait(false);

                if (!refreshed || !IsAuthVersionCurrent(expectedVersion))
                {
                    return;
                }
            }

            await SyncUserProfileCoreAsync(expectedVersion, effectiveToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AccountService] Startup sync failed: {ex.Message}");
        }
    }

    private async Task<bool> EnsureDfidAsync(CancellationToken cancellationToken)
    {
        KuGouSessionState state = _client.Session.ExportState();
        if (!string.IsNullOrWhiteSpace(state.Dfid) && state.Dfid != UnsetDfid)
        {
            return false;
        }

        try
        {
            await _client.Auth.RegisterDeviceAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AccountService] Device registration skipped: {ex.Message}");
            return false;
        }
    }

    private async Task SyncUserProfileInBackgroundAsync(long expectedVersion, CancellationToken sessionToken)
    {
        try
        {
            await SyncUserProfileCoreAsync(expectedVersion, sessionToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AccountService] Background profile sync failed: {ex.Message}");
        }
    }

    private async Task SyncUserProfileCoreAsync(long expectedVersion, CancellationToken cancellationToken)
    {
        if (!IsAuthVersionCurrent(expectedVersion))
        {
            return;
        }

        UserDetailResult detail = await _client.User.GetUserDetailAsync(cancellationToken).ConfigureAwait(false);

        if (!IsAuthVersionCurrent(expectedVersion))
        {
            return;
        }

        UserProfile? existing = CurrentState.Profile;

        long userId = detail.UserId > 0 ? detail.UserId : _client.Session.UserId;
        string nickname = !string.IsNullOrWhiteSpace(detail.Nickname)
            ? detail.Nickname
            : existing?.Nickname ?? FormatFallbackNickname(userId);
        string? avatarUrl = NormalizeAvatarUrl(detail.AvatarUrl) ?? existing?.AvatarUrl;

        var updatedProfile = new UserProfile(userId, nickname, avatarUrl);
        await SaveCurrentSessionAsync(updatedProfile, cancellationToken).ConfigureAwait(false);

        if (!IsAuthVersionCurrent(expectedVersion))
        {
            return;
        }

        PublishState(new AccountState(true, updatedProfile, CurrentState.NoticeMessage));
    }

    private void StartRefreshTimer(long expectedVersion)
    {
        CancellationTokenSource? previousCts;
        lock (_stateLock)
        {
            if (_disposed)
            {
                return;
            }

            previousCts = _timerCts;
            var cts = new CancellationTokenSource();
            _timerCts = cts;
            _timerTask = RunRefreshLoopAsync(cts, expectedVersion);
        }

        try
        {
            previousCts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task StopRefreshTimerAsync(bool waitForLoop)
    {
        CancellationTokenSource? cts;
        Task? loopTask;
        lock (_stateLock)
        {
            cts = _timerCts;
            loopTask = _timerTask;
            _timerCts = null;
            _timerTask = null;
        }

        if (cts is not null)
        {
            try
            {
                await cts.CancelAsync().ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
            }
        }

        if (waitForLoop && loopTask is not null)
        {
            try
            {
                await loopTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private async Task RunRefreshLoopAsync(CancellationTokenSource ownedCts, long expectedVersion)
    {
        CancellationToken cancellationToken = ownedCts.Token;
        try
        {
            using var timer = new PeriodicTimer(RefreshCheckInterval);
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!IsAuthVersionCurrent(expectedVersion))
                {
                    break;
                }

                DateTimeOffset lastRefreshed;
                lock (_stateLock)
                {
                    lastRefreshed = _lastRefreshedAtUtc;
                }

                if (DateTimeOffset.UtcNow - lastRefreshed < RefreshThreshold)
                {
                    continue;
                }

                try
                {
                    await RefreshTokenCoreAsync(
                            expectedVersion,
                            calledFromRefreshLoop: true,
                            cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[AccountService] Unexpected refresh loop error: {ex.Message}");
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            lock (_stateLock)
            {
                if (ReferenceEquals(_timerCts, ownedCts))
                {
                    _timerCts = null;
                    _timerTask = null;
                }
            }

            ownedCts.Dispose();
        }
    }

    private async Task<bool> RefreshTokenCoreAsync(
        long expectedVersion,
        bool calledFromRefreshLoop,
        CancellationToken cancellationToken)
    {
        await _refreshGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!IsAuthVersionCurrent(expectedVersion))
            {
                return false;
            }

            TokenRefreshResult result = await _client.Auth.RefreshTokenAsync(cancellationToken).ConfigureAwait(false);

            if (!IsAuthVersionCurrent(expectedVersion))
            {
                return false;
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;
            DateTimeOffset newExpiry = now + SessionTtl;
            if (result.TokenExpireTime is > 0)
            {
                DateTimeOffset serverExpiry = DateTimeOffset.FromUnixTimeSeconds(result.TokenExpireTime.Value);
                if (serverExpiry > now)
                {
                    newExpiry = serverExpiry;
                }
            }

            lock (_stateLock)
            {
                _lastRefreshedAtUtc = now;
                _expiresAtUtc = newExpiry;
            }

            UserProfile? existing = CurrentState.Profile;
            UserProfile? updatedProfile = existing is not null
                ? existing with
                {
                    Nickname = !string.IsNullOrWhiteSpace(result.Nickname) ? result.Nickname : existing.Nickname,
                    AvatarUrl = NormalizeAvatarUrl(result.AvatarUrl) ?? existing.AvatarUrl,
                }
                : null;

            await SaveCurrentSessionAsync(updatedProfile, cancellationToken).ConfigureAwait(false);
            if (updatedProfile is not null && IsAuthVersionCurrent(expectedVersion))
            {
                PublishState(new AccountState(true, updatedProfile));
            }

            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (KuGouApiException ex) when (IsServerAuthRejection(ex))
        {
            Debug.WriteLine($"[AccountService] Token rejected by server: {ex.Message}");
            await HandleSessionExpiredAsync(expectedVersion, calledFromRefreshLoop).ConfigureAwait(false);
            return false;
        }
        catch (Exception ex) when (ex is HttpRequestException or KuGouApiException or OperationCanceledException)
        {
            // Keep session intact on transient network, timeout, or non-auth API errors.
            Debug.WriteLine($"[AccountService] Transient token refresh failure (kept session): {ex.Message}");
            return false;
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private static bool IsServerAuthRejection(KuGouApiException ex)
    {
        if (ex.HttpStatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return true;
        }

        return ex.ErrorCode is ErrorCodeLoginExpired or ErrorCodeLoginInvalid or ErrorCodeAccountFrozen;
    }

    private async Task HandleSessionExpiredAsync(long expectedVersion, bool calledFromRefreshLoop)
    {
        if (Volatile.Read(ref _authVersion) != expectedVersion)
        {
            return;
        }

        CancelActiveAuthSession();
        await StopRefreshTimerAsync(waitForLoop: !calledFromRefreshLoop).ConfigureAwait(false);
        _client.Session.ClearAuth();

        lock (_stateLock)
        {
            _lastRefreshedAtUtc = default;
            _expiresAtUtc = default;
        }

        await SaveCurrentSessionAsync(profileCache: null, CancellationToken.None).ConfigureAwait(false);
        PublishState(new AccountState(false, null, "登录状态已失效，请重新扫码登录"));
    }

    private void RestoreDeviceFromStorage(PersistedDeviceData? device)
    {
        if (device is null || string.IsNullOrWhiteSpace(device.DeviceGuid))
        {
            return;
        }

        _client.Session.Restore(new KuGouSessionState(
            device.DeviceGuid,
            device.Mid,
            device.Dev,
            device.Mac,
            device.Dfid,
            device.Uuid,
            UserId: 0,
            Token: null,
            T1: null,
            VipType: 0,
            VipToken: null));
    }

    private async Task SaveCurrentSessionAsync(UserProfile? profileCache, CancellationToken cancellationToken)
    {
        KuGouSessionState sessionState = _client.Session.ExportState();
        DateTimeOffset lastRefreshed;
        DateTimeOffset expiresAt;
        lock (_stateLock)
        {
            lastRefreshed = _lastRefreshedAtUtc;
            expiresAt = _expiresAtUtc;
        }

        PersistedAuthData? authData = sessionState.UserId > 0 && !string.IsNullOrWhiteSpace(sessionState.Token)
            ? new PersistedAuthData
            {
                UserId = sessionState.UserId,
                Token = sessionState.Token,
                T1 = sessionState.T1,
                VipType = sessionState.VipType,
                VipToken = sessionState.VipToken,
                LastRefreshedAtUtc = lastRefreshed,
                ExpiresAtUtc = expiresAt,
            }
            : null;

        PersistedProfileCache? profileData = authData is not null && profileCache is not null
            ? new PersistedProfileCache
            {
                Nickname = profileCache.Nickname,
                AvatarUrl = profileCache.AvatarUrl,
            }
            : null;

        var data = new PersistedSessionData
        {
            SchemaVersion = 1,
            Platform = _client.Options.Platform.ToString(),
            Device = new PersistedDeviceData
            {
                DeviceGuid = sessionState.DeviceGuid,
                Mid = sessionState.Mid,
                Dev = sessionState.Dev,
                Mac = sessionState.Mac,
                Dfid = sessionState.Dfid,
                Uuid = sessionState.Uuid,
            },
            Auth = authData,
            ProfileCache = profileData,
        };

        await _sessionStore.SaveAsync(data, cancellationToken).ConfigureAwait(false);
    }

    private void PublishState(AccountState state)
    {
        CurrentState = state;
        StateChanged?.Invoke(this, state);
    }

    private static string FormatFallbackNickname(long userId) => $"用户 {userId}";

    private static string? NormalizeAvatarUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        return url.Replace("{size}", "240", StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        CancellationTokenSource? timerCts;
        CancellationTokenSource? sessionCts;
        lock (_stateLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Interlocked.Increment(ref _authVersion);
            timerCts = _timerCts;
            _timerCts = null;
            _timerTask = null;
            sessionCts = _sessionCts;
            _sessionCts = null;
        }

        try
        {
            timerCts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        CancelAndDispose(sessionCts);
        _refreshGate.Dispose();
        _client.Dispose();
    }
}
