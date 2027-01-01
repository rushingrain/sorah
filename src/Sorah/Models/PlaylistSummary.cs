using System.Globalization;

namespace Sorah.Models;

/// <summary>
/// Shared formatting helpers for large play and fan counts across cards and tables.
/// </summary>
public static class CountFormatter
{
    public static string FormatPlayCount(long count) => count switch
    {
        >= 100_000_000 => string.Format(CultureInfo.InvariantCulture, "{0:0.0}亿", count / 100_000_000.0),
        >= 10_000 => string.Format(CultureInfo.InvariantCulture, "{0:0.0}w", count / 10_000.0),
        >= 1_000 => string.Format(CultureInfo.InvariantCulture, "{0:0.0}k", count / 1_000.0),
        _ => count.ToString(CultureInfo.InvariantCulture)
    };
}

/// <summary>
/// Summary model for playlist cards and sidebar playlist entries.
/// </summary>
public sealed record PlaylistSummary(
    string Id,
    string Name,
    string Subtitle,
    long PlayCount,
    int TrackCount,
    string AccentHex,
    bool IsCreatedByUser = false,
    string? CoverUrl = null,
    string? Gid = null)
{
    public string FormattedPlayCount => CountFormatter.FormatPlayCount(PlayCount);

    public string PlayCountText => FormattedPlayCount;
}
