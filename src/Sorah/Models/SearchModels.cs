using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Sorah.Models;

/// <summary>
/// Supported search categories on the search results page.
/// </summary>
public enum SearchTabKind
{
    Complex,
    Song,
    Playlist,
    Album,
    Artist,
    Mv,
    Lyric,
}

/// <summary>
/// Selectable search tab item for the search page header strip.
/// </summary>
public partial class SearchTabItem : ObservableObject
{
    public required SearchTabKind Kind { get; init; }
    public required string Label { get; init; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

/// <summary>
/// Lean artist summary projected from KuGou search results.
/// </summary>
public sealed record SearchArtistItem(
    long AuthorId,
    string Name,
    string? AvatarUrl,
    int AudioCount,
    long FansNum,
    string AccentHex)
{
    public string SongCountText => $"单曲：{AudioCount} 首";

    public string FormattedFansCount => FansNum switch
    {
        >= 10_000 => string.Format(CultureInfo.InvariantCulture, "{0:0.0}万", FansNum / 10_000.0),
        _ => FansNum.ToString(CultureInfo.InvariantCulture),
    };

    public string FansCountText => $"{FormattedFansCount}粉丝";

    public string SpotlightTitle => $"歌手：{Name}";

    public string SpotlightStatsText => $"单曲 {AudioCount} · 粉丝 {FormattedFansCount}";
}

/// <summary>
/// Lean album summary projected from KuGou search results.
/// </summary>
public sealed record SearchAlbumItem(
    string AlbumId,
    string Name,
    string SingerName,
    string PublishTime,
    string? CoverUrl,
    string AccentHex)
{
    public string SpotlightTitle => $"专辑：{Name}";

    public string SubtitleText => string.IsNullOrWhiteSpace(PublishTime)
        ? SingerName
        : string.IsNullOrWhiteSpace(SingerName)
            ? PublishTime
            : $"{SingerName} · {PublishTime}";
}

/// <summary>
/// Lean MV summary projected from KuGou search results.
/// </summary>
public sealed record SearchMvItem(
    string MvHash,
    long MvId,
    long MixSongId,
    string Title,
    string SingerName,
    string? CoverUrl,
    string DurationText,
    string AccentHex)
{
    public bool HasDuration => !string.IsNullOrWhiteSpace(DurationText);
}

/// <summary>
/// Projected complex search snapshot containing only UI-required and follow-up identifier fields.
/// </summary>
public sealed record ComplexSearchSnapshot(
    string Keyword,
    SearchArtistItem? TopArtist,
    SearchAlbumItem? TopAlbum,
    IReadOnlyList<TrackItem> Songs,
    IReadOnlyList<PlaylistSummary> Playlists,
    IReadOnlyList<SearchAlbumItem> Albums,
    IReadOnlyList<SearchArtistItem> Artists,
    IReadOnlyList<SearchMvItem> Mvs);
