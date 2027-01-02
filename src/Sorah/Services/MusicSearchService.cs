using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using KuGouMusic.Sdk;
using KuGouMusic.Sdk.Models.Search;
using Sorah.Models;

namespace Sorah.Services;

/// <summary>
/// Executes KuGou complex and category search requests and projects only required fields into memory-lean models.
/// </summary>
public sealed partial class MusicSearchService : IMusicSearchService
{
    private static readonly string[] AccentPalette =
    [
        "#1677FF",
        "#2F54EB",
        "#722ED1",
        "#13C2C2",
        "#00B42A",
        "#FA8C16",
        "#EB2F96",
        "#096DD9",
    ];

    private readonly KuGouClient _client;

    public MusicSearchService(KuGouClient client)
    {
        _client = client;
    }

    public async Task<ComplexSearchSnapshot> SearchComplexAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyword);

        ComplexSearchResult result = await _client.Search
            .SearchComplexAsync(keyword, page, pageSize, cancellationToken)
            .ConfigureAwait(false);

        return ProjectComplexSearch(keyword, result);
    }

    public async Task<SearchPageResult<TrackItem>> SearchSongsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        int startIndex = 1,
        CancellationToken cancellationToken = default)
    {
        SearchResult<JsonElement> result = await ExecuteCategorySearchAsync(
            keyword,
            SearchType.Song,
            page,
            pageSize,
            cancellationToken).ConfigureAwait(false);

        var items = new List<TrackItem>(result.Lists.Count);
        int baseIndex = Math.Max(1, startIndex);
        foreach (JsonElement item in result.Lists)
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            items.Add(ProjectSongItem(item, baseIndex + items.Count));
        }

        return CreatePageResult(items, result, page, pageSize, baseIndex);
    }

    public async Task<SearchPageResult<SearchPlaylistRowItem>> SearchPlaylistsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        int startIndex = 1,
        CancellationToken cancellationToken = default)
    {
        SearchResult<JsonElement> result = await ExecuteCategorySearchAsync(
            keyword,
            SearchType.Special,
            page,
            pageSize,
            cancellationToken).ConfigureAwait(false);

        var items = new List<SearchPlaylistRowItem>(result.Lists.Count);
        int baseIndex = Math.Max(1, startIndex);
        foreach (JsonElement item in result.Lists)
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            items.Add(ProjectPlaylistRowItem(item, baseIndex + items.Count));
        }

        return CreatePageResult(items, result, page, pageSize, baseIndex);
    }

    public async Task<SearchPageResult<SearchAlbumItem>> SearchAlbumsAsync(
        string keyword,
        int page = 1,
        int pageSize = 20,
        int startIndex = 1,
        CancellationToken cancellationToken = default)
    {
        SearchResult<JsonElement> result = await ExecuteCategorySearchAsync(
            keyword,
            SearchType.Album,
            page,
            pageSize,
            cancellationToken).ConfigureAwait(false);

        var items = new List<SearchAlbumItem>(result.Lists.Count);
        int baseIndex = Math.Max(1, startIndex);
        foreach (JsonElement item in result.Lists)
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            items.Add(ProjectAlbumItem(item, baseIndex + items.Count, coverSize: "150"));
        }

        return CreatePageResult(items, result, page, pageSize, baseIndex);
    }

    public async Task<SearchPageResult<SearchArtistItem>> SearchArtistsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        CancellationToken cancellationToken = default)
    {
        SearchResult<JsonElement> result = await ExecuteCategorySearchAsync(
            keyword,
            SearchType.Author,
            page,
            pageSize,
            cancellationToken).ConfigureAwait(false);

        var items = new List<SearchArtistItem>(result.Lists.Count);
        int baseIndex = ((Math.Max(1, page) - 1) * Math.Max(1, pageSize)) + 1;
        foreach (JsonElement item in result.Lists)
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            items.Add(ProjectArtistItem(item, baseIndex + items.Count));
        }

        return CreatePageResult(items, result, page, pageSize, baseIndex);
    }

    public async Task<SearchPageResult<SearchMvItem>> SearchMvsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        CancellationToken cancellationToken = default)
    {
        SearchResult<JsonElement> result = await ExecuteCategorySearchAsync(
            keyword,
            SearchType.Mv,
            page,
            pageSize,
            cancellationToken).ConfigureAwait(false);

        var items = new List<SearchMvItem>(result.Lists.Count);
        int baseIndex = ((Math.Max(1, page) - 1) * Math.Max(1, pageSize)) + 1;
        foreach (JsonElement item in result.Lists)
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            items.Add(ProjectMvItem(item, baseIndex + items.Count));
        }

        return CreatePageResult(items, result, page, pageSize, baseIndex);
    }

    public async Task<SearchPageResult<SearchLyricRowItem>> SearchLyricsAsync(
        string keyword,
        int page = 1,
        int pageSize = 30,
        int startIndex = 1,
        CancellationToken cancellationToken = default)
    {
        SearchResult<JsonElement> result = await ExecuteCategorySearchAsync(
            keyword,
            SearchType.Lyric,
            page,
            pageSize,
            cancellationToken).ConfigureAwait(false);

        var items = new List<SearchLyricRowItem>(result.Lists.Count);
        int baseIndex = Math.Max(1, startIndex);
        foreach (JsonElement item in result.Lists)
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            TrackItem track = ProjectSongItem(item, baseIndex + items.Count);
            List<string> lyricLines = ParseLyricLines(GetString(item, "lyric", "Lyric"));
            items.Add(new SearchLyricRowItem
            {
                Track = track,
                LyricLines = lyricLines,
            });
        }

        return CreatePageResult(items, result, page, pageSize, baseIndex);
    }

    internal static ComplexSearchSnapshot ProjectComplexSearch(string keyword, ComplexSearchResult result)
    {
        var songs = new List<TrackItem>();
        var playlists = new List<PlaylistSummary>();
        var albums = new List<SearchAlbumItem>();
        var artists = new List<SearchArtistItem>();
        var mvs = new List<SearchMvItem>();
        SearchArtistItem? topArtist = null;
        SearchAlbumItem? topAlbum = null;

        foreach (JsonElement section in result.Lists)
        {
            if (section.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            string? sectionType = GetString(section, "type");
            if (string.IsNullOrWhiteSpace(sectionType)
                || !TryGetPropertyIgnoreCase(section, "lists", out JsonElement itemsElement)
                || itemsElement.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            switch (sectionType.ToLowerInvariant())
            {
                case "song":
                    ProjectComplexSongs(itemsElement, songs);
                    break;
                case "collect":
                    ProjectComplexPlaylists(itemsElement, playlists);
                    break;
                case "author":
                    ProjectComplexArtists(itemsElement, artists, ref topArtist);
                    break;
                case "album":
                    ProjectComplexAlbums(itemsElement, albums, ref topAlbum);
                    break;
                case "mv":
                    ProjectComplexMvs(itemsElement, mvs);
                    break;
            }
        }

        return new ComplexSearchSnapshot(
            keyword,
            topArtist,
            topAlbum,
            songs,
            playlists,
            albums,
            artists,
            mvs);
    }

    private Task<SearchResult<JsonElement>> ExecuteCategorySearchAsync(
        string keyword,
        SearchType searchType,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyword);

        int effectivePage = page > 0 ? page : 1;
        int effectivePageSize = pageSize > 0 ? pageSize : 30;

        return _client.Search.SearchAsync(
            new SearchRequest
            {
                Keywords = keyword,
                Type = searchType,
                Page = effectivePage,
                PageSize = effectivePageSize,
            },
            cancellationToken);
    }

    private static SearchPageResult<TItem> CreatePageResult<TItem>(
        IReadOnlyList<TItem> items,
        SearchResult<JsonElement> rawResult,
        int requestedPage,
        int requestedPageSize,
        int startIndex)
    {
        int effectivePage = rawResult.Page > 0 ? rawResult.Page : Math.Max(1, requestedPage);
        int effectivePageSize = rawResult.PageSize > 0 ? rawResult.PageSize : Math.Max(1, requestedPageSize);
        int total = Math.Max(0, rawResult.Total);

        bool hasMore = items.Count > 0
            && (total > 0
                ? (startIndex - 1 + items.Count) < total
                : items.Count >= effectivePageSize);

        return new SearchPageResult<TItem>(
            Items: items,
            Total: total,
            Page: effectivePage,
            PageSize: effectivePageSize,
            HasMore: hasMore);
    }

    private static void ProjectComplexSongs(JsonElement itemsElement, List<TrackItem> target)
    {
        foreach (JsonElement item in itemsElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            target.Add(ProjectSongItem(item, target.Count + 1));
        }
    }

    private static void ProjectComplexPlaylists(JsonElement itemsElement, List<PlaylistSummary> target)
    {
        foreach (JsonElement item in itemsElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            long specialId = GetInt64(item, "specialid");
            string? gid = GetString(item, "gid");
            string id = specialId > 0
                ? specialId.ToString(CultureInfo.InvariantCulture)
                : gid ?? $"collect-{target.Count + 1}";

            string name = CleanHighlightTags(GetString(item, "specialname")) ?? "未知歌单";
            string subtitle = CleanHighlightTags(FirstNonEmpty(GetString(item, "nickname"), GetString(item, "intro"))) ?? string.Empty;
            long totalPlayCount = GetInt64(item, "total_play_count");
            long playCount = totalPlayCount > 0 ? totalPlayCount : GetInt64(item, "play_count");
            int trackCount = GetInt32(item, "song_count");
            string? coverUrl = NormalizeCoverUrl(GetString(item, "img"), "240");

            target.Add(new PlaylistSummary(
                Id: id,
                Name: name,
                Subtitle: subtitle,
                PlayCount: playCount,
                TrackCount: trackCount,
                AccentHex: PickAccent(target.Count),
                IsCreatedByUser: false,
                CoverUrl: coverUrl,
                Gid: gid));
        }
    }

    private static void ProjectComplexArtists(
        JsonElement itemsElement,
        List<SearchArtistItem> target,
        ref SearchArtistItem? topArtist)
    {
        foreach (JsonElement item in itemsElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            SearchArtistItem artist = ProjectArtistItem(item, target.Count + 1);
            target.Add(artist);
            topArtist ??= artist;
        }
    }

    private static void ProjectComplexAlbums(
        JsonElement itemsElement,
        List<SearchAlbumItem> target,
        ref SearchAlbumItem? topAlbum)
    {
        foreach (JsonElement item in itemsElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            SearchAlbumItem album = ProjectAlbumItem(item, target.Count + 1);
            target.Add(album);
            topAlbum ??= album;
        }
    }

    private static void ProjectComplexMvs(JsonElement itemsElement, List<SearchMvItem> target)
    {
        foreach (JsonElement item in itemsElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            target.Add(ProjectMvItem(item, target.Count + 1));
        }
    }

    private static TrackItem ProjectSongItem(JsonElement item, int index)
    {
        string title = CleanHighlightTags(FirstNonEmpty(
            GetString(item, "SongName"),
            GetString(item, "OriSongName"),
            GetString(item, "FileName"))) ?? "未知歌曲";

        string artist = CleanHighlightTags(GetString(item, "SingerName")) ?? "未知歌手";

        // TODO(api-gap): /v1/search/lyric does not return AlbumName (only AlbumID), so Album stays empty for lyric search rows.
        string album = CleanHighlightTags(GetString(item, "AlbumName")) ?? string.Empty;
        int duration = GetInt32(item, "Duration", "TimeLength");
        string? fileHash = GetString(item, "FileHash");
        long mixSongId = GetInt64(item, "MixSongID", "ID", "LyricID");
        string? mvHash = GetString(item, "MvHash");
        string? sqHash = FirstNonEmpty(
            GetString(item, "SQFileHash", "SQHash"),
            GetNestedString(item, "SQ", "Hash"));
        string? resHash = FirstNonEmpty(
            GetString(item, "ResFileHash"),
            GetNestedString(item, "Res", "Hash"));
        int privilege = GetInt32(item, "Privilege");
        int payType = GetInt32(item, "PayType");
        int isOriginal = GetInt32(item, "IsOriginal");
        if (isOriginal == 0)
        {
            isOriginal = GetNestedInt32(item, "trans_param", "is_original");
        }

        string? tagContent = CleanHighlightTags(GetString(item, "TagContent"));
        string? rawCover = FirstNonEmpty(
            GetString(item, "Image"),
            GetNestedString(item, "trans_param", "union_cover"));

        string qualityBadge = !string.IsNullOrWhiteSpace(resHash)
            ? "Hi-Res"
            : !string.IsNullOrWhiteSpace(sqHash)
                ? "SQ"
                : "HQ";

        string? highlightTag = !string.IsNullOrWhiteSpace(tagContent) && tagContent.Length <= 14
            ? tagContent
            : null;

        // TODO(api-gap): KuGou search endpoints (/search/complex, /v2/search/song, /v1/search/lyric) do not return user favorite (IsLiked) state.
        return new TrackItem
        {
            Index = index,
            Title = title,
            Artist = artist,
            Album = album,
            DurationText = FormatDuration(duration, fallbackZero: true),
            CoverHex = PickAccent(index - 1),
            CoverUrl = NormalizeCoverUrl(rawCover, "150"),
            FileHash = string.IsNullOrWhiteSpace(fileHash) ? null : fileHash,
            MixSongId = mixSongId,
            IsVip = privilege == 10 || payType == 3,
            WhiteTag = isOriginal == 1 ? "原唱" : null,
            HasMv = !string.IsNullOrWhiteSpace(mvHash),
            HighlightTag = highlightTag,
            QualityBadge = qualityBadge,
        };
    }

    private static SearchPlaylistRowItem ProjectPlaylistRowItem(JsonElement item, int index)
    {
        long specialId = GetInt64(item, "specialid");
        string? gid = GetString(item, "gid");
        string id = specialId > 0
            ? specialId.ToString(CultureInfo.InvariantCulture)
            : gid ?? $"collect-{index}";

        string name = CleanHighlightTags(GetString(item, "specialname")) ?? "未知歌单";
        string creatorName = CleanHighlightTags(GetString(item, "nickname")) ?? string.Empty;
        string? matchedSongName = CleanHighlightTags(GetString(item, "contain"));
        long totalPlayCount = GetInt64(item, "total_play_count");
        long playCount = totalPlayCount > 0 ? totalPlayCount : GetInt64(item, "play_count");
        int trackCount = GetInt32(item, "song_count");
        string? coverUrl = NormalizeCoverUrl(GetString(item, "img"), "150");

        return new SearchPlaylistRowItem(
            Index: index,
            Id: id,
            Name: name,
            CoverUrl: coverUrl,
            AccentHex: PickAccent(index - 1),
            MatchedSongName: string.IsNullOrWhiteSpace(matchedSongName) ? null : matchedSongName,
            TrackCount: trackCount,
            CreatorName: creatorName,
            PlayCount: playCount,
            Gid: gid);
    }

    private static SearchAlbumItem ProjectAlbumItem(JsonElement item, int index, string coverSize = "240")
    {
        string albumId = GetString(item, "albumid") ?? string.Empty;
        string albumName = CleanHighlightTags(GetString(item, "albumname")) ?? "未知专辑";
        string singerName = CleanHighlightTags(FirstNonEmpty(
            GetString(item, "singer"),
            GetString(item, "singername"))) ?? string.Empty;
        string publishTime = FormatPublishDate(GetString(item, "publish_time"));
        string? coverUrl = NormalizeCoverUrl(GetString(item, "img"), coverSize);

        return new SearchAlbumItem(
            AlbumId: albumId,
            Name: albumName,
            SingerName: singerName,
            PublishTime: publishTime,
            CoverUrl: coverUrl,
            AccentHex: PickAccent(index),
            Index: index);
    }

    private static SearchArtistItem ProjectArtistItem(JsonElement item, int index)
    {
        long authorId = GetInt64(item, "AuthorId");
        string name = CleanHighlightTags(GetString(item, "AuthorName")) ?? "未知歌手";
        string? avatarUrl = NormalizeCoverUrl(GetString(item, "Avatar"), "240");
        int audioCount = GetInt32(item, "AudioCount");
        long fansNum = GetInt64(item, "FansNum");

        return new SearchArtistItem(
            AuthorId: authorId,
            Name: name,
            AvatarUrl: avatarUrl,
            AudioCount: audioCount,
            FansNum: fansNum,
            AccentHex: PickAccent(index - 1));
    }

    private static SearchMvItem ProjectMvItem(JsonElement item, int index)
    {
        string mvHash = GetString(item, "MvHash") ?? string.Empty;
        long mvId = GetInt64(item, "MvID", "VideoID");
        long mixSongId = GetInt64(item, "MixSongID");
        string title = CleanHighlightTags(FirstNonEmpty(
            GetString(item, "MvName"),
            GetString(item, "FileName"))) ?? "未知 MV";
        string singerName = CleanHighlightTags(GetString(item, "SingerName")) ?? string.Empty;
        string? coverUrl = NormalizeMvCoverUrl(GetString(item, "Pic"), "400");
        int duration = GetInt32(item, "Duration");

        // TODO(api-gap): MV search responses (/search/complex & /v1/search/mv) do not include a dedicated play_count field; using HistoryHeat when available.
        long playCount = GetInt64(item, "PlayCount", "play_count", "play_times", "HistoryHeat");

        return new SearchMvItem(
            MvHash: mvHash,
            MvId: mvId,
            MixSongId: mixSongId,
            Title: title,
            SingerName: singerName,
            CoverUrl: coverUrl,
            DurationText: FormatDuration(duration, fallbackZero: false),
            AccentHex: PickAccent(index + 1),
            PlayCount: playCount);
    }

    private static string PickAccent(int index) => AccentPalette[Math.Abs(index) % AccentPalette.Length];

    private static string? NormalizeCoverUrl(string? raw, string size)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return raw.Trim().Replace("{size}", size, StringComparison.OrdinalIgnoreCase);
    }

    private static string? NormalizeMvCoverUrl(string? raw, string size)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string trimmed = raw.Trim();
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains('/'))
        {
            return NormalizeCoverUrl(trimmed, size);
        }

        if (trimmed.Length >= 8 && IsAllAsciiDigits(trimmed.AsSpan(0, 8)))
        {
            return $"http://imge.kugou.com/mvhdpic/{size}/{trimmed[..8]}/{trimmed}";
        }

        return $"http://imge.kugou.com/mvhdpic/{size}/{trimmed}";
    }

    private static bool IsAllAsciiDigits(ReadOnlySpan<char> value)
    {
        foreach (char ch in value)
        {
            if (ch is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }

    private static string FormatDuration(int seconds, bool fallbackZero)
    {
        if (seconds <= 0)
        {
            return fallbackZero ? "00:00" : string.Empty;
        }

        return $"{seconds / 60:D2}:{seconds % 60:D2}";
    }

    private static string FormatPublishDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        string trimmed = raw.Trim();
        if (trimmed.Length >= 10
            && DateTime.TryParseExact(
                trimmed[..10],
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out _))
        {
            return trimmed[..10];
        }

        if (DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
        {
            return parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return trimmed;
    }

    private static string? CleanHighlightTags(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string stripped = HighlightTagRegex().Replace(raw, string.Empty);
        string decoded = WebUtility.HtmlDecode(stripped).Trim();
        return string.IsNullOrWhiteSpace(decoded) ? null : decoded;
    }

    private static List<string> ParseLyricLines(string? rawLyric)
    {
        if (string.IsNullOrWhiteSpace(rawLyric))
        {
            return [];
        }

        string normalized = HighlightTagRegex().Replace(rawLyric, string.Empty);
        normalized = WebUtility.HtmlDecode(normalized);

        string[] segments = LyricSeparatorRegex().Split(normalized);
        var lines = new List<string>(segments.Length);
        foreach (string segment in segments)
        {
            string line = segment.Trim();
            if (!string.IsNullOrWhiteSpace(line))
            {
                lines.Add(line);
            }
        }

        return lines;
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (string? value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.TryGetProperty(name, out value))
        {
            return true;
        }

        foreach (JsonProperty property in obj.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? GetNestedString(JsonElement obj, string containerName, string fieldName)
    {
        if (TryGetPropertyIgnoreCase(obj, containerName, out JsonElement child)
            && child.ValueKind == JsonValueKind.Object)
        {
            return GetString(child, fieldName);
        }

        return null;
    }

    private static int GetNestedInt32(JsonElement obj, string containerName, string fieldName)
    {
        if (TryGetPropertyIgnoreCase(obj, containerName, out JsonElement child)
            && child.ValueKind == JsonValueKind.Object)
        {
            return GetInt32(child, fieldName);
        }

        return 0;
    }

    private static string? GetString(JsonElement obj, params string[] names)
    {
        foreach (string name in names)
        {
            if (!TryGetPropertyIgnoreCase(obj, name, out JsonElement value))
            {
                continue;
            }

            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    return value.GetString();
                case JsonValueKind.Number:
                    return value.GetRawText();
            }
        }

        return null;
    }

    private static int GetInt32(JsonElement obj, params string[] names)
    {
        foreach (string name in names)
        {
            if (!TryGetPropertyIgnoreCase(obj, name, out JsonElement value))
            {
                continue;
            }

            if (value.ValueKind == JsonValueKind.Number)
            {
                if (value.TryGetInt32(out int intVal))
                {
                    return intVal;
                }

                if (value.TryGetInt64(out long longVal))
                {
                    return (int)Math.Clamp(longVal, int.MinValue, int.MaxValue);
                }

                if (value.TryGetDouble(out double doubleVal))
                {
                    return (int)Math.Clamp(doubleVal, int.MinValue, int.MaxValue);
                }
            }
            else if (value.ValueKind == JsonValueKind.String)
            {
                string? text = value.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                    {
                        return parsed;
                    }

                    if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedDouble))
                    {
                        return (int)Math.Clamp(parsedDouble, int.MinValue, int.MaxValue);
                    }
                }
            }
        }

        return 0;
    }

    private static long GetInt64(JsonElement obj, params string[] names)
    {
        foreach (string name in names)
        {
            if (!TryGetPropertyIgnoreCase(obj, name, out JsonElement value))
            {
                continue;
            }

            if (value.ValueKind == JsonValueKind.Number)
            {
                if (value.TryGetInt64(out long longVal))
                {
                    return longVal;
                }

                if (value.TryGetDouble(out double doubleVal))
                {
                    return (long)Math.Clamp(doubleVal, long.MinValue, long.MaxValue);
                }
            }
            else if (value.ValueKind == JsonValueKind.String)
            {
                string? text = value.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
                    {
                        return parsed;
                    }

                    if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedDouble))
                    {
                        return (long)Math.Clamp(parsedDouble, long.MinValue, long.MaxValue);
                    }
                }
            }
        }

        return 0;
    }

    [GeneratedRegex("</?em[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex HighlightTagRegex();

    [GeneratedRegex(@"(?:\r\n|\r|\n| {2,})")]
    private static partial Regex LyricSeparatorRegex();
}
