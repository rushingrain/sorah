using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Sorah.Services;

/// <summary>
/// Decoded cover bitmap paired with its thread-safe precomputed color specification.
/// </summary>
public sealed record LoadedCover(Bitmap Bitmap, ImmersiveColorSpec ColorSpec);

/// <summary>
/// Loads remote HTTP/HTTPS cover images directly into memory, extracts a multi-color spec
/// from a 32px thumbnail, and stores up to MaxEntries in a bounded LRU cache.
/// </summary>
public static class CoverImageLoader
{
    private const int MaxEntries = 35;

    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(8)
    };

    private static readonly Lock CacheLock = new();
    private static readonly Dictionary<string, LinkedListNode<(string Url, LoadedCover Cover)>> CacheMap =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly LinkedList<(string Url, LoadedCover Cover)> LruList = [];
    private static readonly ConcurrentDictionary<string, Lazy<Task<LoadedCover?>>> InFlight =
        new(StringComparer.OrdinalIgnoreCase);

    public static async Task<LoadedCover?> LoadAsync(string? url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        if (TryGetCached(url, out var cached))
        {
            return cached;
        }

        var entry = InFlight.GetOrAdd(url, CreateInFlightEntry);
        return await entry.Value.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static Lazy<Task<LoadedCover?>> CreateInFlightEntry(string url)
    {
        Lazy<Task<LoadedCover?>>? entry = null;
        entry = new Lazy<Task<LoadedCover?>>(
            () => FetchAndCacheAsync(url, entry!),
            LazyThreadSafetyMode.ExecutionAndPublication);
        return entry;
    }

    private static async Task<LoadedCover?> FetchAndCacheAsync(string url, Lazy<Task<LoadedCover?>> entry)
    {
        try
        {
            var bytes = await HttpClient.GetByteArrayAsync(url).ConfigureAwait(false);
            using var bitmapStream = new MemoryStream(bytes);
            var bitmap = new Bitmap(bitmapStream);

            var colorSpec = ExtractColorSpecFromBytes(bytes);
            var loaded = new LoadedCover(bitmap, colorSpec);
            AddToCache(url, loaded);
            return loaded;
        }
        catch
        {
            return null;
        }
        finally
        {
            InFlight.TryRemove(KeyValuePair.Create(url, entry));
        }
    }

    private static bool TryGetCached(string url, out LoadedCover? cover)
    {
        lock (CacheLock)
        {
            if (CacheMap.TryGetValue(url, out var node))
            {
                LruList.Remove(node);
                LruList.AddFirst(node);
                cover = node.Value.Cover;
                return true;
            }
        }

        cover = null;
        return false;
    }

    private static void AddToCache(string url, LoadedCover cover)
    {
        lock (CacheLock)
        {
            if (CacheMap.TryGetValue(url, out var existing))
            {
                LruList.Remove(existing);
                existing.Value = (url, cover);
                LruList.AddFirst(existing);
                return;
            }

            var node = new LinkedListNode<(string Url, LoadedCover Cover)>((url, cover));
            LruList.AddFirst(node);
            CacheMap[url] = node;

            while (CacheMap.Count > MaxEntries && LruList.Last is { } oldest)
            {
                LruList.RemoveLast();
                CacheMap.Remove(oldest.Value.Url);
                // Intentionally do not Dispose() the evicted Bitmap: an active <Image>
                // may still hold a reference to it, so GC finalization reclaims it safely.
            }
        }
    }

    private static ImmersiveColorSpec ExtractColorSpecFromBytes(byte[] bytes)
    {
        try
        {
            using var thumbStream = new MemoryStream(bytes);
            using var thumb = WriteableBitmap.DecodeToWidth(thumbStream, 32);
            using var fb = thumb.Lock();

            var buffer = new byte[fb.RowBytes * fb.Size.Height];
            Marshal.Copy(fb.Address, buffer, 0, buffer.Length);

            var isRgba = fb.Format == PixelFormats.Rgba8888;
            return CoverColorExtractor.ExtractColorSpec(
                buffer,
                fb.Size.Width,
                fb.Size.Height,
                fb.RowBytes,
                isRgba);
        }
        catch
        {
            return CoverColorExtractor.ExtractColorSpec((string?)null);
        }
    }
}
