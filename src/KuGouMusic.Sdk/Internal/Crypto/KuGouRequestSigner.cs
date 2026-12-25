using KuGouMusic.Sdk.Configuration;

namespace KuGouMusic.Sdk.Internal.Crypto;

/// <summary>
/// Request parameter signing algorithms ported from KuGouMusicApi/util/helper.js.
/// </summary>
internal static class KuGouRequestSigner
{
    /// <summary>
    /// Signs parameters using the Web signature algorithm (signatureWebParams).
    /// </summary>
    public static string SignWebParams(IReadOnlyDictionary<string, string> parameters, string? body = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        string joined = string.Concat(
            parameters
                .Select(static kvp => $"{kvp.Key}={kvp.Value}")
                .Order(StringComparer.Ordinal));

        return KuGouCrypto.ComputeMd5Hex(
            $"{KuGouProtocolConstants.WebSignatureSalt}{joined}{body ?? string.Empty}{KuGouProtocolConstants.WebSignatureSalt}");
    }

    /// <summary>
    /// Signs parameters using the Android signature algorithm (signatureAndroidParams).
    /// </summary>
    public static string SignAndroidParams(
        IReadOnlyDictionary<string, string> parameters,
        KuGouPlatform platform,
        string? body = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        string salt = platform == KuGouPlatform.Lite
            ? KuGouProtocolConstants.AndroidLiteSignatureSalt
            : KuGouProtocolConstants.AndroidStandardSignatureSalt;

        string joined = string.Concat(
            parameters
                .OrderBy(static kvp => kvp.Key, StringComparer.Ordinal)
                .Select(static kvp => $"{kvp.Key}={kvp.Value}"));

        return KuGouCrypto.ComputeMd5Hex($"{salt}{joined}{body ?? string.Empty}{salt}");
    }

    /// <summary>
    /// Signs parameters using the device registration signature algorithm (signatureRegisterParams).
    /// </summary>
    public static string SignRegisterParams(IReadOnlyDictionary<string, string> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        string joined = string.Concat(
            parameters.Values.Order(StringComparer.Ordinal));

        return KuGouCrypto.ComputeMd5Hex(
            $"{KuGouProtocolConstants.RegisterSignatureSalt}{joined}{KuGouProtocolConstants.RegisterSignatureSalt}");
    }
}
