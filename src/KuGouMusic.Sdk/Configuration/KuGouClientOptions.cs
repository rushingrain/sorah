namespace KuGouMusic.Sdk.Configuration;

/// <summary>
/// Configuration options for <see cref="KuGouClient"/>.
/// </summary>
public sealed class KuGouClientOptions
{
    /// <summary>
    /// Target KuGou client platform (Standard or Lite). Defaults to Lite (Concept).
    /// </summary>
    public KuGouPlatform Platform { get; set; } = KuGouPlatform.Lite;

    /// <summary>
    /// Default gateway base URI.
    /// </summary>
    public Uri GatewayBaseUri { get; set; } = new(KuGouProtocolConstants.DefaultGatewayBaseUrl);

    /// <summary>
    /// Login user service base URI.
    /// </summary>
    public Uri LoginUserBaseUri { get; set; } = new(KuGouProtocolConstants.DefaultLoginUserBaseUrl);

    /// <summary>
    /// User service base URI (used for device registration).
    /// </summary>
    public Uri UserServiceBaseUri { get; set; } = new(KuGouProtocolConstants.DefaultUserServiceBaseUrl);

    /// <summary>
    /// Token login/refresh service base URI.
    /// </summary>
    public Uri LoginByTokenBaseUri { get; set; } = new(KuGouProtocolConstants.DefaultLoginByTokenBaseUrl);

    /// <summary>
    /// User-Agent header sent on standard API requests.
    /// </summary>
    public string UserAgent { get; set; } = KuGouProtocolConstants.DefaultUserAgent;

    /// <summary>
    /// Optional client IP forwarded via X-Real-IP and X-Forwarded-For.
    /// </summary>
    public string? ClientIp { get; set; }

    /// <summary>
    /// Effective AppId for the configured <see cref="Platform"/>.
    /// </summary>
    public int AppId => Platform == KuGouPlatform.Lite
        ? KuGouProtocolConstants.LiteAppId
        : KuGouProtocolConstants.StandardAppId;

    /// <summary>
    /// Effective ClientVer for the configured <see cref="Platform"/>.
    /// </summary>
    public int ClientVer => Platform == KuGouPlatform.Lite
        ? KuGouProtocolConstants.LiteClientVer
        : KuGouProtocolConstants.StandardClientVer;
}
