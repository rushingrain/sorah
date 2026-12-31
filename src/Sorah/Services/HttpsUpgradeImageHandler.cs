using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Sorah.Services;

/// <summary>
/// Upgrades plain HTTP requests for verified KuGou image CDN hosts to HTTPS.
/// </summary>
public sealed class HttpsUpgradeImageHandler : DelegatingHandler
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "imge.kugou.com",
        "singerimg.kugou.com",
        "p3fx.kgimg.com",
        "c1.kgimg.com",
    };

    public HttpsUpgradeImageHandler()
    {
    }

    public HttpsUpgradeImageHandler(HttpMessageHandler innerHandler)
        : base(innerHandler)
    {
    }

    internal static Uri? TryUpgradeUri(Uri? uri)
    {
        if (uri is null
            || !uri.IsAbsoluteUri
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            || !uri.IsDefaultPort
            || !AllowedHosts.Contains(uri.Host))
        {
            return null;
        }

        return new UriBuilder(uri)
        {
            Scheme = Uri.UriSchemeHttps,
            Port = -1,
        }.Uri;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Uri? upgradedUri = TryUpgradeUri(request.RequestUri);
        if (upgradedUri is not null)
        {
            request.RequestUri = upgradedUri;
        }

        return base.SendAsync(request, cancellationToken);
    }
}
