using Avalonia.Controls;
using Sorah.ViewModels;

namespace Sorah.Views.Pages;

public partial class SearchPageView : UserControl
{
    public SearchPageView()
    {
        InitializeComponent();
        SongsRowHost.SizeChanged += (_, _) => UpdateSongsLayout();
        PlaylistsRowHost.SizeChanged += (_, _) => UpdatePlaylistsLayout();
        AlbumsRowHost.SizeChanged += (_, _) => UpdateAlbumsLayout();
        ArtistsRowHost.SizeChanged += (_, _) => UpdateArtistsLayout();
        MvsRowHost.SizeChanged += (_, _) => UpdateMvsLayout();
        DataContextChanged += (_, _) =>
        {
            UpdateSongsLayout();
            UpdatePlaylistsLayout();
            UpdateAlbumsLayout();
            UpdateArtistsLayout();
            UpdateMvsLayout();
        };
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
}
