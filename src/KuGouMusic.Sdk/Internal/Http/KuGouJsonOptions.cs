using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KuGouMusic.Sdk.Internal.Http;

internal static class KuGouJsonOptions
{
    public static JsonSerializerOptions Response { get; } = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    /// <summary>
    /// Request serializer uses UnsafeRelaxedJsonEscaping so POST JSON bodies match JS JSON.stringify when signing.
    /// </summary>
    public static JsonSerializerOptions Request { get; } = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
