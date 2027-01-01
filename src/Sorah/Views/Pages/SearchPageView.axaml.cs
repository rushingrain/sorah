using System;
using Avalonia;
using Avalonia.Controls;
using Sorah.ViewModels;

namespace Sorah.Views.Pages;

public partial class SearchPageView : UserControl
{
    private const double InfiniteScrollThreshold = 240.0;

    private SearchPageViewModel? _subscribedViewModel;

    public SearchPageView()
    {
        InitializeComponent();
        SongsRowHost.SizeChanged += (_, _) => UpdateSongsLayout();
        PlaylistsRowHost.SizeChanged += (_, _) => UpdatePlaylistsLayout();
        AlbumsRowHost.SizeChanged += (_, _) => UpdateAlbumsLayout();
        ArtistsRowHost.SizeChanged += (_, _) => UpdateArtistsLayout();
        MvsRowHost.SizeChanged += (_, _) => UpdateMvsLayout();
        ContentScrollViewer.SizeChanged += (_, _) => UpdateCategoryGridLayout();
        ContentScrollViewer.ScrollChanged += OnContentScrollChanged;
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.ResetScrollRequested -= OnResetScrollRequested;
            _subscribedViewModel = null;
        }

        if (DataContext is SearchPageViewModel vm)
        {
            vm.ResetScrollRequested += OnResetScrollRequested;
            _subscribedViewModel = vm;
        }

        UpdateSongsLayout();
        UpdatePlaylistsLayout();
        UpdateAlbumsLayout();
        UpdateArtistsLayout();
        UpdateMvsLayout();
        UpdateCategoryGridLayout();
    }

    private void OnResetScrollRequested(object? sender, EventArgs e)
    {
        ContentScrollViewer.Offset = new Vector(0, 0);
    }

    private void OnContentScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (DataContext is not SearchPageViewModel vm || !vm.CanLoadMoreActiveTab)
        {
            return;
        }

        double extentHeight = ContentScrollViewer.Extent.Height;
        double viewportHeight = ContentScrollViewer.Viewport.Height;
        double offsetY = ContentScrollViewer.Offset.Y;

        if (extentHeight > 0
            && viewportHeight > 0
            && extentHeight - (offsetY + viewportHeight) <= InfiniteScrollThreshold
            && vm.LoadMoreActiveTabCommand.CanExecute(null))
        {
            vm.LoadMoreActiveTabCommand.Execute(null);
        }
    }

    private void UpdateSongsLayout()
    {
        if (DataContext is SearchPageViewModel vm && SongsRowHost.Bounds.Width > 0)
        {
            vm.SongsSection.UpdateLayout(SongsRowHost.Bounds.Width);
        }
    }

    private void UpdatePlaylistsLayout()
    {
        if (DataContext is SearchPageViewModel vm && PlaylistsRowHost.Bounds.Width > 0)
        {
            vm.PlaylistsSection.UpdateLayout(PlaylistsRowHost.Bounds.Width);
        }
    }

    private void UpdateAlbumsLayout()
    {
        if (DataContext is SearchPageViewModel vm && AlbumsRowHost.Bounds.Width > 0)
        {
            vm.AlbumsSection.UpdateLayout(AlbumsRowHost.Bounds.Width);
        }
    }

    private void UpdateArtistsLayout()
    {
        if (DataContext is SearchPageViewModel vm && ArtistsRowHost.Bounds.Width > 0)
        {
            vm.ArtistsSection.UpdateLayout(ArtistsRowHost.Bounds.Width);
        }
    }

    private void UpdateMvsLayout()
    {
        if (DataContext is SearchPageViewModel vm && MvsRowHost.Bounds.Width > 0)
        {
            vm.MvsSection.UpdateLayout(MvsRowHost.Bounds.Width);
        }
    }

    private void UpdateCategoryGridLayout()
    {
        if (DataContext is SearchPageViewModel vm && ContentScrollViewer.Bounds.Width > 100)
        {
            vm.UpdateCategoryGridLayout(ContentScrollViewer.Bounds.Width - 76.0);
        }
    }
}
