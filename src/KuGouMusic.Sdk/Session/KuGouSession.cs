using System.Globalization;
using KuGouMusic.Sdk.Configuration;
using KuGouMusic.Sdk.Internal.Crypto;

namespace KuGouMusic.Sdk.Session;

/// <summary>
/// Thread-safe session state holding device identifiers, authentication tokens, and cookies.
/// </summary>
public sealed class KuGouSession
{
    private const string DefaultPlaceholder = "-";
    private const string CookieDfid = "dfid";
    private const string CookieUserId = "userid";
    private const string CookieToken = "token";
    private const string CookieT1 = "t1";
    private const string CookieVipType = "vip_type";
    private const string CookieVipToken = "vip_token";

    private readonly Lock _gate = new();
    private readonly Dictionary<string, string> _cookies = new(StringComparer.OrdinalIgnoreCase);

    public string DeviceGuid { get; private set; }
    public string Mid { get; private set; }
    public string Dev { get; private set; }
    public string Mac { get; private set; }
    public string Dfid { get; private set; }
    public string Uuid { get; private set; }
    public long UserId { get; private set; }
    public string? Token { get; private set; }
    public string? T1 { get; private set; }
    public int VipType { get; private set; }
    public string? VipToken { get; private set; }

    public bool IsAuthenticated
    {
        get
        {
            lock (_gate)
            {
                return UserId > 0 && !string.IsNullOrWhiteSpace(Token);
            }
        }
    }

    public KuGouSession(
        string? deviceGuid = null,
        string? mid = null,
        string? dev = null,
        string dfid = DefaultPlaceholder,
        string uuid = DefaultPlaceholder,
        string? mac = null)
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

        Mac = string.IsNullOrWhiteSpace(mac)
            ? KuGouProtocolConstants.DefaultMacAddress
            : mac.ToUpperInvariant();

        Dfid = string.IsNullOrWhiteSpace(dfid) ? DefaultPlaceholder : dfid;
        Uuid = string.IsNullOrWhiteSpace(uuid) ? DefaultPlaceholder : uuid;
    }

    /// <summary>
    /// Creates a new session with freshly generated device identifiers matching KuGouMusicApi/server.js defaults.
    /// </summary>
    public static KuGouSession CreateDefault() => new();

    /// <summary>
    /// Updates the device fingerprint identifier (dfid) in the session.
    /// </summary>
    public void UpdateDfid(string dfid)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dfid);

        lock (_gate)
        {
            Dfid = dfid;
            _cookies[CookieDfid] = dfid;
        }
    }

    /// <summary>
    /// Updates the authenticated user credentials in the session.
    /// </summary>
    public void UpdateAuth(
        long userId,
        string token,
        string? t1 = null,
        int? vipType = null,
        string? vipToken = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        lock (_gate)
        {
            UserId = userId;
            Token = token;
            _cookies[CookieUserId] = userId.ToString(CultureInfo.InvariantCulture);
            _cookies[CookieToken] = token;

            if (t1 is not null)
            {
                T1 = t1;
                _cookies[CookieT1] = t1;
            }

            if (vipType.HasValue)
            {
                VipType = vipType.Value;
                _cookies[CookieVipType] = vipType.Value.ToString(CultureInfo.InvariantCulture);
            }

            if (vipToken is not null)
            {
                VipToken = vipToken;
                _cookies[CookieVipToken] = vipToken;
            }
        }
    }

    /// <summary>
    /// Clears user authentication credentials while preserving device identifiers (DeviceGuid, Mid, Dev, Mac, Dfid, Uuid).
    /// </summary>
    public void ClearAuth()
    {
        lock (_gate)
        {
            UserId = 0;
            Token = null;
            T1 = null;
            VipType = 0;
            VipToken = null;

            _cookies.Remove(CookieUserId);
            _cookies.Remove(CookieToken);
            _cookies.Remove(CookieT1);
            _cookies.Remove(CookieVipType);
            _cookies.Remove(CookieVipToken);
        }
    }

    /// <summary>
    /// Exports a serializable snapshot of the session state.
    /// </summary>
    public KuGouSessionState ExportState()
    {
        lock (_gate)
        {
            return new KuGouSessionState(
                DeviceGuid,
                Mid,
                Dev,
                Mac,
                Dfid,
                Uuid,
                UserId,
                Token,
                T1,
                VipType,
                VipToken);
        }
    }

    /// <summary>
    /// Restores device and authentication state from a previously exported snapshot.
    /// </summary>
    public void Restore(KuGouSessionState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        lock (_gate)
        {
            if (!string.IsNullOrWhiteSpace(state.DeviceGuid))
            {
                DeviceGuid = state.DeviceGuid;
            }

            Mid = !string.IsNullOrWhiteSpace(state.Mid)
                ? state.Mid
                : KuGouCrypto.CalculateMid(DeviceGuid);

            if (!string.IsNullOrWhiteSpace(state.Dev))
            {
                Dev = state.Dev.ToUpperInvariant();
            }

            if (!string.IsNullOrWhiteSpace(state.Mac))
            {
                Mac = state.Mac.ToUpperInvariant();
            }

            Dfid = string.IsNullOrWhiteSpace(state.Dfid) ? DefaultPlaceholder : state.Dfid;
            Uuid = string.IsNullOrWhiteSpace(state.Uuid) ? DefaultPlaceholder : state.Uuid;

            UserId = state.UserId;
            Token = state.Token;
            T1 = state.T1;
            VipType = state.VipType;
            VipToken = state.VipToken;

            _cookies.Clear();
            if (!string.IsNullOrWhiteSpace(Dfid) && Dfid != DefaultPlaceholder)
            {
                _cookies[CookieDfid] = Dfid;
            }

            if (UserId > 0)
            {
                _cookies[CookieUserId] = UserId.ToString(CultureInfo.InvariantCulture);
            }

            if (!string.IsNullOrWhiteSpace(Token))
            {
                _cookies[CookieToken] = Token;
            }

            if (!string.IsNullOrWhiteSpace(T1))
            {
                _cookies[CookieT1] = T1;
            }

            if (VipType != 0)
            {
                _cookies[CookieVipType] = VipType.ToString(CultureInfo.InvariantCulture);
            }

            if (!string.IsNullOrEmpty(VipToken))
            {
                _cookies[CookieVipToken] = VipToken;
            }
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

            if (name.Equals(CookieDfid, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(value))
            {
                Dfid = value;
            }
            else if (name.Equals(CookieToken, StringComparison.OrdinalIgnoreCase))
            {
                Token = value;
            }
            else if (name.Equals(CookieT1, StringComparison.OrdinalIgnoreCase))
            {
                T1 = value;
            }
            else if (name.Equals(CookieUserId, StringComparison.OrdinalIgnoreCase)
                && long.TryParse(value, out long parsedUserId))
            {
                UserId = parsedUserId;
            }
            else if (name.Equals(CookieVipType, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(value, out int parsedVipType))
            {
                VipType = parsedVipType;
            }
            else if (name.Equals(CookieVipToken, StringComparison.OrdinalIgnoreCase))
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
                Mac,
                Dfid,
                Uuid,
                UserId,
                Token,
                T1,
                VipType,
                VipToken,
                new Dictionary<string, string>(_cookies, StringComparer.OrdinalIgnoreCase));
        }
    }
}

/// <summary>
/// Serializable snapshot of a <see cref="KuGouSession"/>.
/// </summary>
public sealed record KuGouSessionState(
    string DeviceGuid,
    string Mid,
    string Dev,
    string Mac,
    string Dfid,
    string Uuid,
    long UserId,
    string? Token,
    string? T1,
    int VipType,
    string? VipToken);

internal sealed record KuGouSessionSnapshot(
    string DeviceGuid,
    string Mid,
    string Dev,
    string Mac,
    string Dfid,
    string Uuid,
    long UserId,
    string? Token,
    string? T1,
    int VipType,
    string? VipToken,
    IReadOnlyDictionary<string, string> Cookies);
