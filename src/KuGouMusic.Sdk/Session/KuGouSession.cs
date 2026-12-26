using KuGouMusic.Sdk.Internal.Crypto;

namespace KuGouMusic.Sdk.Session;

/// <summary>
/// Thread-safe session state holding device identifiers, authentication tokens, and cookies.
/// </summary>
public sealed class KuGouSession
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, string> _cookies = new(StringComparer.OrdinalIgnoreCase);

    public string DeviceGuid { get; private set; }
    public string Mid { get; private set; }
    public string Dev { get; private set; }
    public string Dfid { get; private set; }
    public string Uuid { get; private set; }
    public long UserId { get; private set; }
    public string? Token { get; private set; }
    public int VipType { get; private set; }
    public string? VipToken { get; private set; }

    public KuGouSession(
        string? deviceGuid = null,
        string? mid = null,
        string? dev = null,
        string dfid = "-",
        string uuid = "-")
    {
        DeviceGuid = string.IsNullOrWhiteSpace(deviceGuid)
            ? KuGouCrypto.ComputeMd5Hex(Guid.NewGuid().ToString("D"))
            : deviceGuid;

        Mid = string.IsNullOrWhiteSpace(mid)
            ? KuGouCrypto.CalculateMid(DeviceGuid)
            : mid;

        Dev = string.IsNullOrWhiteSpace(dev)
            ? KuGouCrypto.GenerateRandomUpperAlphanumeric(10)
            : dev.ToUpperInvariant();

        Dfid = string.IsNullOrWhiteSpace(dfid) ? "-" : dfid;
        Uuid = string.IsNullOrWhiteSpace(uuid) ? "-" : uuid;
    }

    /// <summary>
    /// Creates a new session with freshly generated device identifiers matching KuGouMusicApi/server.js defaults.
    /// </summary>
    public static KuGouSession CreateDefault() => new();

    /// <summary>
    /// Updates the authenticated user credentials in the session.
    /// </summary>
    public void UpdateAuth(long userId, string token, int? vipType = null, string? vipToken = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        lock (_gate)
        {
            UserId = userId;
            Token = token;
            if (vipType.HasValue)
            {
                VipType = vipType.Value;
            }

            if (vipToken is not null)
            {
                VipToken = vipToken;
            }

            _cookies["userid"] = userId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _cookies["token"] = token;
        }
    }

    /// <summary>
    /// Stores or updates a cookie value and synchronizes known session fields.
    /// </summary>
    public void SetCookie(string name, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(value);

        lock (_gate)
        {
            _cookies[name] = value;

            if (name.Equals("dfid", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(value))
            {
                Dfid = value;
            }
            else if (name.Equals("token", StringComparison.OrdinalIgnoreCase))
            {
                Token = value;
            }
            else if (name.Equals("userid", StringComparison.OrdinalIgnoreCase)
                && long.TryParse(value, out long parsedUserId))
            {
                UserId = parsedUserId;
            }
            else if (name.Equals("vip_type", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(value, out int parsedVipType))
            {
                VipType = parsedVipType;
            }
            else if (name.Equals("vip_token", StringComparison.OrdinalIgnoreCase))
            {
                VipToken = value;
            }
        }
    }

    internal KuGouSessionSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            return new KuGouSessionSnapshot(
                DeviceGuid,
                Mid,
                Dev,
                Dfid,
                Uuid,
                UserId,
                Token,
                VipType,
                VipToken,
                new Dictionary<string, string>(_cookies, StringComparer.OrdinalIgnoreCase));
        }
    }
}

internal sealed record KuGouSessionSnapshot(
    string DeviceGuid,
    string Mid,
    string Dev,
    string Dfid,
    string Uuid,
    long UserId,
    string? Token,
    int VipType,
    string? VipToken,
    IReadOnlyDictionary<string, string> Cookies);
