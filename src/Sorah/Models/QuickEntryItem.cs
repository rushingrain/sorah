namespace Sorah.Models;

/// <summary>
/// Quick-entry feature card on the Discover (推荐) home page.
/// </summary>
public sealed record QuickEntryItem(
    string Id,
    string Title,
    string Subtitle,
    string BadgeText,
    string AccentHex,
    NavDestination TargetDestination);
