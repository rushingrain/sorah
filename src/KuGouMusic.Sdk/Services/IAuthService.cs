using KuGouMusic.Sdk.Models.Auth;

namespace KuGouMusic.Sdk.Services;

/// <summary>
/// Authentication operations for KuGou Music.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Creates a new QR code login key.
    /// Ported from KuGouMusicApi/module/login_qr_key.js.
    /// </summary>
    Task<QrCodeKeyResult> CreateQrCodeKeyAsync(
        QrCodeLoginType loginType = QrCodeLoginType.App,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Builds the scannable QR code login URL for a given key.
    /// Ported from KuGouMusicApi/module/login_qr_create.js.
    /// </summary>
    string BuildQrCodeLoginUrl(string qrCodeKey);

    /// <summary>
    /// Polls the current scan/confirmation status of a QR code login key.
    /// Ported from KuGouMusicApi/module/login_qr_check.js.
    /// </summary>
    Task<QrCodeCheckResult> CheckQrCodeAsync(
        string qrCodeKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers the current device and updates the session <c>dfid</c>.
    /// Ported from KuGouMusicApi/module/register_dev.js.
    /// </summary>
    Task<DeviceRegistrationResult> RegisterDeviceAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Refreshes the current authenticated user's token and updates the session.
    /// Ported from KuGouMusicApi/module/login_token.js.
    /// </summary>
    Task<TokenRefreshResult> RefreshTokenAsync(CancellationToken cancellationToken = default);
}
