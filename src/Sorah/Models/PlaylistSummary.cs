using System.Globalization;

namespace Sorah.Models;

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
    public string FormattedPlayCount => PlayCount switch
    {
        >= 100_000_000 => string.Format(CultureInfo.InvariantCulture, "{0:0.0}亿", PlayCount / 100_000_000.0),
        >= 10_000 => string.Format(CultureInfo.InvariantCulture, "{0:0.0}w", PlayCount / 10_000.0),
        >= 1_000 => string.Format(CultureInfo.InvariantCulture, "{0:0.0}k", PlayCount / 1_000.0),
        _ => PlayCount.ToString(CultureInfo.InvariantCulture)
    };

    public string PlayCountText => FormattedPlayCount;
}
