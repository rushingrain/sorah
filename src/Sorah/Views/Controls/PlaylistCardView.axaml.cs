using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace Sorah.Views.Controls;

public partial class PlaylistCardView : UserControl
{
    public static readonly StyledProperty<double> CoverSizeProperty =
        AvaloniaProperty.Register<PlaylistCardView, double>(nameof(CoverSize), defaultValue: 116.0);

    public static readonly StyledProperty<ICommand?> ClickCommandProperty =
        AvaloniaProperty.Register<PlaylistCardView, ICommand?>(nameof(ClickCommand));

    public static readonly StyledProperty<bool> EnableClickProperty =
        AvaloniaProperty.Register<PlaylistCardView, bool>(nameof(EnableClick), defaultValue: true);

    public PlaylistCardView()
    {
        InitializeComponent();
    }

    public double CoverSize
    {
        get => GetValue(CoverSizeProperty);
        set => SetValue(CoverSizeProperty, value);
    }

    public ICommand? ClickCommand
    {
        get => GetValue(ClickCommandProperty);
        set => SetValue(ClickCommandProperty, value);
    }

    public bool EnableClick
    {
        get => GetValue(EnableClickProperty);
        set => SetValue(EnableClickProperty, value);
    }
}
