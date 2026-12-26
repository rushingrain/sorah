using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Sorah.Services;

/// <summary>
/// Thread-safe, pure-value color specification extracted from cover pixels.
/// Safe to compute on background threads; converted to Avalonia Brushes on the UI thread.
/// </summary>
public readonly record struct ImmersiveColorSpec(
    Color BaseTop,
    Color BaseBottom,
    Color PrimaryInner,
    Color PrimaryMid,
    Color SecondaryInner,
    Color SecondaryMid,
    Color AccentInner,
    Color AccentMid);

/// <summary>
/// Holds a 4-layer static diffused mesh palette (deep tonal base + 3 radial glow brushes).
/// Must be constructed and accessed on the UI thread.
/// </summary>
public sealed record ImmersivePalette(
    IBrush BaseBrush,
    IBrush GlowPrimaryBrush,
    IBrush GlowSecondaryBrush,
    IBrush GlowAccentBrush);

/// <summary>
/// Extracts up to 3 well-separated dominant hues from cover artwork (32x32 pixels or hex fallback)
/// and builds a smooth static diffused glow background with no image silhouettes.
/// </summary>
public static class CoverColorExtractor
{
    public static ImmersivePalette CreateImmersivePalette(string? coverHex) =>
        BuildPalette(ExtractColorSpec(coverHex));

    public static async Task<ImmersiveColorSpec?> TryExtractColorSpecFromUrlAsync(
        string? url,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        try
        {
            using var lease = await AsyncImageLoader.ImageLoader.AsyncImageLoader
                .LoadAsync(new AsyncImageLoader.Core.Pipeline.ImageLoadRequest(url, null, null), cancellationToken)
                .ConfigureAwait(false);

            if (lease?.Image is not Bitmap bitmap)
            {
                return null;
            }

            using var stream = new MemoryStream();
            bitmap.Save(stream, new PngBitmapEncoderOptions());
            stream.Position = 0;

            using var thumb = WriteableBitmap.DecodeToWidth(stream, 32);
            using var fb = thumb.Lock();

            var buffer = new byte[fb.RowBytes * fb.Size.Height];
            Marshal.Copy(fb.Address, buffer, 0, buffer.Length);

            var isRgba = fb.Format == PixelFormats.Rgba8888;
            return ExtractColorSpec(
                buffer,
                fb.Size.Width,
                fb.Size.Height,
                fb.RowBytes,
                isRgba);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }

    public static ImmersiveColorSpec ExtractColorSpec(string? coverHex)
    {
        var baseColor = TryParseColor(coverHex) ?? Color.FromRgb(0x16, 0x77, 0xFF);
        RgbToHsl(baseColor, out var h, out var s, out _);

        var primaryHue = CorrectMuddyHue(h);
        var secondaryHue = CorrectMuddyHue((primaryHue + 28.0) % 360.0);
        var accentHue = CorrectMuddyHue((primaryHue - 26.0 + 360.0) % 360.0);
        var sat = Math.Clamp(s, 0.36, 0.62);

        return BuildColorSpec(
            (primaryHue, sat),
            (secondaryHue, Math.Clamp(sat * 0.90, 0.32, 0.56)),
            (accentHue, Math.Clamp(sat * 0.85, 0.28, 0.52)));
    }

    public static ImmersiveColorSpec ExtractColorSpec(
        ReadOnlySpan<byte> pixels,
        int width,
        int height,
        int rowBytes,
        bool isRgba)
    {
        if (pixels.IsEmpty || width <= 0 || height <= 0 || rowBytes <= 0)
        {
            return ExtractColorSpec((string?)null);
        }

        const int bucketCount = 36;
        Span<double> weights = stackalloc double[bucketCount];
        Span<double> weightedSat = stackalloc double[bucketCount];
        Span<double> weightedHueSin = stackalloc double[bucketCount];
        Span<double> weightedHueCos = stackalloc double[bucketCount];

        for (var y = 0; y < height; y++)
        {
            var rowStart = y * rowBytes;
            if (rowStart >= pixels.Length)
            {
                break;
            }

            for (var x = 0; x < width; x++)
            {
                var idx = rowStart + x * 4;
                if (idx + 3 >= pixels.Length)
                {
                    break;
                }

                var r = isRgba ? pixels[idx] : pixels[idx + 2];
                var g = pixels[idx + 1];
                var b = isRgba ? pixels[idx + 2] : pixels[idx];
                var a = pixels[idx + 3];
                if (a < 128)
                {
                    continue;
                }

                RgbToHsl(Color.FromRgb(r, g, b), out var h, out var s, out var l);

                // Ignore near-black, near-white, and flat gray pixels
                if (l < 0.06 || l > 0.94 || s < 0.12)
                {
                    continue;
                }

                var weight = (0.2 + s * 1.8) * (1.0 - Math.Abs(l - 0.5));
                var bucket = Math.Clamp((int)(h / 10.0), 0, bucketCount - 1);
                var rad = h * Math.PI / 180.0;

                weights[bucket] += weight;
                weightedSat[bucket] += s * weight;
                weightedHueSin[bucket] += Math.Sin(rad) * weight;
                weightedHueCos[bucket] += Math.Cos(rad) * weight;
            }
        }

        // Rank buckets by total score
        var candidates = new List<(double Hue, double Sat, double Score)>();
        for (var i = 0; i < bucketCount; i++)
        {
            if (weights[i] <= 0.05)
            {
                continue;
            }

            var avgHue = Math.Atan2(weightedHueSin[i], weightedHueCos[i]) * 180.0 / Math.PI;
            if (avgHue < 0)
            {
                avgHue += 360.0;
            }

            var avgSat = weightedSat[i] / weights[i];
            candidates.Add((avgHue, avgSat, weights[i]));
        }

        candidates.Sort((a, b) => b.Score.CompareTo(a.Score));

        // Grayscale / achromatic fallback -> refined slate-indigo triad
        if (candidates.Count == 0)
        {
            return BuildColorSpec(
                (215.0, 0.24),
                (232.0, 0.22),
                (198.0, 0.20));
        }

        var selected = new List<(double Hue, double Sat)>(3);
        foreach (var candidate in candidates)
        {
            var farEnough = true;
            foreach (var picked in selected)
            {
                if (HueDistance(candidate.Hue, picked.Hue) < 35.0)
                {
                    farEnough = false;
                    break;
                }
            }

            if (farEnough)
            {
                selected.Add((CorrectMuddyHue(candidate.Hue), Math.Clamp(candidate.Sat, 0.34, 0.62)));
                if (selected.Count == 3)
                {
                    break;
                }
            }
        }

        var primary = selected[0];
        var secondary = selected.Count > 1
            ? selected[1]
            : (CorrectMuddyHue((primary.Hue + 28.0) % 360.0), Math.Clamp(primary.Sat * 0.90, 0.30, 0.56));
        var accent = selected.Count > 2
            ? selected[2]
            : (CorrectMuddyHue((primary.Hue - 26.0 + 360.0) % 360.0), Math.Clamp(primary.Sat * 0.85, 0.28, 0.52));

        return BuildColorSpec(primary, secondary, accent);
    }

    /// <summary>
    /// Must be called on the UI thread because Avalonia Brushes are thread-affine.
    /// </summary>
    public static ImmersivePalette BuildPalette(ImmersiveColorSpec spec)
    {
        var baseBrush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            [
                new GradientStop(spec.BaseTop, 0.0),
                new GradientStop(spec.BaseBottom, 1.0)
            ]
        };

        var glowPrimary = CreateRadialGlow(
            center: new RelativePoint(0.24, 0.36, RelativeUnit.Relative),
            radiusX: 0.62,
            radiusY: 0.72,
            innerColor: spec.PrimaryInner,
            midColor: spec.PrimaryMid);

        var glowSecondary = CreateRadialGlow(
            center: new RelativePoint(0.84, 0.20, RelativeUnit.Relative),
            radiusX: 0.60,
            radiusY: 0.65,
            innerColor: spec.SecondaryInner,
            midColor: spec.SecondaryMid);

        var glowAccent = CreateRadialGlow(
            center: new RelativePoint(0.62, 0.88, RelativeUnit.Relative),
            radiusX: 0.58,
            radiusY: 0.58,
            innerColor: spec.AccentInner,
            midColor: spec.AccentMid);

        return new ImmersivePalette(baseBrush, glowPrimary, glowSecondary, glowAccent);
    }

    private static ImmersiveColorSpec BuildColorSpec(
        (double Hue, double Sat) primary,
        (double Hue, double Sat) secondary,
        (double Hue, double Sat) accent)
    {
        var baseTop = HslToColor(primary.Hue, Math.Clamp(primary.Sat * 0.45, 0.14, 0.28), 0.10);
        var baseBottom = HslToColor(primary.Hue, Math.Clamp(primary.Sat * 0.45, 0.14, 0.28), 0.06);

        return new ImmersiveColorSpec(
            BaseTop: baseTop,
            BaseBottom: baseBottom,
            PrimaryInner: WithAlpha(HslToColor(primary.Hue, primary.Sat, 0.36), 0xA8),
            PrimaryMid: WithAlpha(HslToColor(primary.Hue, primary.Sat * 0.9, 0.24), 0x42),
            SecondaryInner: WithAlpha(HslToColor(secondary.Hue, secondary.Sat, 0.32), 0x8C),
            SecondaryMid: WithAlpha(HslToColor(secondary.Hue, secondary.Sat * 0.9, 0.22), 0x34),
            AccentInner: WithAlpha(HslToColor(accent.Hue, accent.Sat, 0.28), 0x78),
            AccentMid: WithAlpha(HslToColor(accent.Hue, accent.Sat * 0.9, 0.18), 0x28));
    }

    private static RadialGradientBrush CreateRadialGlow(
        RelativePoint center,
        double radiusX,
        double radiusY,
        Color innerColor,
        Color midColor)
    {
        return new RadialGradientBrush
        {
            Center = center,
            GradientOrigin = center,
            RadiusX = new RelativeScalar(radiusX, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(radiusY, RelativeUnit.Relative),
            GradientStops =
            [
                new GradientStop(innerColor, 0.0),
                new GradientStop(midColor, 0.52),
                new GradientStop(Color.FromArgb(0x00, midColor.R, midColor.G, midColor.B), 1.0)
            ]
        };
    }

    private static double CorrectMuddyHue(double hue)
    {
        // Shift yellow/yellow-green range (46°..74°) gently toward warm amber (34°..47°)
        // so darkened yellows don't look muddy or olive.
        if (hue is >= 46.0 and <= 74.0)
        {
            var t = (hue - 46.0) / 28.0;
            return 34.0 + t * 13.0;
        }

        return hue;
    }

    private static double HueDistance(double h1, double h2)
    {
        var diff = Math.Abs(h1 - h2) % 360.0;
        return diff > 180.0 ? 360.0 - diff : diff;
    }

    private static Color WithAlpha(Color color, byte alpha) =>
        Color.FromArgb(alpha, color.R, color.G, color.B);

    private static Color? TryParseColor(string? hex) =>
        string.IsNullOrWhiteSpace(hex) ? null : (Color.TryParse(hex, out var parsed) ? parsed : null);

    private static void RgbToHsl(Color color, out double h, out double s, out double l)
    {
        var r = color.R / 255.0;
        var g = color.G / 255.0;
        var b = color.B / 255.0;

        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        l = (max + min) / 2.0;

        if (Math.Abs(max - min) < 1e-6)
        {
            h = 0;
            s = 0;
            return;
        }

        var d = max - min;
        s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);

        if (Math.Abs(max - r) < 1e-6)
        {
            h = (g - b) / d + (g < b ? 6.0 : 0.0);
        }
        else if (Math.Abs(max - g) < 1e-6)
        {
            h = (b - r) / d + 2.0;
        }
        else
        {
            h = (r - g) / d + 4.0;
        }

        h *= 60.0;
    }

    private static Color HslToColor(double h, double s, double l)
    {
        if (s <= 1e-6)
        {
            var gray = (byte)Math.Clamp(Math.Round(l * 255.0), 0, 255);
            return Color.FromRgb(gray, gray, gray);
        }

        var q = l < 0.5 ? l * (1.0 + s) : l + s - l * s;
        var p = 2.0 * l - q;
        var hk = h / 360.0;

        var r = HueToRgb(p, q, hk + 1.0 / 3.0);
        var g = HueToRgb(p, q, hk);
        var b = HueToRgb(p, q, hk - 1.0 / 3.0);

        return Color.FromRgb(
            (byte)Math.Clamp(Math.Round(r * 255.0), 0, 255),
            (byte)Math.Clamp(Math.Round(g * 255.0), 0, 255),
            (byte)Math.Clamp(Math.Round(b * 255.0), 0, 255));
    }

    private static double HueToRgb(double p, double q, double t)
    {
        if (t < 0)
        {
            t += 1.0;
        }

        if (t > 1)
        {
            t -= 1.0;
        }

        if (t < 1.0 / 6.0)
        {
            return p + (q - p) * 6.0 * t;
        }

        if (t < 0.5)
        {
            return q;
        }

        if (t < 2.0 / 3.0)
        {
            return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
        }

        return p;
    }
}
