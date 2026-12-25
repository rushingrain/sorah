using System.Net;

namespace KuGouMusic.Sdk.Exceptions;

/// <summary>
/// Represents an error returned by the KuGou Music API or HTTP transport layer.
/// </summary>
public sealed class KuGouApiException : Exception
{
    public HttpStatusCode? HttpStatusCode { get; }
    public int? ApiStatus { get; }
    public int? ErrorCode { get; }
    public string? RawBody { get; }

    public KuGouApiException(
        string message,
        HttpStatusCode? httpStatusCode = null,
        int? apiStatus = null,
        int? errorCode = null,
        string? rawBody = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        HttpStatusCode = httpStatusCode;
        ApiStatus = apiStatus;
        ErrorCode = errorCode;
        RawBody = rawBody;
    }
}
