using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace Sorah.Views.Controls;

public partial class SongCardView : UserControl
{
    public static readonly StyledProperty<bool> EnablePlayInteractionProperty =
        AvaloniaProperty.Register<SongCardView, bool>(nameof(EnablePlayInteraction), defaultValue: true);

    public static readonly StyledProperty<ICommand?> PlayCommandProperty =
        AvaloniaProperty.Register<SongCardView, ICommand?>(nameof(PlayCommand));

    public static readonly StyledProperty<bool> IsPlayerPlayingProperty =
        AvaloniaProperty.Register<SongCardView, bool>(nameof(IsPlayerPlaying));

    public SongCardView()
    {
        InitializeComponent();
    }

    public bool EnablePlayInteraction
    {
        get => GetValue(EnablePlayInteractionProperty);
        set => SetValue(EnablePlayInteractionProperty, value);
    }

    public ICommand? PlayCommand
    {
        get => GetValue(PlayCommandProperty);
        set => SetValue(PlayCommandProperty, value);
    }

    public bool IsPlayerPlaying
    {
        get => GetValue(IsPlayerPlayingProperty);
        set => SetValue(IsPlayerPlayingProperty, value);
    }
}
