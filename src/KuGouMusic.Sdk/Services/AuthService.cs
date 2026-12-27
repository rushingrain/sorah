using System.Globalization;
using System.Text.Json;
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

    /// <inheritdoc />
    /// <remarks>Ported from KuGouMusicApi/module/register_dev.js.</remarks>
    public async Task<DeviceRegistrationResult> RegisterDeviceAsync(CancellationToken cancellationToken = default)
    {
        KuGouSessionSnapshot snapshot = _session.GetSnapshot();

        var dataMap = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["availableRamSize"] = 4983533568L,
            ["availableRomSize"] = 48114719L,
            ["availableSDSize"] = 48114717L,
            ["basebandVer"] = string.Empty,
            ["batteryLevel"] = 100,
            ["batteryStatus"] = 3,
            ["brand"] = "Redmi",
            ["buildSerial"] = "unknown",
            ["device"] = "marble",
            ["imei"] = snapshot.DeviceGuid,
            ["imsi"] = string.Empty,
            ["manufacturer"] = "Xiaomi",
            ["uuid"] = snapshot.DeviceGuid,
            ["accelerometer"] = false,
            ["accelerometerValue"] = string.Empty,
            ["gravity"] = false,
            ["gravityValue"] = string.Empty,
            ["gyroscope"] = false,
            ["gyroscopeValue"] = string.Empty,
            ["light"] = false,
            ["lightValue"] = string.Empty,
            ["magnetic"] = false,
            ["magneticValue"] = string.Empty,
            ["orientation"] = false,
            ["orientationValue"] = string.Empty,
            ["pressure"] = false,
            ["pressureValue"] = string.Empty,
            ["step_counter"] = false,
            ["step_counterValue"] = string.Empty,
            ["temperature"] = false,
            ["temperatureValue"] = string.Empty,
        };

        string dataJson = JsonSerializer.Serialize(dataMap, KuGouJsonOptions.Request);
        (string cipherBase64, string aesKey) = KuGouCrypto.PlaylistAesEncrypt(dataJson);

        string pPlain = JsonSerializer.Serialize(
            new
            {
                aes = aesKey,
                uid = snapshot.UserId,
                token = snapshot.Token ?? string.Empty,
            },
            KuGouJsonOptions.Request);

        string p = KuGouCrypto.RsaPkcs1EncryptHex(pPlain, _options.Platform);

        var query = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["part"] = "1",
            ["platid"] = "1",
            ["p"] = p,
        };

        var request = new KuGouRequest(
            Method: HttpMethod.Post,
            Path: "/risk/v3/r_register_dev",
            BaseUri: _options.UserServiceBaseUri,
            QueryParameters: query,
            Body: cipherBase64,
            EncryptType: KuGouEncryptType.Android);

        byte[] rawBytes = await _executor.SendRawAsync(request, cancellationToken).ConfigureAwait(false);
        string decryptedJson = KuGouCrypto.PlaylistAesDecryptBytes(rawBytes, aesKey);

        KuGouApiResponse<DeviceRegistrationResult>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<KuGouApiResponse<DeviceRegistrationResult>>(
                decryptedJson,
                KuGouJsonOptions.Response);
        }
        catch (JsonException ex)
        {
            throw new KuGouApiException(
                "Failed to deserialize device registration response.",
                rawBody: decryptedJson,
                innerException: ex);
        }

        if (envelope is null || !envelope.IsSuccess || envelope.Data is null || string.IsNullOrWhiteSpace(envelope.Data.Dfid))
        {
            string messageText = envelope?.EffectiveErrorMessage ?? "Device registration failed.";
            throw new KuGouApiException(
                $"{messageText} (status={envelope?.Status}, error_code={envelope?.EffectiveErrorCode})",
                apiStatus: envelope?.Status,
                errorCode: envelope?.EffectiveErrorCode,
                rawBody: decryptedJson);
        }

        _session.UpdateDfid(envelope.Data.Dfid);
        return envelope.Data;
    }

    /// <inheritdoc />
    /// <remarks>Ported from KuGouMusicApi/module/login_token.js.</remarks>
    public async Task<TokenRefreshResult> RefreshTokenAsync(CancellationToken cancellationToken = default)
    {
        KuGouSessionSnapshot snapshot = _session.GetSnapshot();
        if (snapshot.UserId <= 0 || string.IsNullOrWhiteSpace(snapshot.Token))
        {
            throw new InvalidOperationException("Cannot refresh token without an authenticated session.");
        }

        long dateNow = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long clientTimeSec = dateNow / 1000;
        bool isLite = _options.Platform == KuGouPlatform.Lite;

        string p3Plain = JsonSerializer.Serialize(
            new { clienttime = clientTimeSec, token = snapshot.Token },
            KuGouJsonOptions.Request);
        string p3 = KuGouCrypto.AesCbcEncryptHex(
            p3Plain,
            isLite ? KuGouProtocolConstants.LoginTokenLiteKey : KuGouProtocolConstants.LoginTokenStandardKey,
            isLite ? KuGouProtocolConstants.LoginTokenLiteIv : KuGouProtocolConstants.LoginTokenStandardIv);

        (string paramsCipherHex, string tempKey) = KuGouCrypto.EncryptWithRandomAesKey("{}");

        string pkPlain = JsonSerializer.Serialize(
            new { clienttime_ms = dateNow, key = tempKey },
            KuGouJsonOptions.Request);
        string pk = KuGouCrypto.RsaRawEncryptHex(pkPlain, _options.Platform);

        object t1Value = isLite
            ? KuGouCrypto.AesCbcEncryptHex(
                string.IsNullOrEmpty(snapshot.T1) ? $"|{dateNow}" : $"{snapshot.T1}|{dateNow}",
                KuGouProtocolConstants.LoginTokenLiteT1Key,
                KuGouProtocolConstants.LoginTokenLiteT1Iv)
            : 0;

        object t2Value = isLite
            ? KuGouCrypto.AesCbcEncryptHex(
                $"{snapshot.DeviceGuid}|0f607264fc6318a92b9e13c65db7cd3c|{snapshot.Mac}|{snapshot.Dev}|{dateNow}",
                KuGouProtocolConstants.LoginTokenLiteT2Key,
                KuGouProtocolConstants.LoginTokenLiteT2Iv)
            : 0;

        var dataMap = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["dfid"] = snapshot.Dfid,
            ["p3"] = p3,
            ["plat"] = 1,
            ["t1"] = t1Value,
            ["t2"] = t2Value,
            ["t3"] = "MCwwLDAsMCwwLDAsMCwwLDA=",
            ["pk"] = pk,
            ["params"] = paramsCipherHex,
            ["userid"] = snapshot.UserId.ToString(CultureInfo.InvariantCulture),
            ["clienttime_ms"] = dateNow,
        };

        if (isLite)
        {
            dataMap["dev"] = snapshot.Dev;
        }

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["x-router"] = KuGouProtocolConstants.LoginUserRouterHost,
        };

        var request = new KuGouRequest(
            Method: HttpMethod.Post,
            Path: "/v5/login_by_token",
            Body: dataMap,
            Headers: headers,
            EncryptType: KuGouEncryptType.Android);

        KuGouApiResponse<JsonElement> response = await _executor
            .SendAsync<JsonElement>(request, cancellationToken)
            .ConfigureAwait(false);

        if (response.Data.ValueKind != JsonValueKind.Object)
        {
            throw new KuGouApiException("Token refresh endpoint returned empty or invalid data.");
        }

        TokenRefreshResult result = ParseTokenRefreshResult(response.Data, tempKey, snapshot);
        if (string.IsNullOrWhiteSpace(result.Token))
        {
            throw new KuGouApiException("Token refresh endpoint returned an empty token.");
        }

        _session.UpdateAuth(
            result.UserId > 0 ? result.UserId : snapshot.UserId,
            result.Token,
            result.T1,
            result.VipType,
            result.VipToken);

        return result;
    }

    private static TokenRefreshResult ParseTokenRefreshResult(
        JsonElement dataElement,
        string tempKey,
        KuGouSessionSnapshot snapshot)
    {
        TokenRefreshResult? baseResult = JsonSerializer.Deserialize<TokenRefreshResult>(
            dataElement.GetRawText(),
            KuGouJsonOptions.Response);

        long userId = baseResult?.UserId > 0 ? baseResult.UserId : snapshot.UserId;
        string token = baseResult?.Token ?? string.Empty;
        string? t1 = baseResult?.T1;
        int vipType = baseResult?.VipType ?? 0;
        string? vipToken = baseResult?.VipToken;
        string? nickname = baseResult?.Nickname;
        string? avatarUrl = baseResult?.AvatarUrl;
        long? tokenExpireTime = baseResult?.TokenExpireTime;

        if (dataElement.TryGetProperty("secu_params", out JsonElement secuProp)
            && secuProp.ValueKind == JsonValueKind.String)
        {
            string? secuParams = secuProp.GetString();
            if (!string.IsNullOrWhiteSpace(secuParams))
            {
                string decrypted = KuGouCrypto.DecryptWithTempAesKey(secuParams, tempKey);
                if (TryDeserializeObject(decrypted, out TokenRefreshResult? decryptedResult) && decryptedResult is not null)
                {
                    if (decryptedResult.UserId > 0)
                    {
                        userId = decryptedResult.UserId;
                    }

                    if (!string.IsNullOrWhiteSpace(decryptedResult.Token))
                    {
                        token = decryptedResult.Token;
                    }

                    if (!string.IsNullOrWhiteSpace(decryptedResult.T1))
                    {
                        t1 = decryptedResult.T1;
                    }

                    if (decryptedResult.VipType != 0)
                    {
                        vipType = decryptedResult.VipType;
                    }

                    if (!string.IsNullOrEmpty(decryptedResult.VipToken))
                    {
                        vipToken = decryptedResult.VipToken;
                    }

                    if (!string.IsNullOrWhiteSpace(decryptedResult.Nickname))
                    {
                        nickname = decryptedResult.Nickname;
                    }

                    if (!string.IsNullOrWhiteSpace(decryptedResult.AvatarUrl))
                    {
                        avatarUrl = decryptedResult.AvatarUrl;
                    }

                    if (decryptedResult.TokenExpireTime.HasValue)
                    {
                        tokenExpireTime = decryptedResult.TokenExpireTime;
                    }
                }
                else if (!string.IsNullOrWhiteSpace(decrypted))
                {
                    token = decrypted;
                }
            }
        }

        return new TokenRefreshResult
        {
            UserId = userId,
            Token = token,
            T1 = t1,
            VipType = vipType,
            VipToken = vipToken,
            Nickname = nickname,
            AvatarUrl = avatarUrl,
            TokenExpireTime = tokenExpireTime,
        };
    }

    private static bool TryDeserializeObject(string json, out TokenRefreshResult? result)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                result = JsonSerializer.Deserialize<TokenRefreshResult>(json, KuGouJsonOptions.Response);
                return result is not null;
            }
        }
        catch (JsonException)
        {
        }

        result = null;
        return false;
    }
}
