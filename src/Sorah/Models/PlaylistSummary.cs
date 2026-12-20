namespace Sorah.Models;

/// <summary>
/// Summary model for playlist cards and sidebar playlist entries.
/// </summary>
public sealed record PlaylistSummary(
    string Id,
    string Name,
    string Subtitle,
    string PlayCountText,
    int TrackCount,
    string AccentHex,
    bool IsCreatedByUser = false);
