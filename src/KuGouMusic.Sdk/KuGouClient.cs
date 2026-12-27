using System.Net;
using KuGouMusic.Sdk.Configuration;
using KuGouMusic.Sdk.Internal.Http;
using KuGouMusic.Sdk.Services;
using KuGouMusic.Sdk.Session;

namespace KuGouMusic.Sdk;

/// <summary>
/// Main entry point for interacting with the KuGou Music API.
/// </summary>
public sealed class KuGouClient : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;

    public KuGouClientOptions Options { get; }
    public KuGouSession Session { get; }
    public IAuthService Auth { get; }
    public IUserService User { get; }
    public ISearchService Search { get; }

    public KuGouClient(KuGouClientOptions? options = null, KuGouSession? session = null)
        : this(CreateDefaultHttpClient(), ownsHttpClient: true, options, session)
    {
    }

    public KuGouClient(
        HttpClient httpClient,
        KuGouClientOptions? options = null,
        KuGouSession? session = null)
        : this(httpClient, ownsHttpClient: false, options, session)
    {
    }

    private KuGouClient(
        HttpClient httpClient,
        bool ownsHttpClient,
        KuGouClientOptions? options,
        KuGouSession? session)
    {
        ArgumentNullException.ThrowIfNull(httpClient);

        _httpClient = httpClient;
        _ownsHttpClient = ownsHttpClient;
        Options = options ?? new KuGouClientOptions();
        Session = session ?? KuGouSession.CreateDefault();

        var executor = new KuGouRequestExecutor(_httpClient, Options, Session);
        Auth = new AuthService(executor, Options, Session);
        User = new UserService(executor, Options, Session);
        Search = new SearchService(executor, Options);
    }

    private static HttpClient CreateDefaultHttpClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            UseCookies = false,
        };

        return new HttpClient(handler, disposeHandler: true);
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }
}
