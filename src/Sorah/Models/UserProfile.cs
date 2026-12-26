namespace Sorah.Models;

/// <summary>
/// Authenticated user's display profile.
/// </summary>
public sealed record UserProfile(
    long UserId,
    string Nickname,
    string? AvatarUrl);
