using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AsyncImageLoader.Core.Pipeline;
using AsyncImageLoader.Core.Sources;

namespace Sorah.Services;

/// <summary>
/// Resolves base64-encoded <c>data:</c> image URIs for <see cref="AsyncImageLoader.ImageLoader"/>.
/// </summary>
public sealed class DataUriImageSourceResolver : IImageSourceResolver
{
    public Task<ResolvedImageSource?> ResolveAsync(
        ImageLoadRequest request,
        CancellationToken cancellationToken = default)
    {
        string? source = request.Source;
        if (string.IsNullOrWhiteSpace(source)
            || !source.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<ResolvedImageSource?>(null);
        }

        int commaIndex = source.IndexOf(',');
        if (commaIndex <= 5)
        {
            return Task.FromResult<ResolvedImageSource?>(null);
        }

        ReadOnlySpan<char> header = source.AsSpan(0, commaIndex);
        if (!header.Contains(";base64", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<ResolvedImageSource?>(null);
        }

        try
        {
            byte[] bytes = Convert.FromBase64String(source[(commaIndex + 1)..]);
            return Task.FromResult<ResolvedImageSource?>(
                new ResolvedImageSource(new MemoryStream(bytes, writable: false)));
        }
        catch (FormatException)
        {
            return Task.FromResult<ResolvedImageSource?>(null);
        }
    }
}
