using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using KuGouMusic.Sdk;
using KuGouMusic.Sdk.Models.Search;
using Sorah.Models;

namespace Sorah.Services;

/// <summary>
/// Executes KuGou complex search requests and projects only required fields into memory-lean models.
/// </summary>
public sealed class MusicSearchService : IMusicSearchService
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
                    ProjectSongs(itemsElement, songs);
                    break;
                case "collect":
                    ProjectPlaylists(itemsElement, playlists);
                    break;
                case "author":
                    ProjectArtists(itemsElement, artists, ref topArtist);
                    break;
                case "album":
                    ProjectAlbums(itemsElement, albums, ref topAlbum);
                    break;
                case "mv":
                    ProjectMvs(itemsElement, mvs);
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

    private static void ProjectSongs(JsonElement itemsElement, List<TrackItem> target)
    {
        foreach (JsonElement item in itemsElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            int index = target.Count + 1;
            string title = FirstNonEmpty(
                GetString(item, "SongName"),
                GetString(item, "OriSongName"),
                GetString(item, "FileName")) ?? "未知歌曲";

            string artist = GetString(item, "SingerName") ?? "未知歌手";
            string album = GetString(item, "AlbumName") ?? string.Empty;
            int duration = GetInt32(item, "Duration");
            string? fileHash = GetString(item, "FileHash");
            long mixSongId = GetInt64(item, "MixSongID", "ID");
            string? mvHash = GetString(item, "MvHash");
            string? sqHash = GetString(item, "SQFileHash");
            string? resHash = GetString(item, "ResFileHash");
            int privilege = GetInt32(item, "Privilege");
            int payType = GetInt32(item, "PayType");
            int isOriginal = GetInt32(item, "IsOriginal");
            string? tagContent = GetString(item, "TagContent");

            string qualityBadge = !string.IsNullOrWhiteSpace(resHash)
                ? "Hi-Res"
                : !string.IsNullOrWhiteSpace(sqHash)
                    ? "SQ"
                    : "HQ";

            string? highlightTag = !string.IsNullOrWhiteSpace(tagContent) && tagContent.Length <= 14
                ? tagContent
                : null;

            target.Add(new TrackItem
            {
                Index = index,
                Title = title,
                Artist = artist,
                Album = album,
                DurationText = FormatDuration(duration, fallbackZero: true),
                CoverHex = PickAccent(index - 1),
                CoverUrl = NormalizeCoverUrl(GetString(item, "Image"), "240"),
                FileHash = string.IsNullOrWhiteSpace(fileHash) ? null : fileHash,
                MixSongId = mixSongId,
                IsVip = privilege == 10 || payType == 3,
                WhiteTag = isOriginal == 1 ? "原唱" : null,
                HasMv = !string.IsNullOrWhiteSpace(mvHash),
                HighlightTag = highlightTag,
                QualityBadge = qualityBadge,
            });
        }
    }

    private static void ProjectPlaylists(JsonElement itemsElement, List<PlaylistSummary> target)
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

            string name = GetString(item, "specialname") ?? "未知歌单";
            string subtitle = FirstNonEmpty(GetString(item, "nickname"), GetString(item, "intro")) ?? string.Empty;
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

    private static void ProjectArtists(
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

            long authorId = GetInt64(item, "AuthorId");
            string name = GetString(item, "AuthorName") ?? "未知歌手";
            string? avatarUrl = NormalizeCoverUrl(GetString(item, "Avatar"), "240");
            int audioCount = GetInt32(item, "AudioCount");
            long fansNum = GetInt64(item, "FansNum");

            var artist = new SearchArtistItem(
                AuthorId: authorId,
                Name: name,
                AvatarUrl: avatarUrl,
                AudioCount: audioCount,
                FansNum: fansNum,
                AccentHex: PickAccent(target.Count));

            target.Add(artist);
            topArtist ??= artist;
        }
    }

    private static void ProjectAlbums(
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

            string albumId = GetString(item, "albumid") ?? string.Empty;
            string albumName = GetString(item, "albumname") ?? "未知专辑";
            string singerName = GetString(item, "singer") ?? string.Empty;
            string publishTime = GetString(item, "publish_time") ?? string.Empty;
            string? coverUrl = NormalizeCoverUrl(GetString(item, "img"), "240");

            var album = new SearchAlbumItem(
                AlbumId: albumId,
                Name: albumName,
                SingerName: singerName,
                PublishTime: publishTime,
                CoverUrl: coverUrl,
                AccentHex: PickAccent(target.Count + 1));

            target.Add(album);
            topAlbum ??= album;
        }
    }

    private static void ProjectMvs(JsonElement itemsElement, List<SearchMvItem> target)
    {
        foreach (JsonElement item in itemsElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            string mvHash = GetString(item, "MvHash") ?? string.Empty;
            long mvId = GetInt64(item, "MvID", "VideoID");
            long mixSongId = GetInt64(item, "MixSongID");
            string title = FirstNonEmpty(GetString(item, "MvName"), GetString(item, "FileName")) ?? "未知 MV";
            string singerName = GetString(item, "SingerName") ?? string.Empty;
            string? coverUrl = NormalizeCoverUrl(GetString(item, "Pic"), "400");
            int duration = GetInt32(item, "Duration");

            target.Add(new SearchMvItem(
                MvHash: mvHash,
                MvId: mvId,
                MixSongId: mixSongId,
                Title: title,
                SingerName: singerName,
                CoverUrl: coverUrl,
                DurationText: FormatDuration(duration, fallbackZero: false),
                AccentHex: PickAccent(target.Count + 2)));
        }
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

    private static string FormatDuration(int seconds, bool fallbackZero)
    {
        if (seconds <= 0)
        {
            return fallbackZero ? "00:00" : string.Empty;
        }

        return $"{seconds / 60:D2}:{seconds % 60:D2}";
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
}
