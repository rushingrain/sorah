using System.Text.Json.Serialization;

namespace KuGouMusic.Sdk.Models.User;

/// <summary>
/// Authenticated user profile details.
/// Ported from KuGouMusicApi/module/user_detail.js.
/// </summary>
public sealed class UserDetailResult
{
    [JsonPropertyName("userid")]
    public long UserId { get; init; }

    [JsonPropertyName("nickname")]
    public string? Nickname { get; init; }

    [JsonPropertyName("pic")]
    public string? AvatarUrl { get; init; }

    [JsonPropertyName("gender")]
    public int Gender { get; init; }

    [JsonPropertyName("descri")]
    public string? Signature { get; init; }

    [JsonPropertyName("follows")]
    public int FollowsCount { get; init; }

    [JsonPropertyName("fans")]
    public int FansCount { get; init; }

    [JsonPropertyName("friends")]
    public int FriendsCount { get; init; }
}
