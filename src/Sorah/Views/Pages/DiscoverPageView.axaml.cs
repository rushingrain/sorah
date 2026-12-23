using Avalonia.Controls;
using Sorah.ViewModels;

namespace Sorah.Views.Pages;

public partial class DiscoverPageView : UserControl
{
    public DiscoverPageView()
    {
        InitializeComponent();
        PlaylistRowHost.SizeChanged += OnPlaylistRowSizeChanged;
        NewSongsRowHost.SizeChanged += OnNewSongsRowSizeChanged;
        HiddenGemsRowHost.SizeChanged += OnHiddenGemsRowSizeChanged;
        DataContextChanged += (_, _) =>
        {
            UpdatePlaylistLayout();
            UpdateNewSongsLayout();
            UpdateHiddenGemsLayout();
        };
    }

    private void OnPlaylistRowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdatePlaylistLayout();
    }

    private void OnNewSongsRowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateNewSongsLayout();
    }

    private void OnHiddenGemsRowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateHiddenGemsLayout();
    }

    private void UpdatePlaylistLayout()
    {
        if (DataContext is MainViewModel vm && PlaylistRowHost.Bounds.Width > 0)
        {
            vm.UpdatePlaylistLayout(PlaylistRowHost.Bounds.Width);
        }
    }

    private void UpdateNewSongsLayout()
    {
        if (DataContext is MainViewModel vm && NewSongsRowHost.Bounds.Width > 0)
        {
            vm.NewSongsSection.UpdateLayout(NewSongsRowHost.Bounds.Width);
        }
    }

    private void UpdateHiddenGemsLayout()
    {
        if (DataContext is MainViewModel vm && HiddenGemsRowHost.Bounds.Width > 0)
        {
            vm.HiddenGemsSection.UpdateLayout(HiddenGemsRowHost.Bounds.Width);
        }
    }
}
