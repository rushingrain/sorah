using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KuGouMusic.Sdk.Exceptions;
using Sorah.Models;
using Sorah.Services;

namespace Sorah.ViewModels;

/// <summary>
/// ViewModel for the search results page, managing category tabs, loading/error states,
/// spotlight cards, and responsive result sections.
/// </summary>
public sealed partial class SearchPageViewModel : ViewModelBase, IDisposable
{
    private readonly IMusicSearchService? _searchService;
    private readonly LoginDialogViewModel? _loginDialog;
    private CancellationTokenSource? _searchCts;
    private int _requestVersion;

    public SearchPageViewModel()
    {
        Tabs =
        [
            new SearchTabItem { Kind = SearchTabKind.Complex, Label = "综合", IsSelected = true },
            new SearchTabItem { Kind = SearchTabKind.Song, Label = "单曲" },
            new SearchTabItem { Kind = SearchTabKind.Playlist, Label = "歌单" },
            new SearchTabItem { Kind = SearchTabKind.Album, Label = "专辑" },
            new SearchTabItem { Kind = SearchTabKind.Artist, Label = "歌手" },
            new SearchTabItem { Kind = SearchTabKind.Mv, Label = "MV" },
            new SearchTabItem { Kind = SearchTabKind.Lyric, Label = "歌词" },
        ];
    }

    public SearchPageViewModel(IMusicSearchService searchService, LoginDialogViewModel loginDialog)
        : this()
    {
        _searchService = searchService;
        _loginDialog = loginDialog;
    }

    public ObservableCollection<SearchTabItem> Tabs { get; }

    public TrackGridSectionViewModel SongsSection { get; } = new(rows: 3);

    public CardRowSectionViewModel<PlaylistSummary> PlaylistsSection { get; } = new(
        targetWidth: 112.0,
        minWidth: 104.0,
        maxWidth: 156.0,
        gap: 14.0,
        aspectRatio: 1.0,
        minPageSize: 5,
        maxPageSize: 10,
        baseColumns: 6);

    public CardRowSectionViewModel<SearchAlbumItem> AlbumsSection { get; } = new(
        targetWidth: 112.0,
        minWidth: 104.0,
        maxWidth: 156.0,
        gap: 14.0,
        aspectRatio: 1.0,
        minPageSize: 5,
        maxPageSize: 10,
        baseColumns: 6);

    public CardRowSectionViewModel<SearchArtistItem> ArtistsSection { get; } = new(
        targetWidth: 112.0,
        minWidth: 104.0,
        maxWidth: 156.0,
        gap: 14.0,
        aspectRatio: 1.0,
        minPageSize: 5,
        maxPageSize: 10,
        baseColumns: 6);

    public CardRowSectionViewModel<SearchMvItem> MvsSection { get; } = new(
        targetWidth: 178.0,
        minWidth: 168.0,
        maxWidth: 264.0,
        gap: 14.0,
        aspectRatio: 16.0 / 9.0,
        minPageSize: 3,
        maxPageSize: 6,
        baseColumns: 4);

    [ObservableProperty]
    public partial string QueryKeyword { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsComplexTab))]
    [NotifyPropertyChangedFor(nameof(SelectedTabLabel))]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(ShowTabPlaceholder))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial SearchTabKind SelectedTab { get; set; } = SearchTabKind.Complex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(ShowTabPlaceholder))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(ShowTabPlaceholder))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    public partial bool NeedsLogin { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial bool HasSearched { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTopArtist))]
    [NotifyPropertyChangedFor(nameof(HasTopSpotlight))]
    [NotifyPropertyChangedFor(nameof(TopAlbumColumn))]
    [NotifyPropertyChangedFor(nameof(HasAnyComplexResult))]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial SearchArtistItem? TopArtist { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTopAlbum))]
    [NotifyPropertyChangedFor(nameof(HasTopSpotlight))]
    [NotifyPropertyChangedFor(nameof(HasAnyComplexResult))]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial SearchAlbumItem? TopAlbum { get; set; }

    public bool IsComplexTab => SelectedTab == SearchTabKind.Complex;

    public string SelectedTabLabel => Tabs.FirstOrDefault(t => t.Kind == SelectedTab)?.Label ?? "综合";

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasTopArtist => TopArtist is not null;
    public bool HasTopAlbum => TopAlbum is not null;
    public bool HasTopSpotlight => HasTopArtist || HasTopAlbum;
    public int TopAlbumColumn => HasTopArtist ? 2 : 0;

    public bool HasSongs => SongsSection.Items.Count > 0;
    public bool HasPlaylists => PlaylistsSection.HasItems;
    public bool HasAlbums => AlbumsSection.HasItems;
    public bool HasArtists => ArtistsSection.HasItems;
    public bool HasMvs => MvsSection.HasItems;
    public bool HasAnyComplexResult => HasTopSpotlight || HasSongs || HasPlaylists || HasAlbums || HasArtists || HasMvs;

    public bool ShowComplexResults => !IsLoading && !HasError && IsComplexTab && HasAnyComplexResult;
    public bool ShowTabPlaceholder => !IsLoading && !HasError && !IsComplexTab;
    public bool IsEmpty => HasSearched && !IsLoading && !HasError && IsComplexTab && !HasAnyComplexResult;

    public async Task SearchAsync(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return;
        }

        string trimmedKeyword = keyword.Trim();

        _searchCts?.Cancel();
        _searchCts?.Dispose();
        var cts = new CancellationTokenSource();
        CancellationToken token = cts.Token;
        _searchCts = cts;
        int version = ++_requestVersion;

        QueryKeyword = trimmedKeyword;
        SelectTab(SearchTabKind.Complex);
        ErrorMessage = null;
        NeedsLogin = false;
        HasSearched = false;
        ClearResults();
        IsLoading = true;

        if (_searchService is null)
        {
            IsLoading = false;
            return;
        }

        try
        {
            ComplexSearchSnapshot snapshot = await _searchService.SearchComplexAsync(
                trimmedKeyword,
                page: 1,
                pageSize: 30,
                cancellationToken: token);

            if (version != _requestVersion || token.IsCancellationRequested)
            {
                return;
            }

            ApplySnapshot(snapshot);
            HasSearched = true;
        }
        catch (OperationCanceledException) when (version != _requestVersion || token.IsCancellationRequested)
        {
        }
        catch (OperationCanceledException)
        {
            ErrorMessage = "搜索请求超时，请稍后重试";
        }
        catch (KuGouApiException ex)
        {
            if (version != _requestVersion || token.IsCancellationRequested)
            {
                return;
            }

            if (ex.ErrorCode == 152)
            {
                NeedsLogin = true;
                ErrorMessage = "搜索接口需要登录后访问，请先登录账号再试";
            }
            else
            {
                ErrorMessage = $"搜索失败：{ex.Message}";
            }
        }
        catch (Exception ex)
        {
            if (version != _requestVersion || token.IsCancellationRequested)
            {
                return;
            }

            ErrorMessage = $"搜索请求异常：{ex.Message}";
        }
        finally
        {
            if (version == _requestVersion)
            {
                IsLoading = false;
            }
        }
    }

    [RelayCommand]
    private void SelectTab(SearchTabKind tab)
    {
        SelectedTab = tab;
        foreach (SearchTabItem item in Tabs)
        {
            item.IsSelected = item.Kind == tab;
        }
    }

    [RelayCommand]
    private void SelectComplexTab()
    {
        SelectTab(SearchTabKind.Complex);
    }

    [RelayCommand]
    private Task RetryAsync()
    {
        return string.IsNullOrWhiteSpace(QueryKeyword)
            ? Task.CompletedTask
            : SearchAsync(QueryKeyword);
    }

    [RelayCommand]
    private Task OpenLoginAsync()
    {
        return _loginDialog is not null ? _loginDialog.OpenAsync() : Task.CompletedTask;
    }

    public void Dispose()
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = null;
        GC.SuppressFinalize(this);
    }

    private void ClearResults()
    {
        TopArtist = null;
        TopAlbum = null;
        SongsSection.SetItems([]);
        PlaylistsSection.SetItems([]);
        AlbumsSection.SetItems([]);
        ArtistsSection.SetItems([]);
        MvsSection.SetItems([]);
        NotifySectionFlags();
    }

    private void ApplySnapshot(ComplexSearchSnapshot snapshot)
    {
        TopArtist = snapshot.TopArtist;
        TopAlbum = snapshot.TopAlbum;
        SongsSection.SetItems(snapshot.Songs);
        PlaylistsSection.SetItems(snapshot.Playlists);
        AlbumsSection.SetItems(snapshot.Albums);
        ArtistsSection.SetItems(snapshot.Artists);
        MvsSection.SetItems(snapshot.Mvs);
        NotifySectionFlags();
    }

    private void NotifySectionFlags()
    {
        OnPropertyChanged(nameof(HasSongs));
        OnPropertyChanged(nameof(HasPlaylists));
        OnPropertyChanged(nameof(HasAlbums));
        OnPropertyChanged(nameof(HasArtists));
        OnPropertyChanged(nameof(HasMvs));
        OnPropertyChanged(nameof(HasAnyComplexResult));
        OnPropertyChanged(nameof(ShowComplexResults));
        OnPropertyChanged(nameof(IsEmpty));
    }
}
