using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sorah.Models;

namespace Sorah.ViewModels;

/// <summary>
/// Root ViewModel for the Sorah desktop shell, navigation, search, account, and player controls.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly List<NavDestination> _backStack = [];
    private readonly List<NavDestination> _forwardStack = [];

    public bool IsMacOS { get; } = OperatingSystem.IsMacOS();
    public bool IsWindows { get; } = OperatingSystem.IsWindows();

    // Navigation State
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDiscoverPage))]
    [NotifyPropertyChangedFor(nameof(IsLibraryPage))]
    [NotifyPropertyChangedFor(nameof(IsTrackListPage))]
    [NotifyPropertyChangedFor(nameof(IsDiscoverNav))]
    [NotifyPropertyChangedFor(nameof(IsLibraryNav))]
    [NotifyPropertyChangedFor(nameof(IsPrivateFmNav))]
    [NotifyPropertyChangedFor(nameof(IsLikedSongsNav))]
    [NotifyPropertyChangedFor(nameof(IsRecentPlaysNav))]
    [NotifyPropertyChangedFor(nameof(IsListeningRankNav))]
    [NotifyPropertyChangedFor(nameof(IsFollowedArtistsNav))]
    [NotifyPropertyChangedFor(nameof(IsPurchasedMusicNav))]
    public partial NavDestination SelectedNav { get; set; } = NavDestination.Discover;

    [ObservableProperty]
    public partial string SelectedPlaylistId { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CurrentPageTitle { get; set; } = "为你推荐";

    [ObservableProperty]
    public partial string CurrentPageSubtitle { get; set; } = "根据你的听歌口味与概念版发现流实时生成";

    [ObservableProperty]
    public partial bool CanGoBack { get; set; }

    [ObservableProperty]
    public partial bool CanGoForward { get; set; }

    public bool IsDiscoverPage => SelectedNav == NavDestination.Discover;
    public bool IsLibraryPage => SelectedNav == NavDestination.Library;
    public bool IsTrackListPage => !IsDiscoverPage && !IsLibraryPage;

    public bool IsDiscoverNav => SelectedNav == NavDestination.Discover;
    public bool IsLibraryNav => SelectedNav == NavDestination.Library;
    public bool IsPrivateFmNav => SelectedNav == NavDestination.PrivateFm;
    public bool IsLikedSongsNav => SelectedNav == NavDestination.LikedSongs;
    public bool IsRecentPlaysNav => SelectedNav == NavDestination.RecentPlays;
    public bool IsListeningRankNav => SelectedNav == NavDestination.ListeningRank;
    public bool IsFollowedArtistsNav => SelectedNav == NavDestination.FollowedArtists;
    public bool IsPurchasedMusicNav => SelectedNav == NavDestination.PurchasedMusic;

    // Search & Account State
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SearchPlaceholder { get; set; } = "在这里输入你要搜索的内容";

    [ObservableProperty]
    public partial bool IsLoggedIn { get; set; } = true;

    [ObservableProperty]
    public partial string UserName { get; set; } = "Sorah 听友";

    [ObservableProperty]
    public partial string VipBadgeText { get; set; } = "概念 VIP";

    [ObservableProperty]
    public partial string ClaimVipHint { get; set; } = "今日可领 1 天概念版 VIP（测试接口）";

    // Sidebar Playlists
    [ObservableProperty]
    public partial bool IsCreatedPlaylistsExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsCollectedPlaylistsExpanded { get; set; } = true;

    // Library Secondary Tabs
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLibraryFeaturedTab))]
    [NotifyPropertyChangedFor(nameof(IsLibraryPlaylistTab))]
    [NotifyPropertyChangedFor(nameof(IsLibraryRankTab))]
    [NotifyPropertyChangedFor(nameof(IsLibraryArtistTab))]
    [NotifyPropertyChangedFor(nameof(IsLibraryNewTab))]
    [NotifyPropertyChangedFor(nameof(IsLibraryRadioTab))]
    public partial string SelectedLibraryTab { get; set; } = "精选";

    public bool IsLibraryFeaturedTab => SelectedLibraryTab == "精选";
    public bool IsLibraryPlaylistTab => SelectedLibraryTab == "歌单";
    public bool IsLibraryRankTab => SelectedLibraryTab == "排行榜";
    public bool IsLibraryArtistTab => SelectedLibraryTab == "歌手";
    public bool IsLibraryNewTab => SelectedLibraryTab == "新歌新碟";
    public bool IsLibraryRadioTab => SelectedLibraryTab == "场景与电台";

    // Bottom Player & Overlays
    [ObservableProperty]
    public partial TrackItem CurrentTrack { get; set; }

    [ObservableProperty]
    public partial bool IsPlaying { get; set; } = true;

    [ObservableProperty]
    public partial double ProgressPercent { get; set; } = 36.0;

    [ObservableProperty]
    public partial string CurrentTimeText { get; set; } = "01:24";

    [ObservableProperty]
    public partial string TotalTimeText { get; set; } = "03:58";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsListLoopMode))]
    [NotifyPropertyChangedFor(nameof(IsSingleLoopMode))]
    [NotifyPropertyChangedFor(nameof(IsShuffleMode))]
    [NotifyPropertyChangedFor(nameof(IsSequentialMode))]
    [NotifyPropertyChangedFor(nameof(PlayModeText))]
    public partial PlayMode CurrentPlayMode { get; set; } = PlayMode.ListLoop;

    public bool IsListLoopMode => CurrentPlayMode == PlayMode.ListLoop;
    public bool IsSingleLoopMode => CurrentPlayMode == PlayMode.SingleLoop;
    public bool IsShuffleMode => CurrentPlayMode == PlayMode.Shuffle;
    public bool IsSequentialMode => CurrentPlayMode == PlayMode.Sequential;

    public string PlayModeText => CurrentPlayMode switch
    {
        PlayMode.ListLoop => "列表循环",
        PlayMode.SingleLoop => "单曲循环",
        PlayMode.Shuffle => "随机播放",
        PlayMode.Sequential => "顺序播放",
        _ => "列表循环"
    };

    [ObservableProperty]
    public partial string QualityText { get; set; } = "SQ";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVolumeZero))]
    [NotifyPropertyChangedFor(nameof(IsVolumeLow))]
    [NotifyPropertyChangedFor(nameof(IsVolumeHigh))]
    [NotifyPropertyChangedFor(nameof(VolumePercent))]
    public partial double Volume { get; set; } = 72.0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVolumeZero))]
    [NotifyPropertyChangedFor(nameof(IsVolumeLow))]
    [NotifyPropertyChangedFor(nameof(IsVolumeHigh))]
    [NotifyPropertyChangedFor(nameof(VolumePercent))]
    public partial bool IsMuted { get; set; }

    public bool IsVolumeZero => IsMuted || Volume <= 0.01;
    public bool IsVolumeLow => !IsVolumeZero && Volume <= 50.0;
    public bool IsVolumeHigh => !IsVolumeZero && Volume > 50.0;
    public int VolumePercent => IsMuted ? 0 : (int)Math.Round(Volume);

    partial void OnVolumeChanged(double value)
    {
        if (value > 0.01 && IsMuted)
            IsMuted = false;
    }

    [ObservableProperty]
    public partial bool IsQueueDrawerOpen { get; set; }

    [ObservableProperty]
    public partial bool IsImmersivePlayerOpen { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsImmersiveLyricsTab))]
    [NotifyPropertyChangedFor(nameof(IsImmersiveCommentsTab))]
    [NotifyPropertyChangedFor(nameof(IsImmersiveDetailTab))]
    public partial string ImmersiveTab { get; set; } = "歌词";

    public bool IsImmersiveLyricsTab => ImmersiveTab == "歌词";
    public bool IsImmersiveCommentsTab => ImmersiveTab == "评论";
    public bool IsImmersiveDetailTab => ImmersiveTab == "详情";

    public int QueueCount => PlayQueue.Count;

    // Collections
    public ObservableCollection<string> HotSearches { get; } =
    [
        "晴天 - 周杰伦",
        "海阔天空 - Beyond",
        "富士山下 - 陈奕迅",
        "起风了 - 买辣椒也用券",
        "若把你 - Kirsty刘瑾睿",
        "凄美地 - 郭顶"
    ];

    public ObservableCollection<string> SearchHistory { get; } =
    [
        "周杰伦",
        "SQ 无损",
        "粤语经典"
    ];

    public ObservableCollection<PlaylistSummary> CreatedPlaylists { get; } =
    [
        new("c-1", "深夜写代码专用 BGM", "高效率纯音与轻电子", "12.4万", 42, "#1677FF", true),
        new("c-2", "通勤晴空电台", "轻快独立流行精选", "3.8万", 28, "#00B42A", true)
    ];

    public ObservableCollection<PlaylistSummary> CollectedPlaylists { get; } =
    [
        new("f-1", "华语流行白金精选 100 首", "编辑精选 · 经典回响", "842万", 100, "#722ED1"),
        new("f-2", "Hi-Res 试音室：极净人声", "音效歌单 · 蛇形声场", "219万", 36, "#EB2F96")
    ];

    public ObservableCollection<QuickEntryItem> QuickEntries { get; } =
    [
        new("q-continue", "继续播放", "晴天 · 周杰伦", "上次听到 01:24", "#1677FF", NavDestination.RecentPlays),
        new("q-daily", "每日推荐", "今日 30 首专属定制", "19 日更新", "#00B42A", NavDestination.LikedSongs),
        new("q-fm", "私人 FM", "猜你喜欢的无限电台", "红心算法", "#722ED1", NavDestination.PrivateFm),
        new("q-blindbox", "曲风盲盒", "随机心动 · 发现好歌", "概念特色", "#FA8C16", NavDestination.Discover),
        new("q-ai", "AI 免费听", "红心 / 小众 / 场景 Radio", "免 VIP", "#13C2C2", NavDestination.Library)
    ];

    public ObservableCollection<PlaylistSummary> RecommendedPlaylists { get; } =
    [
        new("r-1", "晴空之下：华语抒情精选", "编辑精选歌单", "528万", 45, "#1677FF"),
        new("r-2", "城市漫游：CityPop 午后节拍", "风格推荐", "186万", 32, "#2F54EB"),
        new("r-3", "零点以后 · 温柔民谣夜话", "主题歌单", "312万", 50, "#13C2C2"),
        new("r-4", "酷狗飙升榜 · 今日热歌速览", "官方排行榜", "1240万", 100, "#F5222D"),
        new("r-5", "沉浸专注：Lo-Fi 与钢琴独奏", "场景音乐", "94万", 38, "#722ED1"),
        new("r-6", "粤语黄金年代 · 现场珍藏", "经典电台", "465万", 60, "#FA8C16")
    ];

    public ObservableCollection<string> LibraryTabs { get; } =
    [
        "精选",
        "歌单",
        "排行榜",
        "歌手",
        "新歌新碟",
        "场景与电台"
    ];

    public ObservableCollection<TrackItem> CurrentTracks { get; } = [];
    public ObservableCollection<TrackItem> NewSongs { get; } = [];
    public ObservableCollection<TrackItem> PlayQueue { get; } = [];

    public ObservableCollection<string> SampleLyrics { get; } =
    [
        "故事的小黄花",
        "从出生那年就飘着",
        "童年的荡秋千",
        "随记忆一直晃到现在",
        "Re So So Si Do Si La",
        "So La Si Si Si Si La Si La So",
        "吹着前奏望着天空",
        "我想起花瓣试着掉落",
        "为你翘课的那一天",
        "花落的那一天",
        "教室的那一间",
        "我怎么看不见"
    ];

    public ObservableCollection<string> SampleComments { get; } =
    [
        "热评 · 2.4万赞：每次前奏响起，就像回到那个夏天的走廊。",
        "热词 [青春] · 8912赞：用 ManagedBass 解码 SQ 无损太通透了。",
        "最新 · 128赞：晴空蓝配色看着很舒服，信息密度刚刚好。"
    ];

    public MainViewModel()
    {
        var tracks = CreateSampleTracks();
        foreach (var track in tracks)
        {
            CurrentTracks.Add(track);
            PlayQueue.Add(track);
        }

        foreach (var track in tracks.Take(6))
        {
            NewSongs.Add(track);
        }

        CurrentTrack = CurrentTracks[0];
        CurrentTrack.IsPlaying = true;
    }

    private static List<TrackItem> CreateSampleTracks() =>
    [
        new() { Index = 1, Title = "晴天", Artist = "周杰伦", Album = "叶惠美", DurationText = "04:29", CoverHex = "#1677FF", IsVip = true, WhiteTag = "原唱", HighlightTag = "最近爱听", IsFreeVipQuality = true, QualityBadge = "SQ", HasMv = true, IsLiked = true },
        new() { Index = 2, Title = "七里香", Artist = "周杰伦", Album = "七里香", DurationText = "04:59", CoverHex = "#00B42A", IsVip = true, WhiteTag = "试听", HighlightTag = "万人评论", QualityBadge = "Hi-Res", HasMv = true, IsLiked = true },
        new() { Index = 3, Title = "富士山下", Artist = "陈奕迅", Album = "What's Going On...?", DurationText = "04:19", CoverHex = "#722ED1", WhiteTag = "原唱", IsFreeVipQuality = true, QualityBadge = "SQ", HasMv = true },
        new() { Index = 4, Title = "凄美地", Artist = "郭顶", Album = "飞行器的执行周期", DurationText = "04:10", CoverHex = "#2F54EB", HighlightTag = "万人评论", QualityBadge = "HQ", HasMv = false, IsLiked = true },
        new() { Index = 5, Title = "海阔天空", Artist = "Beyond", Album = "乐与怒", DurationText = "05:26", CoverHex = "#FA8C16", WhiteTag = "原唱", HighlightTag = "最近爱听", IsFreeVipQuality = true, QualityBadge = "SQ", HasMv = true },
        new() { Index = 6, Title = "起风了", Artist = "买辣椒也用券", Album = "起风了", DurationText = "05:25", CoverHex = "#13C2C2", WhiteTag = "试听", QualityBadge = "HQ", HasMv = false },
        new() { Index = 7, Title = "稻香", Artist = "周杰伦", Album = "魔杰座", DurationText = "03:43", CoverHex = "#52C41A", IsVip = true, HighlightTag = "万人评论", QualityBadge = "SQ", HasMv = true },
        new() { Index = 8, Title = "若把你", Artist = "Kirsty刘瑾睿", Album = "若把你", DurationText = "03:54", CoverHex = "#EB2F96", WhiteTag = "原唱", IsFreeVipQuality = true, QualityBadge = "HQ", HasMv = false }
    ];

    [RelayCommand]
    private void Navigate(NavDestination destination)
    {
        if (SelectedNav == destination && destination != NavDestination.PlaylistDetail)
            return;

        _backStack.Add(SelectedNav);
        _forwardStack.Clear();
        ApplyDestination(destination);
    }

    [RelayCommand]
    private void OpenPlaylist(PlaylistSummary playlist)
    {
        _backStack.Add(SelectedNav);
        _forwardStack.Clear();
        SelectedPlaylistId = playlist.Id;
        SelectedNav = NavDestination.PlaylistDetail;
        CurrentPageTitle = playlist.Name;
        CurrentPageSubtitle = $"{playlist.Subtitle} · 共 {playlist.TrackCount} 首 · 播放 {playlist.PlayCountText}";
        UpdateHistoryFlags();
    }

    [RelayCommand]
    private void GoBack()
    {
        if (_backStack.Count == 0) return;
        _forwardStack.Add(SelectedNav);
        var prev = _backStack[^1];
        _backStack.RemoveAt(_backStack.Count - 1);
        ApplyDestination(prev);
    }

    [RelayCommand]
    private void GoForward()
    {
        if (_forwardStack.Count == 0) return;
        _backStack.Add(SelectedNav);
        var next = _forwardStack[^1];
        _forwardStack.RemoveAt(_forwardStack.Count - 1);
        ApplyDestination(next);
    }

    private void ApplyDestination(NavDestination destination)
    {
        SelectedNav = destination;
        (CurrentPageTitle, CurrentPageSubtitle) = destination switch
        {
            NavDestination.Discover => ("为你推荐", "根据你的听歌口味与概念版发现流实时生成"),
            NavDestination.Library => ("乐库", "精选歌单、官方排行榜、歌手与新歌速递"),
            NavDestination.PrivateFm => ("私人 FM · 猜你喜欢", "基于红心曲库与场景偏好的无限音乐流"),
            NavDestination.LikedSongs => ("我喜欢的音乐", $"共 {CurrentTracks.Count(t => t.IsLiked)} 首红心收藏 · 支持本地与云端同步"),
            NavDestination.RecentPlays => ("最近播放", "本地与概念版云同步听歌记录"),
            NavDestination.ListeningRank => ("听歌排行", "最近一周与所有时间的累计播放排行"),
            NavDestination.FollowedArtists => ("关注歌手", "已关注歌手资料与最新发行单曲动态"),
            NavDestination.PurchasedMusic => ("已购音乐", "已购数字单曲与数字专辑资产"),
            NavDestination.SearchResults => ($"搜索：{SearchText}", "综合 / 单曲 / 歌单 / 专辑 / 歌手 / 歌词搜索"),
            _ => ("歌单详情", "高密度曲目列表")
        };
        UpdateHistoryFlags();
    }

    private void UpdateHistoryFlags()
    {
        CanGoBack = _backStack.Count > 0;
        CanGoForward = _forwardStack.Count > 0;
    }

    [RelayCommand]
    private void SubmitSearch()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
            SearchText = "晴天";

        if (!SearchHistory.Contains(SearchText))
            SearchHistory.Insert(0, SearchText);

        Navigate(NavDestination.SearchResults);
    }

    [RelayCommand]
    private void SelectHotSearch(string keyword)
    {
        SearchText = keyword.Split('·')[0].Split('-')[0].Trim();
        SubmitSearch();
    }

    [RelayCommand]
    private void SelectLibraryTab(string tab) => SelectedLibraryTab = tab;

    [RelayCommand]
    private void ToggleCreatedPlaylists() => IsCreatedPlaylistsExpanded = !IsCreatedPlaylistsExpanded;

    [RelayCommand]
    private void ToggleCollectedPlaylists() => IsCollectedPlaylistsExpanded = !IsCollectedPlaylistsExpanded;

    [RelayCommand]
    private void ToggleLogin()
    {
        IsLoggedIn = !IsLoggedIn;
        UserName = IsLoggedIn ? "Sorah 听友" : "未登录";
        VipBadgeText = IsLoggedIn ? "概念 VIP" : "点击登录";
    }

    [RelayCommand]
    private void ClaimDailyVip()
    {
        ClaimVipHint = "已领取今日测试 VIP（有效期 +1 天）";
        VipBadgeText = "VIP · 有效";
    }

    [RelayCommand]
    private void TogglePlayPause() => IsPlaying = !IsPlaying;

    [RelayCommand]
    private void PlayTrack(TrackItem track)
    {
        if (track == CurrentTrack)
        {
            IsPlaying = !IsPlaying;
            return;
        }

        foreach (var item in CurrentTracks)
            item.IsPlaying = false;

        track.IsPlaying = true;
        CurrentTrack = track;
        TotalTimeText = track.DurationText;
        CurrentTimeText = "00:00";
        ProgressPercent = 0;
        IsPlaying = true;
    }

    [RelayCommand]
    private void NextTrack() => StepTrack(1);

    [RelayCommand]
    private void PreviousTrack() => StepTrack(-1);

    private void StepTrack(int delta)
    {
        if (PlayQueue.Count == 0) return;
        var idx = PlayQueue.IndexOf(CurrentTrack);
        var nextIdx = (idx + delta + PlayQueue.Count) % PlayQueue.Count;
        PlayTrack(PlayQueue[nextIdx]);
    }

    [RelayCommand]
    private void ToggleLikeTrack(TrackItem? track)
    {
        var target = track ?? CurrentTrack;
        target.IsLiked = !target.IsLiked;
    }

    [RelayCommand]
    private void CyclePlayMode()
    {
        CurrentPlayMode = CurrentPlayMode switch
        {
            PlayMode.ListLoop => PlayMode.SingleLoop,
            PlayMode.SingleLoop => PlayMode.Shuffle,
            PlayMode.Shuffle => PlayMode.Sequential,
            _ => PlayMode.ListLoop
        };
    }

    [RelayCommand]
    private void ToggleMute() => IsMuted = !IsMuted;

    [RelayCommand]
    private void ToggleQueueDrawer() => IsQueueDrawerOpen = !IsQueueDrawerOpen;

    [RelayCommand]
    private void ClearQueue()
    {
        PlayQueue.Clear();
        OnPropertyChanged(nameof(QueueCount));
    }

    [RelayCommand]
    private void ToggleImmersivePlayer() => IsImmersivePlayerOpen = !IsImmersivePlayerOpen;

    [RelayCommand]
    private void SelectImmersiveTab(string tab) => ImmersiveTab = tab;
}
