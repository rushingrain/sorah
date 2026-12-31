using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Sorah.Models;

/// <summary>
/// Represents a single track row in high-density song tables, queues, and player bars.
/// </summary>
public partial class TrackItem : ObservableObject
{
    public required int Index { get; init; }
    public required string Title { get; init; }
    public required string Artist { get; init; }
    public required string Album { get; init; }
    public required string DurationText { get; init; }
    public required string CoverHex { get; init; }
    public string? CoverUrl { get; init; }
    public string? FileHash { get; init; }
    public long MixSongId { get; init; }
    public bool IsVip { get; init; }
    public bool IsFreeVipQuality { get; init; }
    public string QualityBadge { get; init; } = "HQ";
    public bool HasMv { get; init; }
    public string? WhiteTag { get; init; }
    public string? HighlightTag { get; init; }
    public bool HasWhiteTag => !string.IsNullOrEmpty(WhiteTag);
    public bool HasHighlightTag => !string.IsNullOrEmpty(HighlightTag);
    public bool IsAlternateRow => Index % 2 == 0;
    public string IndexText => Index.ToString("D2", CultureInfo.InvariantCulture);

    [ObservableProperty]
    public partial bool IsLiked { get; set; }

    [ObservableProperty]
    public partial bool IsPlaying { get; set; }
}
