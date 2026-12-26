using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace KuGouMusic.Sdk.Internal.Crypto;

/// <summary>
/// Cryptographic and device-identifier helpers ported from KuGouMusicApi/util/util.js and util/crypto.js.
/// </summary>
internal static class KuGouCrypto
{
    private const string UpperAlphanumericAlphabet = "1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    /// <summary>
    /// Computes the lowercase 32-character hexadecimal MD5 digest of a UTF-8 string.
    /// </summary>
    [SuppressMessage("Security", "CA5351:Do Not Use Broken Cryptographic Algorithms", Justification = "MD5 is required by the upstream KuGou API protocol.")]
    public static string ComputeMd5Hex(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(input)));
    }

    /// <summary>
    /// Computes the KuGou device MID as an unsigned big-endian decimal integer derived from MD5(input).
    /// Ported from KuGouMusicApi/util/util.js (calculateMid).
    /// </summary>
    [SuppressMessage("Security", "CA5351:Do Not Use Broken Cryptographic Algorithms", Justification = "MD5 is required by the upstream KuGou API protocol.")]
    public static string CalculateMid(string input)
    {
        ArgumentException.ThrowIfNullOrEmpty(input);
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
        var value = new BigInteger(hash, isUnsigned: true, isBigEndian: true);
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Generates a cryptographically random uppercase alphanumeric string (used for KUGOU_API_DEV).
    /// </summary>
    public static string GenerateRandomUpperAlphanumeric(int length = 10)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        return RandomNumberGenerator.GetString(UpperAlphanumericAlphabet, length);
    }
}
