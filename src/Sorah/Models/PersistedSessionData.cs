using System;

namespace Sorah.Models;

public sealed record PersistedSessionData
{
    public int SchemaVersion { get; init; } = 1;
    public string Platform { get; init; } = "Lite";
    public PersistedDeviceData? Device { get; init; }
    public PersistedAuthData? Auth { get; init; }
    public PersistedProfileCache? ProfileCache { get; init; }
}

public sealed record PersistedDeviceData
{
    public string DeviceGuid { get; init; } = string.Empty;
    public string Mid { get; init; } = string.Empty;
    public string Dev { get; init; } = string.Empty;
    public string Mac { get; init; } = string.Empty;
    public string Dfid { get; init; } = "-";
    public string Uuid { get; init; } = "-";
}

public sealed record PersistedAuthData
{
    public long UserId { get; init; }
    public string Token { get; init; } = string.Empty;
    public string? T1 { get; init; }
    public int VipType { get; init; }
    public string? VipToken { get; init; }
    public DateTimeOffset LastRefreshedAtUtc { get; init; }
    public DateTimeOffset ExpiresAtUtc { get; init; }
}

public sealed record PersistedProfileCache
{
    public string Nickname { get; init; } = string.Empty;
    public string? AvatarUrl { get; init; }
}
