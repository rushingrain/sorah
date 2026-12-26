using KuGouMusic.Sdk.Models.User;

namespace KuGouMusic.Sdk.Services;

/// <summary>
/// User account operations for KuGou Music.
/// </summary>
public interface IUserService
{
    /// <summary>
    /// Gets the authenticated user's profile details.
    /// Ported from KuGouMusicApi/module/user_detail.js.
    /// </summary>
    Task<UserDetailResult> GetUserDetailAsync(CancellationToken cancellationToken = default);
}
