using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AsyncImageLoader.Core.Caching;

namespace Sorah.Services;

/// <summary>
/// Thread-safe in-memory LRU cache for compressed image bytes with a strict byte-size budget.
/// Prevents re-downloading images when switching tabs without writing any files to disk.
/// </summary>
public sealed class BoundedMemoryImageByteCache : IImageByteCache
{
    public const long DefaultMaxBytes = 16L * 1024L * 1024L;

    private readonly long _maxBytes;
    private readonly Lock _lock = new();
    private readonly Dictionary<string, LinkedListNode<CacheEntry>> _entries = new(StringComparer.Ordinal);
    private readonly LinkedList<CacheEntry> _lru = new();
    private long _currentBytes;

    public BoundedMemoryImageByteCache(long maxBytes = DefaultMaxBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        _maxBytes = maxBytes;
    }

    public long CurrentBytes
    {
        get
        {
            lock (_lock)
            {
                return _currentBytes;
            }
        }
    }

    public int ItemCount
    {
        get
        {
            lock (_lock)
            {
                return _entries.Count;
            }
        }
    }

    public Task<Stream?> GetAsync(string key, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<Stream?>(cancellationToken);
        }

        if (string.IsNullOrEmpty(key))
        {
            return Task.FromResult<Stream?>(null);
        }

        lock (_lock)
        {
            if (!_entries.TryGetValue(key, out LinkedListNode<CacheEntry>? node))
            {
                return Task.FromResult<Stream?>(null);
            }

            if (node != _lru.First)
            {
                _lru.Remove(node);
                _lru.AddFirst(node);
            }

            return Task.FromResult<Stream?>(new MemoryStream(node.Value.Data, writable: false));
        }
    }

    public async Task SetAsync(string key, Stream data, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(data);

        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        byte[] bytes = await ReadStreamBytesAsync(data, cancellationToken).ConfigureAwait(false);

        lock (_lock)
        {
            if (_entries.TryGetValue(key, out LinkedListNode<CacheEntry>? existing))
            {
                _currentBytes -= existing.Value.Data.Length;
                _lru.Remove(existing);
                _entries.Remove(key);
            }

            if (bytes.Length == 0 || bytes.Length > _maxBytes)
            {
                return;
            }

            var node = new LinkedListNode<CacheEntry>(new CacheEntry(key, bytes));
            _lru.AddFirst(node);
            _entries[key] = node;
            _currentBytes += bytes.Length;

            while (_currentBytes > _maxBytes && _lru.Last is { } tail)
            {
                _currentBytes -= tail.Value.Data.Length;
                _lru.RemoveLast();
                _entries.Remove(tail.Value.Key);
            }
        }
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        if (string.IsNullOrEmpty(key))
        {
            return Task.CompletedTask;
        }

        lock (_lock)
        {
            if (_entries.Remove(key, out LinkedListNode<CacheEntry>? node))
            {
                _currentBytes -= node.Value.Data.Length;
                _lru.Remove(node);
            }
        }

        return Task.CompletedTask;
    }

    public void Clear()
    {
        lock (_lock)
        {
            _entries.Clear();
            _lru.Clear();
            _currentBytes = 0;
        }
    }

    private static async Task<byte[]> ReadStreamBytesAsync(Stream stream, CancellationToken cancellationToken)
    {
        if (stream.CanSeek)
        {
            stream.Position = 0;
            if (stream is MemoryStream memoryStream && memoryStream.TryGetBuffer(out ArraySegment<byte> segment))
            {
                return segment.AsSpan().ToArray();
            }
        }

        await using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        return buffer.ToArray();
    }

    private readonly record struct CacheEntry(string Key, byte[] Data);
}
