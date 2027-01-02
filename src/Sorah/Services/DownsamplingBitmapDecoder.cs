using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AsyncImageLoader.Core.Decoding;
using Avalonia.Media.Imaging;

namespace Sorah.Services;

/// <summary>
/// Bitmap decoder that downsamples oversized images to a bounded width while keeping smaller images native.
/// </summary>
public sealed class DownsamplingBitmapDecoder : IBitmapDecoder
{
    public const int DefaultMaxWidth = 400;

    private readonly int _maxWidth;

    public DownsamplingBitmapDecoder(int maxWidth = DefaultMaxWidth)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxWidth);
        _maxWidth = maxWidth;
    }

    public int MaxWidth => _maxWidth;

    public async Task<Bitmap> DecodeAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        cancellationToken.ThrowIfCancellationRequested();

        MemoryStream? ownedBuffer = null;
        try
        {
            MemoryStream seekableStream;
            if (stream is MemoryStream existing && existing.CanSeek && existing.TryGetBuffer(out ArraySegment<byte> segment))
            {
                seekableStream = existing;
            }
            else
            {
                if (stream.CanSeek)
                {
                    stream.Position = 0;
                }

                ownedBuffer = new MemoryStream();
                await stream.CopyToAsync(ownedBuffer, cancellationToken).ConfigureAwait(false);
                ownedBuffer.TryGetBuffer(out segment);
                seekableStream = ownedBuffer;
            }

            if (segment.Count == 0)
            {
                throw new InvalidDataException("Image stream is empty.");
            }

            bool downsample = ShouldDownsample(segment.AsSpan(), out _);

            return await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                seekableStream.Position = 0;
                return downsample
                    ? Bitmap.DecodeToWidth(seekableStream, _maxWidth)
                    : new Bitmap(seekableStream);
            }, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (ownedBuffer is not null)
            {
                await ownedBuffer.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    public bool ShouldDownsample(ReadOnlySpan<byte> data, out int originalWidth)
    {
        return TryReadImageWidth(data, out originalWidth) && originalWidth > _maxWidth;
    }

    public static bool TryReadImageWidth(ReadOnlySpan<byte> data, out int width)
    {
        width = 0;
        if (TryReadPngWidth(data, out width)
            || TryReadGifWidth(data, out width)
            || TryReadWebpWidth(data, out width)
            || TryReadBmpWidth(data, out width)
            || TryReadJpegWidth(data, out width))
        {
            return width > 0;
        }

        return false;
    }

    private static bool TryReadPngWidth(ReadOnlySpan<byte> data, out int width)
    {
        width = 0;
        if (data.Length < 24)
        {
            return false;
        }

        if (data[0] != 0x89 || data[1] != 0x50 || data[2] != 0x4E || data[3] != 0x47
            || data[4] != 0x0D || data[5] != 0x0A || data[6] != 0x1A || data[7] != 0x0A
            || data[12] != (byte)'I' || data[13] != (byte)'H' || data[14] != (byte)'D' || data[15] != (byte)'R')
        {
            return false;
        }

        int parsed = BinaryPrimitives.ReadInt32BigEndian(data.Slice(16, 4));
        if (parsed <= 0)
        {
            return false;
        }

        width = parsed;
        return true;
    }

    private static bool TryReadGifWidth(ReadOnlySpan<byte> data, out int width)
    {
        width = 0;
        if (data.Length < 10)
        {
            return false;
        }

        if (data[0] != (byte)'G' || data[1] != (byte)'I' || data[2] != (byte)'F' || data[3] != (byte)'8'
            || (data[4] != (byte)'7' && data[4] != (byte)'9') || data[5] != (byte)'a')
        {
            return false;
        }

        width = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(6, 2));
        return width > 0;
    }

    private static bool TryReadBmpWidth(ReadOnlySpan<byte> data, out int width)
    {
        width = 0;
        if (data.Length < 26 || data[0] != (byte)'B' || data[1] != (byte)'M')
        {
            return false;
        }

        int parsed = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(18, 4));
        if (parsed <= 0)
        {
            return false;
        }

        width = parsed;
        return true;
    }

    private static bool TryReadWebpWidth(ReadOnlySpan<byte> data, out int width)
    {
        width = 0;
        if (data.Length < 24
            || data[0] != (byte)'R' || data[1] != (byte)'I' || data[2] != (byte)'F' || data[3] != (byte)'F'
            || data[8] != (byte)'W' || data[9] != (byte)'E' || data[10] != (byte)'B' || data[11] != (byte)'P')
        {
            return false;
        }

        if (data[12] == (byte)'V' && data[13] == (byte)'P' && data[14] == (byte)'8' && data[15] == (byte)' '
            && data.Length >= 30
            && data[23] == 0x9D && data[24] == 0x01 && data[25] == 0x2A)
        {
            width = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(26, 2)) & 0x3FFF;
            return width > 0;
        }

        if (data[12] == (byte)'V' && data[13] == (byte)'P' && data[14] == (byte)'8' && data[15] == (byte)'L'
            && data.Length >= 25
            && data[20] == 0x2F)
        {
            uint packed = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(21, 4));
            width = (int)(packed & 0x3FFF) + 1;
            return width > 0;
        }

        if (data[12] == (byte)'V' && data[13] == (byte)'P' && data[14] == (byte)'8' && data[15] == (byte)'X'
            && data.Length >= 30)
        {
            width = (data[24] | (data[25] << 8) | (data[26] << 16)) + 1;
            return width > 0;
        }

        return false;
    }

    private static bool TryReadJpegWidth(ReadOnlySpan<byte> data, out int width)
    {
        width = 0;
        if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8)
        {
            return false;
        }

        int offset = 2;
        while (offset + 3 < data.Length)
        {
            while (offset < data.Length && data[offset] != 0xFF)
            {
                offset++;
            }

            while (offset < data.Length && data[offset] == 0xFF)
            {
                offset++;
            }

            if (offset >= data.Length)
            {
                return false;
            }

            byte marker = data[offset++];
            if (marker == 0x00 || marker == 0x01 || marker == 0xD8 || (marker >= 0xD0 && marker <= 0xD7))
            {
                continue;
            }

            if (marker == 0xD9 || marker == 0xDA)
            {
                return false;
            }

            if (offset + 2 > data.Length)
            {
                return false;
            }

            ushort segmentLength = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));
            if (segmentLength < 2 || offset + segmentLength > data.Length)
            {
                return false;
            }

            if (IsJpegStartOfFrameMarker(marker) && offset + 7 < data.Length)
            {
                width = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset + 5, 2));
                return width > 0;
            }

            offset += segmentLength;
        }

        return false;
    }

    private static bool IsJpegStartOfFrameMarker(byte marker)
    {
        return marker is 0xC0 or 0xC1 or 0xC2 or 0xC3
            or 0xC5 or 0xC6 or 0xC7
            or 0xC9 or 0xCA or 0xCB
            or 0xCD or 0xCE or 0xCF;
    }
}
