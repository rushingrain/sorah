using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KuGouMusic.Sdk.Exceptions;
using Sorah.Models;
using Sorah.Services;

namespace Sorah.ViewModels;

/// <summary>
/// ViewModel for the search results page, managing complex + 6 category search tabs,
/// per-keyword tab caching, infinite scroll pagination (50-item cap per tab), and responsive grids.
/// </summary>
public sealed partial class SearchPageViewModel : ViewModelBase, IDisposable
{
    private const double GridGap = 14.0;
    private const double CategoryGridGap = 22.0;
    private const int SongPageSize = 30;
    private const int PlaylistPageSize = 30;
    private const int AlbumPageSize = 20;
    private const int ArtistPageSize = 30;
    private const int MvPageSize = 30;
    private const int LyricPageSize = 30;

    private readonly IMusicSearchService? _searchService;
    private readonly LoginDialogViewModel? _loginDialog;
    private readonly Dictionary<SearchTabKind, ISearchCategoryTabState> _tabStates;
    private readonly Dictionary<SearchTabKind, CancellationTokenSource> _activeRequests = [];
    private CancellationTokenSource? _complexSearchCts;
    private double _lastCategoryGridWidth;
    private int _searchEpoch;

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

        _tabStates = new Dictionary<SearchTabKind, ISearchCategoryTabState>
        {
            [SearchTabKind.Song] = SongTab,
            [SearchTabKind.Playlist] = PlaylistTab,
            [SearchTabKind.Album] = AlbumTab,
            [SearchTabKind.Artist] = ArtistTab,
            [SearchTabKind.Mv] = MvTab,
            [SearchTabKind.Lyric] = LyricTab,
        };

        foreach ((SearchTabKind kind, ISearchCategoryTabState state) in _tabStates)
        {
            state.PropertyChanged += (_, e) => OnCategoryTabStatePropertyChanged(kind, e);
        }
    }

    public SearchPageViewModel(IMusicSearchService searchService, LoginDialogViewModel loginDialog)
        : this()
    {
        _searchService = searchService;
        _loginDialog = loginDialog;
    }

    public event EventHandler? ResetScrollRequested;

    public ObservableCollection<SearchTabItem> Tabs { get; }

    public TrackGridSectionViewModel SongsSection { get; } = new(rows: 3);

    public CardRowSectionViewModel<PlaylistSummary> PlaylistsSection { get; } = new(
        targetWidth: 112.0,
        minWidth: 104.0,
        maxWidth: 156.0,
        gap: GridGap,
        aspectRatio: 1.0,
        minPageSize: 5,
        maxPageSize: 10,
        baseColumns: 6);

    public CardRowSectionViewModel<SearchAlbumItem> AlbumsSection { get; } = new(
        targetWidth: 112.0,
        minWidth: 104.0,
        maxWidth: 156.0,
        gap: GridGap,
        aspectRatio: 1.0,
        minPageSize: 5,
        maxPageSize: 10,
        baseColumns: 6);

    public CardRowSectionViewModel<SearchArtistItem> ArtistsSection { get; } = new(
        targetWidth: 112.0,
        minWidth: 104.0,
        maxWidth: 156.0,
        gap: GridGap,
        aspectRatio: 1.0,
        minPageSize: 5,
        maxPageSize: 10,
        baseColumns: 6);

    public CardRowSectionViewModel<SearchMvItem> MvsSection { get; } = new(
        targetWidth: 178.0,
        minWidth: 168.0,
        maxWidth: 264.0,
        gap: GridGap,
        aspectRatio: 16.0 / 9.0,
        minPageSize: 3,
        maxPageSize: 6,
        baseColumns: 4);

    public SearchCategoryTabState<TrackItem> SongTab { get; } = new();
    public SearchCategoryTabState<SearchPlaylistRowItem> PlaylistTab { get; } = new();
    public SearchCategoryTabState<SearchAlbumItem> AlbumTab { get; } = new();
    public SearchCategoryTabState<SearchArtistItem> ArtistTab { get; } = new();
    public SearchCategoryTabState<SearchMvItem> MvTab { get; } = new();
    public SearchCategoryTabState<SearchLyricRowItem> LyricTab { get; } = new();

    [ObservableProperty]
    public partial double ArtistGridCardWidth { get; set; } = 112.0;

    [ObservableProperty]
    public partial double MvGridCardWidth { get; set; } = 178.0;

    [ObservableProperty]
    public partial double MvGridCardHeight { get; set; } = 100.0;

    [ObservableProperty]
    public partial string QueryKeyword { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveComplexSongs))]
    [NotifyPropertyChangedFor(nameof(ActiveComplexPlaylists))]
    [NotifyPropertyChangedFor(nameof(ActiveComplexAlbums))]
    [NotifyPropertyChangedFor(nameof(ActiveComplexArtists))]
    [NotifyPropertyChangedFor(nameof(ActiveComplexMvs))]
    [NotifyPropertyChangedFor(nameof(ActiveSongItems))]
    [NotifyPropertyChangedFor(nameof(ActivePlaylistItems))]
    [NotifyPropertyChangedFor(nameof(ActiveAlbumItems))]
    [NotifyPropertyChangedFor(nameof(ActiveArtistItems))]
    [NotifyPropertyChangedFor(nameof(ActiveMvItems))]
    [NotifyPropertyChangedFor(nameof(ActiveLyricItems))]
    public partial bool IsPageActive { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsComplexTab))]
    [NotifyPropertyChangedFor(nameof(IsSongTab))]
    [NotifyPropertyChangedFor(nameof(IsPlaylistTab))]
    [NotifyPropertyChangedFor(nameof(IsAlbumTab))]
    [NotifyPropertyChangedFor(nameof(IsArtistTab))]
    [NotifyPropertyChangedFor(nameof(IsMvTab))]
    [NotifyPropertyChangedFor(nameof(IsLyricTab))]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(ShowSongTableHeader))]
    [NotifyPropertyChangedFor(nameof(ShowPlaylistTableHeader))]
    [NotifyPropertyChangedFor(nameof(ShowAlbumTableHeader))]
    [NotifyPropertyChangedFor(nameof(ActiveComplexSongs))]
    [NotifyPropertyChangedFor(nameof(ActiveComplexPlaylists))]
    [NotifyPropertyChangedFor(nameof(ActiveComplexAlbums))]
    [NotifyPropertyChangedFor(nameof(ActiveComplexArtists))]
    [NotifyPropertyChangedFor(nameof(ActiveComplexMvs))]
    [NotifyPropertyChangedFor(nameof(ActiveSongItems))]
    [NotifyPropertyChangedFor(nameof(ActivePlaylistItems))]
    [NotifyPropertyChangedFor(nameof(ActiveAlbumItems))]
    [NotifyPropertyChangedFor(nameof(ActiveArtistItems))]
    [NotifyPropertyChangedFor(nameof(ActiveMvItems))]
    [NotifyPropertyChangedFor(nameof(ActiveLyricItems))]
    [NotifyPropertyChangedFor(nameof(ActiveIsLoading))]
    [NotifyPropertyChangedFor(nameof(ActiveHasError))]
    [NotifyPropertyChangedFor(nameof(ActiveErrorMessage))]
    [NotifyPropertyChangedFor(nameof(ActiveNeedsLogin))]
    [NotifyPropertyChangedFor(nameof(ActiveIsEmpty))]
    [NotifyPropertyChangedFor(nameof(ActiveIsLoadingMore))]
    [NotifyPropertyChangedFor(nameof(ActiveHasLoadMoreError))]
    [NotifyPropertyChangedFor(nameof(ActiveLoadMoreErrorMessage))]
    [NotifyPropertyChangedFor(nameof(ActiveShowEndFooter))]
    [NotifyPropertyChangedFor(nameof(ActiveEndFooterText))]
    [NotifyPropertyChangedFor(nameof(CanLoadMoreActiveTab))]
    public partial SearchTabKind SelectedTab { get; set; } = SearchTabKind.Complex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(ActiveIsLoading))]
    [NotifyPropertyChangedFor(nameof(ActiveIsEmpty))]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(ActiveHasError))]
    [NotifyPropertyChangedFor(nameof(ActiveErrorMessage))]
    [NotifyPropertyChangedFor(nameof(ActiveIsEmpty))]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveNeedsLogin))]
    public partial bool NeedsLogin { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(ActiveIsEmpty))]
    public partial bool HasSearched { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTopArtist))]
    [NotifyPropertyChangedFor(nameof(HasTopSpotlight))]
    [NotifyPropertyChangedFor(nameof(TopAlbumColumn))]
    [NotifyPropertyChangedFor(nameof(HasAnyComplexResult))]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(ActiveIsEmpty))]
    public partial SearchArtistItem? TopArtist { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTopAlbum))]
    [NotifyPropertyChangedFor(nameof(HasTopSpotlight))]
    [NotifyPropertyChangedFor(nameof(HasAnyComplexResult))]
    [NotifyPropertyChangedFor(nameof(ShowComplexResults))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(ActiveIsEmpty))]
    public partial SearchAlbumItem? TopAlbum { get; set; }

    public bool IsComplexTab => SelectedTab == SearchTabKind.Complex;
    public bool IsSongTab => SelectedTab == SearchTabKind.Song;
    public bool IsPlaylistTab => SelectedTab == SearchTabKind.Playlist;
    public bool IsAlbumTab => SelectedTab == SearchTabKind.Album;
    public bool IsArtistTab => SelectedTab == SearchTabKind.Artist;
    public bool IsMvTab => SelectedTab == SearchTabKind.Mv;
    public bool IsLyricTab => SelectedTab == SearchTabKind.Lyric;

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
    public bool IsEmpty => HasSearched && !IsLoading && !HasError && IsComplexTab && !HasAnyComplexResult;

    public bool ShowSongTableHeader => (IsSongTab && SongTab.ShowContent) || (IsLyricTab && LyricTab.ShowContent);
    public bool ShowPlaylistTableHeader => IsPlaylistTab && PlaylistTab.ShowContent;
    public bool ShowAlbumTableHeader => IsAlbumTab && AlbumTab.ShowContent;

    public ObservableCollection<TrackItem>? ActiveComplexSongs => IsPageActive && IsComplexTab ? SongsSection.VisibleItems : null;
    public ObservableCollection<PlaylistSummary>? ActiveComplexPlaylists => IsPageActive && IsComplexTab ? PlaylistsSection.VisibleItems : null;
    public ObservableCollection<SearchAlbumItem>? ActiveComplexAlbums => IsPageActive && IsComplexTab ? AlbumsSection.VisibleItems : null;
    public ObservableCollection<SearchArtistItem>? ActiveComplexArtists => IsPageActive && IsComplexTab ? ArtistsSection.VisibleItems : null;
    public ObservableCollection<SearchMvItem>? ActiveComplexMvs => IsPageActive && IsComplexTab ? MvsSection.VisibleItems : null;

    public ObservableCollection<TrackItem>? ActiveSongItems => IsPageActive && IsSongTab ? SongTab.Items : null;
    public ObservableCollection<SearchPlaylistRowItem>? ActivePlaylistItems => IsPageActive && IsPlaylistTab ? PlaylistTab.Items : null;
    public ObservableCollection<SearchAlbumItem>? ActiveAlbumItems => IsPageActive && IsAlbumTab ? AlbumTab.Items : null;
    public ObservableCollection<SearchArtistItem>? ActiveArtistItems => IsPageActive && IsArtistTab ? ArtistTab.Items : null;
    public ObservableCollection<SearchMvItem>? ActiveMvItems => IsPageActive && IsMvTab ? MvTab.Items : null;
    public ObservableCollection<SearchLyricRowItem>? ActiveLyricItems => IsPageActive && IsLyricTab ? LyricTab.Items : null;

    public bool ActiveIsLoading => IsComplexTab ? IsLoading : GetTabState(SelectedTab).IsLoading;
    public bool ActiveHasError => IsComplexTab ? HasError : GetTabState(SelectedTab).HasError;
    public string? ActiveErrorMessage => IsComplexTab ? ErrorMessage : GetTabState(SelectedTab).ErrorMessage;
    public bool ActiveNeedsLogin => IsComplexTab ? NeedsLogin : GetTabState(SelectedTab).NeedsLogin;
    public bool ActiveIsEmpty => IsComplexTab ? IsEmpty : GetTabState(SelectedTab).IsEmpty;
    public bool ActiveIsLoadingMore => !IsComplexTab && GetTabState(SelectedTab).IsLoadingMore;
    public bool ActiveHasLoadMoreError => !IsComplexTab && GetTabState(SelectedTab).HasLoadMoreError;
    public string? ActiveLoadMoreErrorMessage => IsComplexTab ? null : GetTabState(SelectedTab).LoadMoreErrorMessage;
    public bool ActiveShowEndFooter => !IsComplexTab && GetTabState(SelectedTab).ShowEndFooter;
    public string ActiveEndFooterText => IsComplexTab ? string.Empty : GetTabState(SelectedTab).EndFooterText;
    public bool CanLoadMoreActiveTab => !IsComplexTab && GetTabState(SelectedTab).CanLoadMore;

    public async Task SearchAsync(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return;
        }

        string trimmedKeyword = keyword.Trim();

        CancelAllRequests();
        int epoch = ++_searchEpoch;

        var cts = new CancellationTokenSource();
        CancellationToken token = cts.Token;
        _complexSearchCts = cts;

        QueryKeyword = trimmedKeyword;
        ApplyTabSelection(SearchTabKind.Complex);
        ErrorMessage = null;
        NeedsLogin = false;
        HasSearched = false;
        ClearAllResults();
        ResetScrollRequested?.Invoke(this, EventArgs.Empty);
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

            if (epoch != _searchEpoch || token.IsCancellationRequested)
            {
                return;
            }

            ApplySnapshot(snapshot);
            HasSearched = true;
        }
        catch (OperationCanceledException) when (epoch != _searchEpoch || token.IsCancellationRequested)
        {
        }
        catch (OperationCanceledException)
        {
            ErrorMessage = "搜索请求超时，请稍后重试";
        }
        catch (KuGouApiException ex)
        {
            if (epoch != _searchEpoch || token.IsCancellationRequested)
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
            if (epoch != _searchEpoch || token.IsCancellationRequested)
            {
                return;
            }

            ErrorMessage = $"搜索请求异常：{ex.Message}";
        }
        finally
        {
            if (epoch == _searchEpoch && ReferenceEquals(_complexSearchCts, cts))
            {
                IsLoading = false;
            }
        }
    }

    public void UpdateCategoryGridLayout(double availableWidth)
    {
        if (availableWidth <= 100)
        {
            return;
        }

        _lastCategoryGridWidth = availableWidth;

        ArtistGridCardWidth = ComputeResponsiveGridWidth(
            availableWidth,
            targetWidth: 112.0,
            minWidth: 104.0,
            maxWidth: 156.0,
            gap: CategoryGridGap,
            minCols: 5,
            maxCols: 10,
            baseCols: 6,
            itemCount: ArtistTab.ItemCount);

        double mvWidth = ComputeResponsiveGridWidth(
            availableWidth,
            targetWidth: 178.0,
            minWidth: 168.0,
            maxWidth: 264.0,
            gap: CategoryGridGap,
            minCols: 3,
            maxCols: 6,
            baseCols: 4,
            itemCount: MvTab.ItemCount);

        MvGridCardWidth = mvWidth;
        MvGridCardHeight = Math.Floor(mvWidth / (16.0 / 9.0));
    }

    public Task SelectTabAndLoadAsync(SearchTabKind tab)
    {
        ApplyTabSelection(tab);
        ResetScrollRequested?.Invoke(this, EventArgs.Empty);

        if (tab == SearchTabKind.Complex || string.IsNullOrWhiteSpace(QueryKeyword))
        {
            return Task.CompletedTask;
        }

        ISearchCategoryTabState state = GetTabState(tab);
        if (state.IsInitialized || state.IsLoading)
        {
            return Task.CompletedTask;
        }

        return LoadCategoryPageAsync(tab, isLoadMore: false);
    }

    [RelayCommand]
    private void SelectTab(SearchTabKind tab)
    {
        _ = SelectTabAndLoadAsync(tab);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task LoadMoreActiveTabAsync()
    {
        if (IsComplexTab || string.IsNullOrWhiteSpace(QueryKeyword))
        {
            return Task.CompletedTask;
        }

        ISearchCategoryTabState state = GetTabState(SelectedTab);
        if (!state.CanLoadMore)
        {
            return Task.CompletedTask;
        }

        return LoadCategoryPageAsync(SelectedTab, isLoadMore: true);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RetryAsync()
    {
        if (string.IsNullOrWhiteSpace(QueryKeyword))
        {
            return Task.CompletedTask;
        }

        if (IsComplexTab)
        {
            return SearchAsync(QueryKeyword);
        }

        return LoadCategoryPageAsync(SelectedTab, isLoadMore: false);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RetryLoadMoreAsync()
    {
        if (IsComplexTab || string.IsNullOrWhiteSpace(QueryKeyword))
        {
            return Task.CompletedTask;
        }

        ISearchCategoryTabState state = GetTabState(SelectedTab);
        if (!state.IsInitialized || state.IsLoading || state.IsLoadingMore)
        {
            return Task.CompletedTask;
        }

        return LoadCategoryPageAsync(SelectedTab, isLoadMore: true);
    }

    [RelayCommand]
    private Task OpenLoginAsync()
    {
        return _loginDialog is not null ? _loginDialog.OpenAsync() : Task.CompletedTask;
    }

    public void Dispose()
    {
        CancelAllRequests();
        GC.SuppressFinalize(this);
    }

    private async Task LoadCategoryPageAsync(SearchTabKind tab, bool isLoadMore)
    {
        if (_searchService is null || tab == SearchTabKind.Complex || string.IsNullOrWhiteSpace(QueryKeyword))
        {
            return;
        }

        ISearchCategoryTabState state = GetTabState(tab);
        if (isLoadMore)
        {
            if (state.IsLoadingMore || state.IsLoading || !state.HasMore || state.ItemCount >= SearchCategoryTabState<object>.MaxItems)
            {
                return;
            }
        }
        else if (state.IsLoading)
        {
            return;
        }

        CancelCategoryRequest(tab);

        var cts = new CancellationTokenSource();
        CancellationToken token = cts.Token;
        _activeRequests[tab] = cts;
        int epoch = _searchEpoch;
        string keyword = QueryKeyword;
        int targetPage = isLoadMore ? state.CurrentPage + 1 : 1;
        int startIndex = isLoadMore ? state.ItemCount + 1 : 1;

        if (isLoadMore)
        {
            state.LoadMoreErrorMessage = null;
            state.IsLoadingMore = true;
        }
        else
        {
            state.ErrorMessage = null;
            state.NeedsLogin = false;
            state.IsLoading = true;
        }

        try
        {
            switch (tab)
            {
                case SearchTabKind.Song:
                    SearchPageResult<TrackItem> songPage = await _searchService.SearchSongsAsync(
                        keyword, targetPage, SongPageSize, startIndex, token);
                    if (!IsValidResponse(epoch, keyword, token))
                    {
                        return;
                    }

                    SongTab.AppendPage(songPage);
                    break;

                case SearchTabKind.Playlist:
                    SearchPageResult<SearchPlaylistRowItem> playlistPage = await _searchService.SearchPlaylistsAsync(
                        keyword, targetPage, PlaylistPageSize, startIndex, token);
                    if (!IsValidResponse(epoch, keyword, token))
                    {
                        return;
                    }

                    PlaylistTab.AppendPage(playlistPage);
                    break;

                case SearchTabKind.Album:
                    SearchPageResult<SearchAlbumItem> albumPage = await _searchService.SearchAlbumsAsync(
                        keyword, targetPage, AlbumPageSize, startIndex, token);
                    if (!IsValidResponse(epoch, keyword, token))
                    {
                        return;
                    }

                    AlbumTab.AppendPage(albumPage);
                    break;

                case SearchTabKind.Artist:
                    SearchPageResult<SearchArtistItem> artistPage = await _searchService.SearchArtistsAsync(
                        keyword, targetPage, ArtistPageSize, token);
                    if (!IsValidResponse(epoch, keyword, token))
                    {
                        return;
                    }

                    ArtistTab.AppendPage(artistPage);
                    RefreshCategoryGridIfMeasured();
                    break;

                case SearchTabKind.Mv:
                    SearchPageResult<SearchMvItem> mvPage = await _searchService.SearchMvsAsync(
                        keyword, targetPage, MvPageSize, token);
                    if (!IsValidResponse(epoch, keyword, token))
                    {
                        return;
                    }

                    MvTab.AppendPage(mvPage);
                    RefreshCategoryGridIfMeasured();
                    break;

                case SearchTabKind.Lyric:
                    SearchPageResult<SearchLyricRowItem> lyricPage = await _searchService.SearchLyricsAsync(
                        keyword, targetPage, LyricPageSize, startIndex, token);
                    if (!IsValidResponse(epoch, keyword, token))
                    {
                        return;
                    }

                    LyricTab.AppendPage(lyricPage);
                    break;
            }
        }
        catch (OperationCanceledException) when (epoch != _searchEpoch || token.IsCancellationRequested)
        {
        }
        catch (OperationCanceledException)
        {
            SetCategoryError(state, isLoadMore, "搜索请求超时，请稍后重试", needsLogin: false);
        }
        catch (KuGouApiException ex)
        {
            if (!IsValidResponse(epoch, keyword, token))
            {
                return;
            }

            bool needsLogin = ex.ErrorCode == 152;
            string msg = needsLogin
                ? "搜索接口需要登录后访问，请先登录账号再试"
                : $"搜索失败：{ex.Message}";
            SetCategoryError(state, isLoadMore, msg, needsLogin);
        }
        catch (Exception ex)
        {
            if (!IsValidResponse(epoch, keyword, token))
            {
                return;
            }

            SetCategoryError(state, isLoadMore, $"搜索请求异常：{ex.Message}", needsLogin: false);
        }
        finally
        {
            if (_activeRequests.TryGetValue(tab, out CancellationTokenSource? current) && ReferenceEquals(current, cts))
            {
                _activeRequests.Remove(tab);
                cts.Dispose();
                if (epoch == _searchEpoch)
                {
                    if (isLoadMore)
                    {
                        state.IsLoadingMore = false;
                    }
                    else
                    {
                        state.IsLoading = false;
                    }
                }
            }
        }
    }

    private static void SetCategoryError(ISearchCategoryTabState state, bool isLoadMore, string message, bool needsLogin)
    {
        if (isLoadMore)
        {
            state.LoadMoreErrorMessage = message;
        }
        else
        {
            state.NeedsLogin = needsLogin;
            state.ErrorMessage = message;
        }
    }

    private bool IsValidResponse(int epoch, string keyword, CancellationToken token)
    {
        return epoch == _searchEpoch
            && !token.IsCancellationRequested
            && string.Equals(QueryKeyword, keyword, StringComparison.Ordinal);
    }

    private void ApplyTabSelection(SearchTabKind tab)
    {
        SelectedTab = tab;
        foreach (SearchTabItem item in Tabs)
        {
            item.IsSelected = item.Kind == tab;
        }
    }

    private ISearchCategoryTabState GetTabState(SearchTabKind tab)
    {
        if (_tabStates.TryGetValue(tab, out ISearchCategoryTabState? state))
        {
            return state;
        }

        throw new ArgumentOutOfRangeException(nameof(tab), tab, "Category state is only tracked for non-complex tabs.");
    }

    private void OnCategoryTabStatePropertyChanged(SearchTabKind kind, PropertyChangedEventArgs e)
    {
        if (kind == SearchTabKind.Artist && e.PropertyName == nameof(ISearchCategoryTabState.ItemCount))
        {
            RefreshCategoryGridIfMeasured();
        }
        else if (kind == SearchTabKind.Mv && e.PropertyName == nameof(ISearchCategoryTabState.ItemCount))
        {
            RefreshCategoryGridIfMeasured();
        }

        if (kind != SelectedTab)
        {
            return;
        }

        OnPropertyChanged(nameof(ShowSongTableHeader));
        OnPropertyChanged(nameof(ShowPlaylistTableHeader));
        OnPropertyChanged(nameof(ShowAlbumTableHeader));
        OnPropertyChanged(nameof(ActiveIsLoading));
        OnPropertyChanged(nameof(ActiveHasError));
        OnPropertyChanged(nameof(ActiveErrorMessage));
        OnPropertyChanged(nameof(ActiveNeedsLogin));
        OnPropertyChanged(nameof(ActiveIsEmpty));
        OnPropertyChanged(nameof(ActiveIsLoadingMore));
        OnPropertyChanged(nameof(ActiveHasLoadMoreError));
        OnPropertyChanged(nameof(ActiveLoadMoreErrorMessage));
        OnPropertyChanged(nameof(ActiveShowEndFooter));
        OnPropertyChanged(nameof(ActiveEndFooterText));
        OnPropertyChanged(nameof(CanLoadMoreActiveTab));
    }

    private void RefreshCategoryGridIfMeasured()
    {
        if (_lastCategoryGridWidth > 100)
        {
            UpdateCategoryGridLayout(_lastCategoryGridWidth);
        }
    }

    private static double ComputeResponsiveGridWidth(
        double availableWidth,
        double targetWidth,
        double minWidth,
        double maxWidth,
        double gap,
        int minCols,
        int maxCols,
        int baseCols,
        int itemCount)
    {
        double growthRatio = Math.Clamp((availableWidth - 750.0) / 900.0, 0.0, 1.0);
        double adaptiveTarget = targetWidth + ((maxWidth - targetWidth) * 0.85 * growthRatio);

        int fullCols = Math.Clamp(
            (int)Math.Floor((availableWidth + gap) / (adaptiveTarget + gap)),
            minCols,
            maxCols);

        while (fullCols < maxCols && (availableWidth - (gap * (fullCols - 1))) / fullCols > maxWidth)
        {
            fullCols++;
        }

        while (fullCols > minCols && (availableWidth - (gap * (fullCols - 1))) / fullCols < minWidth)
        {
            fullCols--;
        }

        int minSizingColumns = Math.Min(fullCols, baseCols);
        int sizingColumns = itemCount > 0
            ? Math.Clamp(itemCount, minSizingColumns, fullCols)
            : minSizingColumns;

        return Math.Floor(
            Math.Clamp((availableWidth - (gap * (sizingColumns - 1))) / sizingColumns, minWidth, maxWidth));
    }

    private void CancelAllRequests()
    {
        _complexSearchCts?.Cancel();
        _complexSearchCts?.Dispose();
        _complexSearchCts = null;

        foreach (CancellationTokenSource cts in _activeRequests.Values)
        {
            cts.Cancel();
            cts.Dispose();
        }

        _activeRequests.Clear();
    }

    private void CancelCategoryRequest(SearchTabKind tab)
    {
        if (_activeRequests.Remove(tab, out CancellationTokenSource? existing))
        {
            existing.Cancel();
            existing.Dispose();
        }
    }

    private void ClearAllResults()
    {
        TopArtist = null;
        TopAlbum = null;
        SongsSection.SetItems([]);
        PlaylistsSection.SetItems([]);
        AlbumsSection.SetItems([]);
        ArtistsSection.SetItems([]);
        MvsSection.SetItems([]);
        NotifySectionFlags();

        foreach (ISearchCategoryTabState state in _tabStates.Values)
        {
            state.Reset();
        }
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
        OnPropertyChanged(nameof(ActiveIsEmpty));
    }
}
