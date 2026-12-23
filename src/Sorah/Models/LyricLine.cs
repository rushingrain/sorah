using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Sorah.Models;

/// <summary>
/// Represents a single timestamped lyric line for the immersive lyrics view.
/// </summary>
public partial class LyricLine : ObservableObject
{
    public required TimeSpan Timestamp { get; init; }
    public required string Text { get; init; }

    public string TimeText => $"{(int)Timestamp.TotalMinutes:D2}:{Timestamp.Seconds:D2}";

    [ObservableProperty]
    public partial bool IsCurrent { get; set; }

    [ObservableProperty]
    public partial bool IsScrollFocused { get; set; }
}
