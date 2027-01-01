using Avalonia;
using Avalonia.Controls;

namespace Sorah.Views.Controls;

public partial class SearchArtistCardView : UserControl
{
    public static readonly StyledProperty<double> CardWidthProperty =
        AvaloniaProperty.Register<SearchArtistCardView, double>(nameof(CardWidth), defaultValue: 112.0);

    public SearchArtistCardView()
    {
        InitializeComponent();
    }

    public double CardWidth
    {
        get => GetValue(CardWidthProperty);
        set => SetValue(CardWidthProperty, value);
    }
}
