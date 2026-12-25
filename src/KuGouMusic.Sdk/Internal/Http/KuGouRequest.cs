using KuGouMusic.Sdk.Internal.Crypto;

namespace KuGouMusic.Sdk.Internal.Http;

internal sealed record KuGouRequest(
    HttpMethod Method,
    string Path,
    Uri? BaseUri = null,
    IReadOnlyDictionary<string, string>? QueryParameters = null,
    object? Body = null,
    IReadOnlyDictionary<string, string>? Headers = null,
    KuGouEncryptType EncryptType = KuGouEncryptType.Android,
    bool ClearDefaultParams = false,
    bool ClearDefaultHeaders = false);
