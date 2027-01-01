using Avalonia;
using Avalonia.Controls;

namespace Sorah.Views.Controls;

public partial class SearchMvCardView : UserControl
{
    public static readonly StyledProperty<double> CardWidthProperty =
        AvaloniaProperty.Register<SearchMvCardView, double>(nameof(CardWidth), defaultValue: 178.0);

    public static readonly StyledProperty<double> CardHeightProperty =
        AvaloniaProperty.Register<SearchMvCardView, double>(nameof(CardHeight), defaultValue: 100.0);

    public SearchMvCardView()
    {
        InitializeComponent();
    }

    public double CardWidth
    {
        get => GetValue(CardWidthProperty);
        set => SetValue(CardWidthProperty, value);
    }

    public double CardHeight
    {
        get => GetValue(CardHeightProperty);
        set => SetValue(CardHeightProperty, value);
    }
}
