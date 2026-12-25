using System.Globalization;
using KuGouMusic.Sdk.Configuration;
using KuGouMusic.Sdk.Exceptions;
using KuGouMusic.Sdk.Internal.Crypto;
using KuGouMusic.Sdk.Internal.Http;
using KuGouMusic.Sdk.Models;
using KuGouMusic.Sdk.Models.Auth;
using KuGouMusic.Sdk.Session;

namespace KuGouMusic.Sdk.Services;

/// <summary>
/// Authentication service implementation for KuGou Music.
/// </summary>
internal sealed class AuthService : IAuthService
{
    private readonly KuGouRequestExecutor _executor;
    private readonly KuGouClientOptions _options;
    private readonly KuGouSession _session;

    public AuthService(
        KuGouRequestExecutor executor,
        KuGouClientOptions options,
        KuGouSession session)
    {
        _executor = executor;
        _options = options;
        _session = session;
    }

    /// <inheritdoc />
    /// <remarks>Ported from KuGouMusicApi/module/login_qr_key.js.</remarks>
    public async Task<QrCodeKeyResult> CreateQrCodeKeyAsync(
        QrCodeLoginType loginType = QrCodeLoginType.App,
        CancellationToken cancellationToken = default)
    {
        string appIdStr = _options.AppId.ToString(CultureInfo.InvariantCulture);

        var query = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["appid"] = ((int)loginType).ToString(CultureInfo.InvariantCulture),
            ["type"] = "1",
            ["plat"] = "4",
            ["qrcode_txt"] = $"{KuGouProtocolConstants.QrLoginBaseUrl}?appid={appIdStr}&",
            ["srcappid"] = KuGouProtocolConstants.SrcAppId.ToString(CultureInfo.InvariantCulture),
        };

        var request = new KuGouRequest(
            Method: HttpMethod.Get,
            Path: "/v2/qrcode",
            BaseUri: _options.LoginUserBaseUri,
            QueryParameters: query,
            EncryptType: KuGouEncryptType.Web);

        KuGouApiResponse<QrCodeKeyResult> response = await _executor
            .SendAsync<QrCodeKeyResult>(request, cancellationToken)
            .ConfigureAwait(false);

        return response.Data
            ?? throw new KuGouApiException("QR code key endpoint returned empty data.");
    }

    /// <inheritdoc />
    /// <remarks>Ported from KuGouMusicApi/module/login_qr_create.js.</remarks>
    public string BuildQrCodeLoginUrl(string qrCodeKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(qrCodeKey);
        return $"{KuGouProtocolConstants.QrLoginBaseUrl}?qrcode={Uri.EscapeDataString(qrCodeKey)}";
    }

    /// <inheritdoc />
    /// <remarks>Ported from KuGouMusicApi/module/login_qr_check.js.</remarks>
    public async Task<QrCodeCheckResult> CheckQrCodeAsync(
        string qrCodeKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(qrCodeKey);

        KuGouSessionSnapshot snapshot = _session.GetSnapshot();

        var query = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["plat"] = "4",
            ["appid"] = _options.AppId.ToString(CultureInfo.InvariantCulture),
            ["srcappid"] = KuGouProtocolConstants.SrcAppId.ToString(CultureInfo.InvariantCulture),
            ["qrcode"] = qrCodeKey,
            ["dev"] = snapshot.Dev,
        };

        var request = new KuGouRequest(
            Method: HttpMethod.Get,
            Path: "/v2/get_userinfo_qrcode",
            BaseUri: _options.LoginUserBaseUri,
            QueryParameters: query,
            EncryptType: KuGouEncryptType.Web);

        KuGouApiResponse<QrCodeCheckResult> response = await _executor
            .SendAsync<QrCodeCheckResult>(request, cancellationToken)
            .ConfigureAwait(false);

        QrCodeCheckResult result = response.Data
            ?? throw new KuGouApiException("QR code check endpoint returned empty data.");

        if (result.Status == QrCodeLoginStatus.Confirmed && !string.IsNullOrWhiteSpace(result.Token))
        {
            _session.UpdateAuth(result.UserId, result.Token);
        }

        return result;
    }
}
