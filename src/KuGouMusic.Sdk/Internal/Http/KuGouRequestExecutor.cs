using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using KuGouMusic.Sdk.Configuration;
using KuGouMusic.Sdk.Exceptions;
using KuGouMusic.Sdk.Internal.Crypto;
using KuGouMusic.Sdk.Models;
using KuGouMusic.Sdk.Session;

namespace KuGouMusic.Sdk.Internal.Http;

/// <summary>
/// Executes signed HTTP requests against KuGou endpoints.
/// Ported from KuGouMusicApi/util/request.js.
/// </summary>
internal sealed class KuGouRequestExecutor
{
    private readonly HttpClient _httpClient;
    private readonly KuGouClientOptions _options;
    private readonly KuGouSession _session;

    public KuGouRequestExecutor(HttpClient httpClient, KuGouClientOptions options, KuGouSession session)
    {
        _httpClient = httpClient;
        _options = options;
        _session = session;
    }

    public async Task<KuGouApiResponse<T>> SendAsync<T>(
        KuGouRequest request,
        CancellationToken cancellationToken = default)
    {
        (HttpStatusCode statusCode, byte[] rawBytes) = await ExecuteHttpAsync(request, cancellationToken)
            .ConfigureAwait(false);

        string rawBody = Encoding.UTF8.GetString(rawBytes);

        KuGouApiResponse<T>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<KuGouApiResponse<T>>(rawBody, KuGouJsonOptions.Response);
        }
        catch (JsonException ex)
        {
            throw new KuGouApiException(
                "Failed to deserialize KuGou API response.",
                httpStatusCode: statusCode,
                rawBody: rawBody,
                innerException: ex);
        }

        if (envelope is null)
        {
            throw new KuGouApiException(
                "KuGou API returned an empty JSON payload.",
                httpStatusCode: statusCode,
                rawBody: rawBody);
        }

        if (!envelope.IsSuccess)
        {
            string messageText = envelope.EffectiveErrorMessage ?? "KuGou API request failed.";
            throw new KuGouApiException(
                $"{messageText} (status={envelope.Status}, error_code={envelope.EffectiveErrorCode})",
                httpStatusCode: statusCode,
                apiStatus: envelope.Status,
                errorCode: envelope.EffectiveErrorCode,
                rawBody: rawBody);
        }

        return envelope;
    }

    public async Task<byte[]> SendRawAsync(
        KuGouRequest request,
        CancellationToken cancellationToken = default)
    {
        (_, byte[] rawBytes) = await ExecuteHttpAsync(request, cancellationToken).ConfigureAwait(false);
        return rawBytes;
    }

    private async Task<(HttpStatusCode StatusCode, byte[] RawBytes)> ExecuteHttpAsync(
        KuGouRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        KuGouSessionSnapshot snapshot = _session.GetSnapshot();
        string clientTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

        Dictionary<string, string> parameters = BuildQueryParameters(request, snapshot, clientTime);
        string? bodyString = SerializeBody(request.Body);

        if (!parameters.ContainsKey("signature") && request.EncryptType != KuGouEncryptType.None)
        {
            parameters["signature"] = request.EncryptType switch
            {
                KuGouEncryptType.Register => KuGouRequestSigner.SignRegisterParams(parameters),
                KuGouEncryptType.Web => KuGouRequestSigner.SignWebParams(parameters, bodyString),
                KuGouEncryptType.Android => KuGouRequestSigner.SignAndroidParams(parameters, _options.Platform, bodyString),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(request),
                    request.EncryptType,
                    "Unsupported KuGou encrypt type."),
            };
        }

        Uri targetUri = BuildTargetUri(request.BaseUri ?? _options.GatewayBaseUri, request.Path, parameters);
        using var message = new HttpRequestMessage(request.Method, targetUri);

        ApplyHeaders(message, request, snapshot, parameters.GetValueOrDefault("clienttime", clientTime));

        if (bodyString is not null && request.Method != HttpMethod.Get && request.Method != HttpMethod.Head)
        {
            message.Content = new StringContent(bodyString, Encoding.UTF8, "application/json");
        }

        HttpResponseMessage response;
        try
        {
            response = await _httpClient
                .SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new KuGouApiException($"HTTP request to '{targetUri}' failed.", innerException: ex);
        }

        using (response)
        {
            CaptureSetCookies(response);

            byte[] rawBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                string rawBody = Encoding.UTF8.GetString(rawBytes);
                throw new KuGouApiException(
                    $"KuGou API returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).",
                    httpStatusCode: response.StatusCode,
                    rawBody: rawBody);
            }

            return (response.StatusCode, rawBytes);
        }
    }

    private Dictionary<string, string> BuildQueryParameters(
        KuGouRequest request,
        KuGouSessionSnapshot snapshot,
        string clientTime)
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);

        if (!request.ClearDefaultParams)
        {
            parameters["dfid"] = snapshot.Dfid;
            parameters["mid"] = snapshot.Mid;
            parameters["uuid"] = snapshot.Uuid;
            parameters["appid"] = _options.AppId.ToString(CultureInfo.InvariantCulture);
            parameters["clientver"] = _options.ClientVer.ToString(CultureInfo.InvariantCulture);
            parameters["clienttime"] = clientTime;

            if (!string.IsNullOrEmpty(snapshot.Token))
            {
                parameters["token"] = snapshot.Token;
            }

            if (snapshot.UserId > 0)
            {
                parameters["userid"] = snapshot.UserId.ToString(CultureInfo.InvariantCulture);
            }
        }

        if (request.QueryParameters is not null)
        {
            foreach (KeyValuePair<string, string> kvp in request.QueryParameters)
            {
                parameters[kvp.Key] = kvp.Value;
            }
        }

        return parameters;
    }

    private static string? SerializeBody(object? body) => body switch
    {
        null => null,
        string text => text,
        _ => JsonSerializer.Serialize(body, KuGouJsonOptions.Request),
    };

    private static Uri BuildTargetUri(Uri baseUri, string path, Dictionary<string, string> parameters)
    {
        var basePlusPath = new Uri(baseUri, path);
        if (parameters.Count == 0)
        {
            return basePlusPath;
        }

        string query = string.Join(
            "&",
            parameters.Select(static kvp =>
                $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}"));

        var builder = new UriBuilder(basePlusPath) { Query = query };
        return builder.Uri;
    }

    private void ApplyHeaders(
        HttpRequestMessage message,
        KuGouRequest request,
        KuGouSessionSnapshot snapshot,
        string clientTime)
    {
        if (!request.ClearDefaultHeaders)
        {
            message.Headers.TryAddWithoutValidation("User-Agent", _options.UserAgent);
            message.Headers.TryAddWithoutValidation("dfid", snapshot.Dfid);
            message.Headers.TryAddWithoutValidation("mid", snapshot.Mid);
            message.Headers.TryAddWithoutValidation("clienttime", clientTime);
            message.Headers.TryAddWithoutValidation("kg-rc", KuGouProtocolConstants.DefaultKgRc);
            message.Headers.TryAddWithoutValidation("kg-thash", KuGouProtocolConstants.DefaultKgThash);
            message.Headers.TryAddWithoutValidation("kg-rec", KuGouProtocolConstants.DefaultKgRec);
            message.Headers.TryAddWithoutValidation("kg-rf", KuGouProtocolConstants.DefaultKgRf);

            if (!string.IsNullOrWhiteSpace(_options.ClientIp))
            {
                message.Headers.TryAddWithoutValidation("X-Real-IP", _options.ClientIp);
                message.Headers.TryAddWithoutValidation("X-Forwarded-For", _options.ClientIp);
            }
        }

        if (snapshot.Cookies.Count > 0)
        {
            string cookieHeader = string.Join(
                "; ",
                snapshot.Cookies.Select(static kvp => $"{kvp.Key}={kvp.Value}"));
            message.Headers.TryAddWithoutValidation("Cookie", cookieHeader);
        }

        if (request.Headers is not null)
        {
            foreach (KeyValuePair<string, string> kvp in request.Headers)
            {
                message.Headers.Remove(kvp.Key);
                message.Headers.TryAddWithoutValidation(kvp.Key, kvp.Value);
            }
        }
    }

    private void CaptureSetCookies(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookies))
        {
            return;
        }

        foreach (string rawCookie in setCookies)
        {
            int semiIndex = rawCookie.IndexOf(';');
            string pair = semiIndex >= 0 ? rawCookie[..semiIndex] : rawCookie;
            int eqIndex = pair.IndexOf('=');
            if (eqIndex <= 0)
            {
                continue;
            }

            string name = pair[..eqIndex].Trim();
            string value = pair[(eqIndex + 1)..].Trim();
            if (!string.IsNullOrEmpty(name))
            {
                _session.SetCookie(name, value);
            }
        }
    }
}
