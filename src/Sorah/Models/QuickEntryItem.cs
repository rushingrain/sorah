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
    NavDestination TargetDestination,
    string IconType)
{
    public bool IsContinueIcon => IconType == "continue";
    public bool IsDailyIcon => IconType == "daily";
    public bool IsFmIcon => IconType == "fm";
    public bool IsBlindBoxIcon => IconType == "blindbox";
    public bool IsAiIcon => IconType == "ai";
}
