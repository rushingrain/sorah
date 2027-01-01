using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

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
    string AccentHex,
    int Index = 0)
{
    public string IndexText => Index.ToString("D2", CultureInfo.InvariantCulture);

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
    string AccentHex,
    long PlayCount = 0)
{
    public bool HasDuration => !string.IsNullOrWhiteSpace(DurationText);

    public bool HasPlayCount => PlayCount > 0;

    public string FormattedPlayCount => CountFormatter.FormatPlayCount(PlayCount);
}

/// <summary>
/// Lean playlist table row projected from KuGou playlist search results.
/// </summary>
public sealed record SearchPlaylistRowItem(
    int Index,
    string Id,
    string Name,
    string? CoverUrl,
    string AccentHex,
    string? MatchedSongName,
    int TrackCount,
    string CreatorName,
    long PlayCount,
    string? Gid = null)
{
    public string IndexText => Index.ToString("D2", CultureInfo.InvariantCulture);

    public bool HasMatchedSong => !string.IsNullOrWhiteSpace(MatchedSongName);

    public string MatchedSongText => HasMatchedSong
        ? $"包含《{MatchedSongName}》"
        : string.Empty;

    public string TrackCountText => $"{TrackCount}首";

    public string FormattedPlayCount => CountFormatter.FormatPlayCount(PlayCount);
}

/// <summary>
/// Lean lyric search row combining track metadata with expandable matched lyric lines.
/// </summary>
public partial class SearchLyricRowItem : ObservableObject
{
    public required TrackItem Track { get; init; }

    public IReadOnlyList<string> LyricLines { get; init; } = [];

    public bool HasLyrics => LyricLines.Count > 0;

    public bool CanExpandLyrics => LyricLines.Count > 3;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayedLyricText))]
    [NotifyPropertyChangedFor(nameof(ExpandToggleText))]
    public partial bool IsExpanded { get; set; }

    public string DisplayedLyricText => !HasLyrics
        ? string.Empty
        : IsExpanded || LyricLines.Count <= 3
            ? string.Join(Environment.NewLine, LyricLines)
            : string.Join(Environment.NewLine, LyricLines.Take(3));

    public string ExpandToggleText => IsExpanded ? "收起歌词" : "展开歌词";

    [RelayCommand]
    private void ToggleExpand()
    {
        if (CanExpandLyrics)
        {
            IsExpanded = !IsExpanded;
        }
    }
}

/// <summary>
/// Paginated search page result returned by category search methods.
/// </summary>
public sealed record SearchPageResult<TItem>(
    IReadOnlyList<TItem> Items,
    int Total,
    int Page,
    int PageSize,
    bool HasMore);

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
