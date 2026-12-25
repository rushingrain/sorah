using System.Text.Json.Serialization;

namespace KuGouMusic.Sdk.Models;

/// <summary>
/// Standard response envelope returned by KuGou Music API endpoints.
/// </summary>
public sealed class KuGouApiResponse<T>
{
    [JsonPropertyName("status")]
    public int Status { get; init; }

    [JsonPropertyName("error_code")]
    public int ErrorCode { get; init; }

    [JsonPropertyName("errcode")]
    public int ErrCode { get; init; }

    [JsonPropertyName("error_msg")]
    public string? ErrorMessage { get; init; }

    [JsonPropertyName("errmsg")]
    public string? ErrMsg { get; init; }

    [JsonPropertyName("data")]
    public T? Data { get; init; }

    [JsonIgnore]
    public int EffectiveErrorCode => ErrorCode != 0 ? ErrorCode : ErrCode;

    [JsonIgnore]
    public string? EffectiveErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage) ? ErrorMessage : ErrMsg;

    [JsonIgnore]
    public bool IsSuccess => Status != 0 && EffectiveErrorCode == 0;
}
