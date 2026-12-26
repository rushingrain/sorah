using System.Text.Json;
using KuGouMusic.Sdk.Exceptions;
using KuGouMusic.Sdk.Internal.Crypto;
using KuGouMusic.Sdk.Internal.Http;
using KuGouMusic.Sdk.Models;
using KuGouMusic.Sdk.Models.User;
using KuGouMusic.Sdk.Session;

namespace KuGouMusic.Sdk.Services;

/// <summary>
/// User service implementation for KuGou Music.
/// </summary>
internal sealed class UserService : IUserService
{
    private readonly KuGouRequestExecutor _executor;
    private readonly KuGouClientOptionsAccessor _optionsAccessor;
    private readonly KuGouSession _session;

    public UserService(
        KuGouRequestExecutor executor,
        Configuration.KuGouClientOptions options,
        KuGouSession session)
    {
        _executor = executor;
        _optionsAccessor = new KuGouClientOptionsAccessor(options);
        _session = session;
    }

    /// <inheritdoc />
    /// <remarks>Ported from KuGouMusicApi/module/user_detail.js.</remarks>
    public async Task<UserDetailResult> GetUserDetailAsync(CancellationToken cancellationToken = default)
    {
        KuGouSessionSnapshot snapshot = _session.GetSnapshot();
        if (snapshot.UserId <= 0 || string.IsNullOrWhiteSpace(snapshot.Token))
        {
            throw new InvalidOperationException("Cannot fetch user details without an authenticated session.");
        }

        long clientTimeSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string pkPlain = JsonSerializer.Serialize(
            new { token = snapshot.Token, clienttime = clientTimeSec },
            KuGouJsonOptions.Request);
        string pk = KuGouCrypto.RsaRawEncryptHex(pkPlain, _optionsAccessor.Platform).ToUpperInvariant();

        var query = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["plat"] = "1",
        };

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["x-router"] = "usercenter.kugou.com",
        };

        var body = new
        {
            visit_time = clientTimeSec,
            usertype = 1,
            p = pk,
            userid = snapshot.UserId,
        };

        var request = new KuGouRequest(
            Method: HttpMethod.Post,
            Path: "/v3/get_my_info",
            QueryParameters: query,
            Body: body,
            Headers: headers,
            EncryptType: KuGouEncryptType.Android);

        KuGouApiResponse<UserDetailResult> response = await _executor
            .SendAsync<UserDetailResult>(request, cancellationToken)
            .ConfigureAwait(false);

        return response.Data
            ?? throw new KuGouApiException("User detail endpoint returned empty data.");
    }

    private sealed class KuGouClientOptionsAccessor(Configuration.KuGouClientOptions options)
    {
        public Configuration.KuGouPlatform Platform => options.Platform;
    }
}
