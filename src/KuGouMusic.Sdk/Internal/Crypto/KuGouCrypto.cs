using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using KuGouMusic.Sdk.Configuration;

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

    /// <summary>
    /// Encrypts plaintext using AES-CBC-PKCS7 with explicit UTF-8 key and IV strings, returning lowercase hex.
    /// Ported from KuGouMusicApi/util/crypto.js (cryptoAesEncrypt).
    /// </summary>
    public static string AesCbcEncryptHex(string plaintext, string key, string iv)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentException.ThrowIfNullOrEmpty(iv);

        byte[] encrypted = AesCbcEncryptBytes(
            Encoding.UTF8.GetBytes(plaintext),
            Encoding.UTF8.GetBytes(key),
            Encoding.UTF8.GetBytes(iv));

        return Convert.ToHexStringLower(encrypted);
    }

    /// <summary>
    /// Decrypts hex-encoded AES-CBC-PKCS7 ciphertext with explicit UTF-8 key and IV strings.
    /// Ported from KuGouMusicApi/util/crypto.js (cryptoAesDecrypt).
    /// </summary>
    public static string AesCbcDecryptHex(string hexCiphertext, string key, string iv)
    {
        ArgumentNullException.ThrowIfNull(hexCiphertext);
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentException.ThrowIfNullOrEmpty(iv);

        byte[] decrypted = AesCbcDecryptBytes(
            Convert.FromHexString(hexCiphertext),
            Encoding.UTF8.GetBytes(key),
            Encoding.UTF8.GetBytes(iv));

        return Encoding.UTF8.GetString(decrypted);
    }

    /// <summary>
    /// Encrypts plaintext using a random 16-char lowercase alphanumeric temporary key (MD5-derived key/IV).
    /// Ported from KuGouMusicApi/util/crypto.js (cryptoAesEncrypt without opt).
    /// </summary>
    public static (string CipherHex, string TempKey) EncryptWithRandomAesKey(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        string tempKey = GenerateRandomUpperAlphanumeric(16).ToLowerInvariant();
        string derivedKey = ComputeMd5Hex(tempKey);
        string iv = derivedKey[16..];

        string cipherHex = AesCbcEncryptHex(plaintext, derivedKey, iv);
        return (cipherHex, tempKey);
    }

    /// <summary>
    /// Decrypts hex-encoded AES-CBC-PKCS7 ciphertext using the temporary key returned by <see cref="EncryptWithRandomAesKey"/>.
    /// Ported from KuGouMusicApi/util/crypto.js (cryptoAesDecrypt without iv).
    /// </summary>
    public static string DecryptWithTempAesKey(string hexCiphertext, string tempKey)
    {
        ArgumentNullException.ThrowIfNull(hexCiphertext);
        ArgumentException.ThrowIfNullOrEmpty(tempKey);

        string derivedKey = ComputeMd5Hex(tempKey);
        string iv = derivedKey[16..];

        return AesCbcDecryptHex(hexCiphertext, derivedKey, iv);
    }

    /// <summary>
    /// Encrypts plaintext using a random 6-char lowercase key (MD5-derived 16-byte key/IV), returning Base64.
    /// Ported from KuGouMusicApi/util/crypto.js (playlistAesEncrypt).
    /// </summary>
    public static (string CipherBase64, string Key) PlaylistAesEncrypt(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        string key = GenerateRandomUpperAlphanumeric(6).ToLowerInvariant();
        string md5 = ComputeMd5Hex(key);
        string encryptKey = md5[..16];
        string iv = md5[16..32];

        byte[] encrypted = AesCbcEncryptBytes(
            Encoding.UTF8.GetBytes(plaintext),
            Encoding.UTF8.GetBytes(encryptKey),
            Encoding.UTF8.GetBytes(iv));

        return (Convert.ToBase64String(encrypted), key);
    }

    /// <summary>
    /// Decrypts raw AES-CBC-PKCS7 bytes using the 6-char key returned by <see cref="PlaylistAesEncrypt"/>.
    /// Ported from KuGouMusicApi/util/crypto.js (playlistAesDecrypt).
    /// </summary>
    public static string PlaylistAesDecryptBytes(byte[] cipherBytes, string key)
    {
        ArgumentNullException.ThrowIfNull(cipherBytes);
        ArgumentException.ThrowIfNullOrEmpty(key);

        string md5 = ComputeMd5Hex(key);
        string encryptKey = md5[..16];
        string iv = md5[16..32];

        byte[] decrypted = AesCbcDecryptBytes(
            cipherBytes,
            Encoding.UTF8.GetBytes(encryptKey),
            Encoding.UTF8.GetBytes(iv));

        return Encoding.UTF8.GetString(decrypted);
    }

    /// <summary>
    /// Performs raw RSA encryption with right zero-padding (m^e mod n) matching cryptoRSAEncrypt in KuGouMusicApi.
    /// Ported from KuGouMusicApi/util/crypto.js (cryptoRSAEncrypt).
    /// </summary>
    public static string RsaRawEncryptHex(string plaintext, KuGouPlatform platform)
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        string pem = GetRsaPublicKeyPem(platform);
        using var rsa = RSA.Create();
        rsa.ImportFromPem(pem);
        RSAParameters parameters = rsa.ExportParameters(includePrivateParameters: false);

        int keyLength = parameters.Modulus!.Length;
        byte[] inputBytes = Encoding.UTF8.GetBytes(plaintext);
        if (inputBytes.Length > keyLength)
        {
            throw new ArgumentException($"Data length ({inputBytes.Length}) exceeds RSA key size ({keyLength}).", nameof(plaintext));
        }

        byte[] padded = new byte[keyLength];
        inputBytes.CopyTo(padded, 0);

        var message = new BigInteger(padded, isUnsigned: true, isBigEndian: true);
        var exponent = new BigInteger(parameters.Exponent!, isUnsigned: true, isBigEndian: true);
        var modulus = new BigInteger(parameters.Modulus, isUnsigned: true, isBigEndian: true);

        BigInteger encrypted = BigInteger.ModPow(message, exponent, modulus);
        byte[] encryptedBytes = encrypted.ToByteArray(isUnsigned: true, isBigEndian: true);
        return Convert.ToHexStringLower(encryptedBytes).PadLeft(keyLength * 2, '0');
    }

    /// <summary>
    /// Performs RSA PKCS#1 v1.5 encryption returning lowercase hex matching rsaEncrypt2 in KuGouMusicApi.
    /// Ported from KuGouMusicApi/util/crypto.js (rsaEncrypt2).
    /// </summary>
    public static string RsaPkcs1EncryptHex(string plaintext, KuGouPlatform platform)
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        string pem = GetRsaPublicKeyPem(platform);
        using var rsa = RSA.Create();
        rsa.ImportFromPem(pem);

        byte[] encrypted = rsa.Encrypt(Encoding.UTF8.GetBytes(plaintext), RSAEncryptionPadding.Pkcs1);
        return Convert.ToHexStringLower(encrypted);
    }

    private static string GetRsaPublicKeyPem(KuGouPlatform platform) => platform == KuGouPlatform.Lite
        ? KuGouProtocolConstants.LiteRsaPublicKeyPem
        : KuGouProtocolConstants.StandardRsaPublicKeyPem;

    private static byte[] AesCbcEncryptBytes(byte[] plaintextBytes, byte[] keyBytes, byte[] ivBytes)
    {
        using var aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = keyBytes;
        aes.IV = ivBytes;

        using ICryptoTransform encryptor = aes.CreateEncryptor();
        return encryptor.TransformFinalBlock(plaintextBytes, 0, plaintextBytes.Length);
    }

    private static byte[] AesCbcDecryptBytes(byte[] cipherBytes, byte[] keyBytes, byte[] ivBytes)
    {
        using var aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = keyBytes;
        aes.IV = ivBytes;

        using ICryptoTransform decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
    }
}
