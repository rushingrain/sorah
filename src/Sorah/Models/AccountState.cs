namespace Sorah.Models;

/// <summary>
/// Current authentication state and optional user-facing notice.
/// </summary>
public sealed record AccountState(
    bool IsLoggedIn,
    UserProfile? Profile,
    string? NoticeMessage = null);
