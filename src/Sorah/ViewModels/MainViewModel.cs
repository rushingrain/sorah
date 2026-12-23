using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sorah.Models;
using Sorah.Services;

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
    private TimeSpan _totalDuration = TimeSpan.FromSeconds(269);
    private int _coverLoadVersion;
    private CancellationTokenSource? _coverLoadCts;

    [ObservableProperty]
    public partial TrackItem CurrentTrack { get; set; }

    [ObservableProperty]
    public partial Bitmap? CurrentTrackCoverBitmap { get; set; }

    [ObservableProperty]
    public partial ImmersivePalette ImmersivePalette { get; set; } = CoverColorExtractor.CreateImmersivePalette("#1677FF");

    partial void OnCurrentTrackChanged(TrackItem value)
    {
        if (value is null)
            return;

        ImmersivePalette = CoverColorExtractor.CreateImmersivePalette(value.CoverHex);
        _totalDuration = ParseDuration(value.DurationText);
        _ = LoadCurrentTrackCoverAsync(value);
    }

    [ObservableProperty]
    public partial bool IsPlaying { get; set; } = true;

    [ObservableProperty]
    public partial double ProgressPercent { get; set; } = 36.0;

    partial void OnProgressPercentChanged(double value)
    {
        var current = TimeSpan.FromSeconds(_totalDuration.TotalSeconds * Math.Clamp(value, 0.0, 100.0) / 100.0);
        CurrentTimeText = $"{(int)current.TotalMinutes:D2}:{current.Seconds:D2}";
        UpdateActiveLyricByTime(current);
    }

    [ObservableProperty]
    public partial string CurrentTimeText { get; set; } = "01:36";

    [ObservableProperty]
    public partial string TotalTimeText { get; set; } = "04:29";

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

    // Discover Recommended Playlists Carousel
    private int _recommendedPageIndex;

    [ObservableProperty]
    public partial int PlaylistPageSize { get; set; } = 6;

    [ObservableProperty]
    public partial double PlaylistCoverSize { get; set; } = 116.0;

    private int RecommendedTotalPages => RecommendedPlaylists.Count == 0
        ? 1
        : Math.Max(1, (int)Math.Ceiling((double)RecommendedPlaylists.Count / PlaylistPageSize));

    public bool CanPreviousRecommendedPage => _recommendedPageIndex > 0;
    public bool CanNextRecommendedPage => _recommendedPageIndex < RecommendedTotalPages - 1;

    public ObservableCollection<PlaylistSummary> VisibleRecommendedPlaylists { get; } = [];

    // Discover New Songs Carousel (3 rows x N columns)
    private int _newSongsPageIndex;

    [ObservableProperty]
    public partial int NewSongsColumns { get; set; } = 2;

    private int NewSongsPageSize => NewSongsColumns * 3;

    private int NewSongsTotalPages => NewSongs.Count == 0
        ? 1
        : Math.Max(1, (int)Math.Ceiling((double)NewSongs.Count / NewSongsPageSize));

    public bool CanPreviousNewSongsPage => _newSongsPageIndex > 0;
    public bool CanNextNewSongsPage => _newSongsPageIndex < NewSongsTotalPages - 1;

    public ObservableCollection<TrackItem> VisibleNewSongs { get; } = [];

    // Discover Hidden Gems Carousel (3 rows x N columns)
    private int _hiddenGemsPageIndex;

    [ObservableProperty]
    public partial int HiddenGemsColumns { get; set; } = 2;

    private int HiddenGemsPageSize => HiddenGemsColumns * 3;

    private int HiddenGemsTotalPages => HiddenGems.Count == 0
        ? 1
        : Math.Max(1, (int)Math.Ceiling((double)HiddenGems.Count / HiddenGemsPageSize));

    public bool CanPreviousHiddenGemsPage => _hiddenGemsPageIndex > 0;
    public bool CanNextHiddenGemsPage => _hiddenGemsPageIndex < HiddenGemsTotalPages - 1;

    public ObservableCollection<TrackItem> VisibleHiddenGems { get; } = [];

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
        new("c-1", "深夜写代码专用 BGM", "高效率纯音与轻电子", 124_000, 42, "#1677FF", true),
        new("c-2", "通勤晴空电台", "轻快独立流行精选", 38_200, 28, "#00B42A", true)
    ];

    public ObservableCollection<PlaylistSummary> CollectedPlaylists { get; } =
    [
        new("f-1", "华语流行白金精选 100 首", "编辑精选 · 经典回响", 8_420_000, 100, "#722ED1"),
        new("f-2", "Hi-Res 试音室：极净人声", "音效歌单 · 蛇形声场", 2_190_000, 36, "#EB2F96")
    ];

    public ObservableCollection<QuickEntryItem> QuickEntries { get; } =
    [
        new("q-continue", "继续播放", "晴天 · 周杰伦", "上次听到 01:24", "#1677FF", NavDestination.RecentPlays, "continue"),
        new("q-daily", "每日推荐", "今日 30 首专属定制", "19 日更新", "#00B42A", NavDestination.LikedSongs, "daily"),
        new("q-fm", "私人 FM", "猜你喜欢的无限电台", "红心算法", "#722ED1", NavDestination.PrivateFm, "fm"),
        new("q-blindbox", "曲风盲盒", "随机心动 · 发现好歌", "概念特色", "#FA8C16", NavDestination.Discover, "blindbox"),
        new("q-ai", "AI 免费听", "红心 / 小众 / 场景 Radio", "免 VIP", "#13C2C2", NavDestination.Library, "ai")
    ];

    public ObservableCollection<PlaylistSummary> RecommendedPlaylists { get; } =
    [
        new("r-1", "晴空之下：华语抒情精选与治愈系晚安旋律", "编辑精选歌单", 5_284_000, 45, "#1677FF"),
        new("r-2", "城市漫游：CityPop 午后节拍", "风格推荐", 1_862_000, 32, "#2F54EB"),
        new("r-3", "零点以后 · 温柔民谣夜话与独立唱作人", "主题歌单", 3_126_000, 50, "#13C2C2"),
        new("r-4", "酷狗飙升榜 · 今日热歌速览", "官方排行榜", 12_403_000, 100, "#F5222D"),
        new("r-5", "沉浸专注：Lo-Fi 与钢琴独奏", "场景音乐", 94_200, 38, "#722ED1"),
        new("r-6", "粤语黄金年代 · 现场珍藏全记录", "经典电台", 4_658_000, 60, "#FA8C16"),
        new("r-7", "雨天咖啡馆：爵士与轻灵魂乐", "场景音乐", 8_560, 29, "#08979C"),
        new("r-8", "车载重低音 · 深夜高架巡航歌单", "音效歌单", 2_745_000, 48, "#EB2F96"),
        new("r-9", "日系青春物语：动漫与电影原声集", "主题歌单", 1_530_000, 54, "#52C41A"),
        new("r-10", "周末大扫除：元气满满的华语轻快节奏", "风格推荐", 6_420, 35, "#FAAD14"),
        new("r-11", "吉他指弹精选：一个人的安静下午", "编辑精选", 428_000, 30, "#1D39C4"),
        new("r-12", "欧美复古 Synthwave 霓虹电子夜曲", "风格推荐", 9_840, 41, "#9254DE"),
        new("r-13", "千禧年华语金曲 · 青春回忆杀合集", "编辑精选", 9_850_000, 80, "#F759AB"),
        new("r-14", "晨跑配速 160 BPM：高燃节拍训练营", "场景音乐", 764_000, 44, "#FA541C"),
        new("r-15", "独立摇滚现场：噪点与荷尔蒙的碰撞", "主题歌单", 12_800, 33, "#389E0D"),
        new("r-16", "极简白噪音：森林雨声与壁炉微火", "助眠减压", 632_000, 24, "#096DD9"),
        new("r-17", "港乐遗珠：那些被低估的 B-Side 好歌", "编辑精选", 345_000, 40, "#531DAB"),
        new("r-18", "R&B 微醺时刻：丝滑转音与浪漫律动", "风格推荐", 1_290_000, 37, "#C41D7F"),
        new("r-19", "古风清韵：笛箫与戏腔的东方意境", "主题歌单", 2_080_000, 46, "#08979C"),
        new("r-20", "KTV 必点对唱：经典男女合唱排行榜", "聚会热歌", 6_740_000, 52, "#D46B08"),
        new("r-21", "北欧冷调电子：极光下的合成器梦境", "小众探索", 7_310, 27, "#10239E"),
        new("r-22", "Hi-Res 无损试音：交响乐与人声细节", "音效歌单", 1_940_000, 31, "#391085"),
        new("r-23", "毕业季限定：把未说出口的话写进歌里", "编辑精选", 4_120_000, 50, "#1677FF"),
        new("r-24", "慵懒周末 · Bossa Nova 阳光海风", "场景音乐", 86_500, 34, "#13C2C2"),
        new("r-25", "说唱新势力：炸裂 Flow 与节奏实验室", "风格推荐", 3_480_000, 45, "#CF1322"),
        new("r-26", "深夜电台：写给失眠者的温柔情歌", "主题歌单", 5_610_000, 64, "#722ED1"),
        new("r-27", "游戏原声大赏：史诗配乐与冒险序曲", "ACG 精选", 1_180_000, 42, "#2F54EB"),
        new("r-28", "韩流热歌速递：打歌舞台高能单曲", "新歌速递", 2_950_000, 39, "#EB2F96"),
        new("r-29", "民谣在路上：穿行山海间的吉他弹唱", "编辑精选", 518_000, 36, "#389E0D"),
        new("r-30", "年度单曲循环榜 · 听不腻的宝藏歌单", "官方推荐", 7_890_000, 75, "#FA8C16")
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
    public ObservableCollection<TrackItem> HiddenGems { get; } = [];
    public ObservableCollection<TrackItem> PlayQueue { get; } = [];

    public ObservableCollection<LyricLine> SampleLyrics { get; } =
    [
        new() { Timestamp = TimeSpan.FromSeconds(18), Text = "故事的小黄花" },
        new() { Timestamp = TimeSpan.FromSeconds(24), Text = "从出生那年就飘着" },
        new() { Timestamp = TimeSpan.FromSeconds(30), Text = "童年的荡秋千" },
        new() { Timestamp = TimeSpan.FromSeconds(36), Text = "随记忆一直晃到现在" },
        new() { Timestamp = TimeSpan.FromSeconds(44), Text = "Re So So Si Do Si La" },
        new() { Timestamp = TimeSpan.FromSeconds(52), Text = "So La Si Si Si Si La Si La So" },
        new() { Timestamp = TimeSpan.FromSeconds(60), Text = "吹着前奏望着天空" },
        new() { Timestamp = TimeSpan.FromSeconds(68), Text = "我想起花瓣试着掉落" },
        new() { Timestamp = TimeSpan.FromSeconds(78), Text = "为你翘课的那一天" },
        new() { Timestamp = TimeSpan.FromSeconds(86), Text = "花落的那一天" },
        new() { Timestamp = TimeSpan.FromSeconds(94), Text = "教室的那一间" },
        new() { Timestamp = TimeSpan.FromSeconds(102), Text = "我怎么看不见" },
        new() { Timestamp = TimeSpan.FromSeconds(110), Text = "消失的下雨天 我好想再淋一遍" },
        new() { Timestamp = TimeSpan.FromSeconds(120), Text = "没想到失去的勇气我还留着" },
        new() { Timestamp = TimeSpan.FromSeconds(130), Text = "好想再问一遍 你会等待还是离开" },
        new() { Timestamp = TimeSpan.FromSeconds(142), Text = "刮风这天 我试过握着你手" },
        new() { Timestamp = TimeSpan.FromSeconds(150), Text = "但偏偏 雨渐渐 大到我看你不见" },
        new() { Timestamp = TimeSpan.FromSeconds(158), Text = "还要多久 我才能在你身边" }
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

        foreach (var track in tracks)
        {
            NewSongs.Add(track);
        }

        foreach (var track in CreateExtraNewSongs())
        {
            NewSongs.Add(track);
        }

        foreach (var track in CreateHiddenGems())
        {
            HiddenGems.Add(track);
        }

        CurrentTrack = CurrentTracks[0];
        CurrentTrack.IsPlaying = true;
        TotalTimeText = CurrentTrack.DurationText;
        OnProgressPercentChanged(ProgressPercent);

        RefreshVisibleRecommendedPlaylists();
        RefreshVisibleNewSongs();
        RefreshVisibleHiddenGems();
    }

    private async System.Threading.Tasks.Task LoadCurrentTrackCoverAsync(TrackItem track)
    {
        var version = ++_coverLoadVersion;
        _coverLoadCts?.Cancel();
        _coverLoadCts?.Dispose();
        _coverLoadCts = null;

        if (string.IsNullOrWhiteSpace(track.CoverUrl))
        {
            CurrentTrackCoverBitmap = null;
            return;
        }

        var cts = new CancellationTokenSource();
        _coverLoadCts = cts;
        var token = cts.Token;

        LoadedCover? loaded;
        try
        {
            loaded = await CoverImageLoader.LoadAsync(track.CoverUrl, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (version != _coverLoadVersion || token.IsCancellationRequested)
                return;

            if (loaded is not null)
            {
                CurrentTrackCoverBitmap = loaded.Bitmap;
                ImmersivePalette = CoverColorExtractor.BuildPalette(loaded.ColorSpec);
            }
            else
            {
                CurrentTrackCoverBitmap = null;
            }
        });
    }

    private void UpdateActiveLyricByTime(TimeSpan currentTime)
    {
        if (SampleLyrics.Count == 0)
            return;

        var activeIndex = -1;
        for (var i = 0; i < SampleLyrics.Count; i++)
        {
            if (SampleLyrics[i].Timestamp <= currentTime)
                activeIndex = i;
            else
                break;
        }

        for (var i = 0; i < SampleLyrics.Count; i++)
        {
            SampleLyrics[i].IsCurrent = i == activeIndex;
        }
    }

    private static TimeSpan ParseDuration(string? durationText)
    {
        if (!string.IsNullOrWhiteSpace(durationText))
        {
            var parts = durationText.Split(':');
            if (parts.Length == 2
                && int.TryParse(parts[0], out var minutes)
                && int.TryParse(parts[1], out var seconds))
            {
                return new TimeSpan(0, minutes, seconds);
            }
        }

        return TimeSpan.FromSeconds(269);
    }

    public void UpdatePlaylistLayout(double availableWidth)
    {
        if (availableWidth <= 100)
            return;

        const double gap = 14.0;
        const double targetCover = 116.0;
        const double minCover = 104.0;
        const double maxCover = 126.0;
        const int minPageSize = 5;
        const int maxPageSize = 12;

        var pageSize = Math.Clamp((int)Math.Round((availableWidth + gap) / (targetCover + gap)), minPageSize, maxPageSize);

        while (pageSize < maxPageSize && (availableWidth - gap * (pageSize - 1)) / pageSize > maxCover)
            pageSize++;

        while (pageSize > minPageSize && (availableWidth - gap * (pageSize - 1)) / pageSize < minCover)
            pageSize--;

        var coverSize = Math.Floor(Math.Clamp((availableWidth - gap * (pageSize - 1)) / pageSize, minCover, maxCover));

        if (Math.Abs(coverSize - PlaylistCoverSize) > 0.01)
            PlaylistCoverSize = coverSize;

        if (pageSize != PlaylistPageSize || VisibleRecommendedPlaylists.Count != pageSize)
        {
            PlaylistPageSize = pageSize;
            RefreshVisibleRecommendedPlaylists();
        }
    }

    [RelayCommand(CanExecute = nameof(CanNextRecommendedPage))]
    private void NextRecommendedPage()
    {
        if (_recommendedPageIndex >= RecommendedTotalPages - 1)
            return;

        _recommendedPageIndex++;
        RefreshVisibleRecommendedPlaylists();
    }

    [RelayCommand(CanExecute = nameof(CanPreviousRecommendedPage))]
    private void PreviousRecommendedPage()
    {
        if (_recommendedPageIndex <= 0)
            return;

        _recommendedPageIndex--;
        RefreshVisibleRecommendedPlaylists();
    }

    private void RefreshVisibleRecommendedPlaylists()
    {
        _recommendedPageIndex = Math.Clamp(_recommendedPageIndex, 0, RecommendedTotalPages - 1);

        VisibleRecommendedPlaylists.Clear();
        if (RecommendedPlaylists.Count > 0)
        {
            var start = RecommendedPlaylists.Count <= PlaylistPageSize
                ? 0
                : Math.Min(_recommendedPageIndex * PlaylistPageSize, RecommendedPlaylists.Count - PlaylistPageSize);

            for (var i = 0; i < PlaylistPageSize; i++)
            {
                var index = (start + i) % RecommendedPlaylists.Count;
                VisibleRecommendedPlaylists.Add(RecommendedPlaylists[index]);
            }
        }

        OnPropertyChanged(nameof(CanPreviousRecommendedPage));
        OnPropertyChanged(nameof(CanNextRecommendedPage));
        PreviousRecommendedPageCommand.NotifyCanExecuteChanged();
        NextRecommendedPageCommand.NotifyCanExecuteChanged();
    }

    private static int CalculateTrackGridColumns(double availableWidth) => availableWidth switch
    {
        < 1080 => 2,
        < 1450 => 3,
        < 1820 => 4,
        _ => 5
    };

    public void UpdateNewSongsLayout(double availableWidth)
    {
        if (availableWidth <= 100)
            return;

        var cols = CalculateTrackGridColumns(availableWidth);

        if (cols != NewSongsColumns || VisibleNewSongs.Count != cols * 3)
        {
            NewSongsColumns = cols;
            RefreshVisibleNewSongs();
        }
    }

    [RelayCommand(CanExecute = nameof(CanNextNewSongsPage))]
    private void NextNewSongsPage()
    {
        if (_newSongsPageIndex >= NewSongsTotalPages - 1)
            return;

        _newSongsPageIndex++;
        RefreshVisibleNewSongs();
    }

    [RelayCommand(CanExecute = nameof(CanPreviousNewSongsPage))]
    private void PreviousNewSongsPage()
    {
        if (_newSongsPageIndex <= 0)
            return;

        _newSongsPageIndex--;
        RefreshVisibleNewSongs();
    }

    private void RefreshVisibleNewSongs()
    {
        _newSongsPageIndex = Math.Clamp(_newSongsPageIndex, 0, NewSongsTotalPages - 1);

        VisibleNewSongs.Clear();
        if (NewSongs.Count > 0)
        {
            var pageSize = NewSongsPageSize;
            var start = NewSongs.Count <= pageSize
                ? 0
                : Math.Min(_newSongsPageIndex * pageSize, NewSongs.Count - pageSize);

            for (var i = 0; i < pageSize; i++)
            {
                var index = (start + i) % NewSongs.Count;
                VisibleNewSongs.Add(NewSongs[index]);
            }
        }

        OnPropertyChanged(nameof(CanPreviousNewSongsPage));
        OnPropertyChanged(nameof(CanNextNewSongsPage));
        PreviousNewSongsPageCommand.NotifyCanExecuteChanged();
        NextNewSongsPageCommand.NotifyCanExecuteChanged();
    }

    public void UpdateHiddenGemsLayout(double availableWidth)
    {
        if (availableWidth <= 100)
            return;

        var cols = CalculateTrackGridColumns(availableWidth);

        if (cols != HiddenGemsColumns || VisibleHiddenGems.Count != cols * 3)
        {
            HiddenGemsColumns = cols;
            RefreshVisibleHiddenGems();
        }
    }

    [RelayCommand(CanExecute = nameof(CanNextHiddenGemsPage))]
    private void NextHiddenGemsPage()
    {
        if (_hiddenGemsPageIndex >= HiddenGemsTotalPages - 1)
            return;

        _hiddenGemsPageIndex++;
        RefreshVisibleHiddenGems();
    }

    [RelayCommand(CanExecute = nameof(CanPreviousHiddenGemsPage))]
    private void PreviousHiddenGemsPage()
    {
        if (_hiddenGemsPageIndex <= 0)
            return;

        _hiddenGemsPageIndex--;
        RefreshVisibleHiddenGems();
    }

    private void RefreshVisibleHiddenGems()
    {
        _hiddenGemsPageIndex = Math.Clamp(_hiddenGemsPageIndex, 0, HiddenGemsTotalPages - 1);

        VisibleHiddenGems.Clear();
        if (HiddenGems.Count > 0)
        {
            var pageSize = HiddenGemsPageSize;
            var start = HiddenGems.Count <= pageSize
                ? 0
                : Math.Min(_hiddenGemsPageIndex * pageSize, HiddenGems.Count - pageSize);

            for (var i = 0; i < pageSize; i++)
            {
                var index = (start + i) % HiddenGems.Count;
                VisibleHiddenGems.Add(HiddenGems[index]);
            }
        }

        OnPropertyChanged(nameof(CanPreviousHiddenGemsPage));
        OnPropertyChanged(nameof(CanNextHiddenGemsPage));
        PreviousHiddenGemsPageCommand.NotifyCanExecuteChanged();
        NextHiddenGemsPageCommand.NotifyCanExecuteChanged();
    }

    private static List<TrackItem> CreateHiddenGems() =>
    [
        new() { Index = 101, Title = "关于郑州的记忆", Artist = "李志", Album = "F", DurationText = "04:53", CoverHex = "#096DD9", HighlightTag = "小众宝藏", QualityBadge = "SQ" },
        new() { Index = 102, Title = "春风十里", Artist = "鹿先森乐队", Album = "所有的酒，都不如你", DurationText = "06:16", CoverHex = "#389E0D", WhiteTag = "原唱", IsFreeVipQuality = true, QualityBadge = "SQ" },
        new() { Index = 103, Title = "米店", Artist = "张玮玮", Album = "白银饭店", DurationText = "03:38", CoverHex = "#D46B08", HighlightTag = "最近爱听", QualityBadge = "HQ" },
        new() { Index = 104, Title = "万物生长", Artist = "尚雯婕", Album = "Black & Golden", DurationText = "04:12", CoverHex = "#722ED1", IsVip = true, QualityBadge = "Hi-Res", HasMv = true },
        new() { Index = 105, Title = "我用什么把你留住", Artist = "福禄寿FloruitShow", Album = "我用什么把你留住", DurationText = "05:31", CoverHex = "#531DAB", HighlightTag = "万人评论", IsFreeVipQuality = true, QualityBadge = "SQ" },
        new() { Index = 106, Title = "大象", Artist = "陈粒", Album = "如也", DurationText = "03:49", CoverHex = "#C41D7F", WhiteTag = "原唱", QualityBadge = "HQ" },
        new() { Index = 107, Title = "杀死那个石家庄人", Artist = "万能青年旅店", Album = "万能青年旅店", DurationText = "05:44", CoverHex = "#CF1322", HighlightTag = "小众宝藏", QualityBadge = "SQ" },
        new() { Index = 108, Title = "夏夜晚风", Artist = "伍佰 & China Blue", Album = "爱情的尽头", DurationText = "03:32", CoverHex = "#FA8C16", WhiteTag = "原唱", QualityBadge = "SQ", HasMv = true },
        new() { Index = 109, Title = "如风", Artist = "王菲", Album = "十万个为什么", DurationText = "04:28", CoverHex = "#2F54EB", IsVip = true, QualityBadge = "Hi-Res" },
        new() { Index = 110, Title = "白鸽", Artist = "伍佰", Album = "白鸽", DurationText = "06:06", CoverHex = "#13C2C2", HighlightTag = "最近爱听", QualityBadge = "SQ" },
        new() { Index = 111, Title = "玫瑰", Artist = "贰佰", Album = "嘿，抬头！", DurationText = "04:40", CoverHex = "#EB2F96", IsFreeVipQuality = true, QualityBadge = "HQ" },
        new() { Index = 112, Title = "安和桥", Artist = "宋冬野", Album = "安和桥北", DurationText = "04:10", CoverHex = "#08979C", WhiteTag = "原唱", HighlightTag = "万人评论", QualityBadge = "SQ" },
        new() { Index = 113, Title = "易燃易爆炸", Artist = "陈粒", Album = "如也", DurationText = "03:20", CoverHex = "#9254DE", WhiteTag = "试听", QualityBadge = "HQ" },
        new() { Index = 114, Title = "斑马，斑马", Artist = "宋冬野", Album = "安和桥北", DurationText = "04:12", CoverHex = "#1D39C4", IsFreeVipQuality = true, QualityBadge = "SQ" },
        new() { Index = 115, Title = "无与伦比的美丽", Artist = "苏打绿", Album = "无与伦比的美丽", DurationText = "05:07", CoverHex = "#52C41A", IsVip = true, WhiteTag = "原唱", QualityBadge = "Hi-Res", HasMv = true },
        new() { Index = 116, Title = "南方姑娘", Artist = "赵雷", Album = "赵小雷", DurationText = "05:33", CoverHex = "#FA541C", HighlightTag = "小众宝藏", QualityBadge = "HQ" },
        new() { Index = 117, Title = "奇妙能力歌", Artist = "陈粒", Album = "如也", DurationText = "04:13", CoverHex = "#1677FF", WhiteTag = "原唱", IsFreeVipQuality = true, QualityBadge = "SQ" },
        new() { Index = 118, Title = "老街", Artist = "李荣浩", Album = "小黄", DurationText = "05:18", CoverHex = "#10239E", IsVip = true, QualityBadge = "SQ" },
        new() { Index = 119, Title = "男孩别哭", Artist = "海龟先生", Album = "海龟先生", DurationText = "04:36", CoverHex = "#391085", HighlightTag = "最近爱听", QualityBadge = "HQ" },
        new() { Index = 120, Title = "在人间", Artist = "王建房", Album = "长安夜", DurationText = "04:22", CoverHex = "#F5222D", IsFreeVipQuality = true, QualityBadge = "SQ" },
        new() { Index = 121, Title = "鱼", Artist = "姚贝娜", Album = "二分之一", DurationText = "04:45", CoverHex = "#096DD9", IsVip = true, WhiteTag = "原唱", QualityBadge = "Hi-Res" },
        new() { Index = 122, Title = "孤独患者", Artist = "陈奕迅", Album = "?", DurationText = "04:29", CoverHex = "#722ED1", IsVip = true, HighlightTag = "万人评论", QualityBadge = "SQ", HasMv = true },
        new() { Index = 123, Title = "恋曲1990", Artist = "罗大佑", Album = "爱人同志", DurationText = "05:19", CoverHex = "#D46B08", WhiteTag = "原唱", QualityBadge = "SQ" },
        new() { Index = 124, Title = "风吹麦浪", Artist = "李健", Album = "想念你", DurationText = "04:25", CoverHex = "#389E0D", IsFreeVipQuality = true, QualityBadge = "Hi-Res" },
        new() { Index = 125, Title = "依然爱你", Artist = "王力宏", Album = "火力全开", DurationText = "04:06", CoverHex = "#2F54EB", IsVip = true, QualityBadge = "SQ", HasMv = true },
        new() { Index = 126, Title = "一万次悲伤", Artist = "逃跑计划", Album = "世界", DurationText = "04:15", CoverHex = "#13C2C2", HighlightTag = "小众宝藏", QualityBadge = "HQ" },
        new() { Index = 127, Title = "夜空中最亮的星", Artist = "逃跑计划", Album = "世界", DurationText = "04:12", CoverHex = "#1677FF", WhiteTag = "原唱", QualityBadge = "SQ", HasMv = true },
        new() { Index = 128, Title = "小半", Artist = "陈粒", Album = "小梦大半", DurationText = "04:57", CoverHex = "#EB2F96", IsFreeVipQuality = true, QualityBadge = "SQ" },
        new() { Index = 129, Title = "去大理", Artist = "郝云", Album = "活着", DurationText = "03:49", CoverHex = "#FA8C16", WhiteTag = "试听", QualityBadge = "HQ" },
        new() { Index = 130, Title = "清白之年", Artist = "朴树", Album = "猎户星座", DurationText = "04:55", CoverHex = "#08979C", WhiteTag = "原唱", HighlightTag = "最近爱听", QualityBadge = "Hi-Res" }
    ];

    private static List<TrackItem> CreateExtraNewSongs() =>
    [
        new() { Index = 9, Title = "花海", Artist = "周杰伦", Album = "魔杰座", DurationText = "04:24", CoverHex = "#1677FF", IsVip = true, WhiteTag = "原唱", QualityBadge = "SQ", HasMv = true },
        new() { Index = 10, Title = "兰亭序", Artist = "周杰伦", Album = "魔杰座", DurationText = "04:13", CoverHex = "#2F54EB", IsFreeVipQuality = true, QualityBadge = "Hi-Res", HasMv = true },
        new() { Index = 11, Title = "红豆", Artist = "王菲", Album = "唱游", DurationText = "04:15", CoverHex = "#722ED1", WhiteTag = "原唱", HighlightTag = "最近爱听", QualityBadge = "SQ", HasMv = true },
        new() { Index = 12, Title = "十年", Artist = "陈奕迅", Album = "黑·白·灰", DurationText = "03:25", CoverHex = "#13C2C2", IsVip = true, QualityBadge = "HQ", HasMv = true },
        new() { Index = 13, Title = "夜曲", Artist = "周杰伦", Album = "十一月的萧邦", DurationText = "03:46", CoverHex = "#096DD9", IsVip = true, WhiteTag = "原唱", QualityBadge = "SQ", HasMv = true },
        new() { Index = 14, Title = "水星记", Artist = "郭顶", Album = "飞行器的执行周期", DurationText = "05:25", CoverHex = "#531DAB", HighlightTag = "万人评论", IsFreeVipQuality = true, QualityBadge = "SQ" },
        new() { Index = 15, Title = "搁浅", Artist = "周杰伦", Album = "七里香", DurationText = "04:00", CoverHex = "#00B42A", IsVip = true, QualityBadge = "SQ", HasMv = true },
        new() { Index = 16, Title = "光年之外", Artist = "G.E.M. 邓紫棋", Album = "光年之外", DurationText = "03:55", CoverHex = "#EB2F96", WhiteTag = "原唱", QualityBadge = "Hi-Res", HasMv = true },
        new() { Index = 17, Title = "消愁", Artist = "毛不易", Album = "平凡的一天", DurationText = "04:21", CoverHex = "#FA8C16", HighlightTag = "万人评论", IsFreeVipQuality = true, QualityBadge = "HQ" },
        new() { Index = 18, Title = "泡沫", Artist = "G.E.M. 邓紫棋", Album = "Xposed", DurationText = "04:18", CoverHex = "#F5222D", IsVip = true, WhiteTag = "试听", QualityBadge = "SQ", HasMv = true },
        new() { Index = 19, Title = "平凡之路", Artist = "朴树", Album = "猎户星座", DurationText = "05:01", CoverHex = "#389E0D", WhiteTag = "原唱", HighlightTag = "最近爱听", QualityBadge = "SQ", HasMv = true },
        new() { Index = 20, Title = "理想三旬", Artist = "陈鸿宇", Album = "浓烟下的诗歌电台", DurationText = "03:32", CoverHex = "#08979C", IsFreeVipQuality = true, QualityBadge = "HQ" },
        new() { Index = 21, Title = "山海", Artist = "草东没有派对", Album = "丑奴儿", DurationText = "04:11", CoverHex = "#1D39C4", HighlightTag = "万人评论", QualityBadge = "SQ" },
        new() { Index = 22, Title = "成全", Artist = "林宥嘉", Album = "今日营业中", DurationText = "04:15", CoverHex = "#9254DE", WhiteTag = "原唱", QualityBadge = "SQ", HasMv = true },
        new() { Index = 23, Title = "慢慢喜欢你", Artist = "莫文蔚", Album = "我们在中场相遇", DurationText = "03:40", CoverHex = "#C41D7F", IsVip = true, IsFreeVipQuality = true, QualityBadge = "Hi-Res" },
        new() { Index = 24, Title = "成都", Artist = "赵雷", Album = "无法长大", DurationText = "05:28", CoverHex = "#D46B08", WhiteTag = "原唱", QualityBadge = "HQ", HasMv = true },
        new() { Index = 25, Title = "多远都要在一起", Artist = "G.E.M. 邓紫棋", Album = "新的心跳", DurationText = "03:36", CoverHex = "#F759AB", IsVip = true, QualityBadge = "SQ", HasMv = true },
        new() { Index = 26, Title = "南山南", Artist = "马頔", Album = "孤岛", DurationText = "04:41", CoverHex = "#10239E", IsFreeVipQuality = true, QualityBadge = "HQ" },
        new() { Index = 27, Title = "追光者", Artist = "岑宁儿", Album = "夏至未至", DurationText = "03:55", CoverHex = "#13C2C2", WhiteTag = "原唱", HighlightTag = "最近爱听", QualityBadge = "SQ" },
        new() { Index = 28, Title = "告白气球", Artist = "周杰伦", Album = "周杰伦的床边故事", DurationText = "03:35", CoverHex = "#1677FF", IsVip = true, QualityBadge = "Hi-Res", HasMv = true },
        new() { Index = 29, Title = "说好不哭", Artist = "周杰伦", Album = "说好不哭", DurationText = "03:42", CoverHex = "#2F54EB", IsVip = true, WhiteTag = "试听", QualityBadge = "SQ", HasMv = true },
        new() { Index = 30, Title = "Mojito", Artist = "周杰伦", Album = "Mojito", DurationText = "03:05", CoverHex = "#FA541C", IsVip = true, WhiteTag = "原唱", QualityBadge = "Hi-Res", HasMv = true }
    ];

    private static List<TrackItem> CreateSampleTracks() =>
    [
        new() { Index = 1, Title = "晴天", Artist = "周杰伦", Album = "叶惠美", DurationText = "04:29", CoverHex = "#1677FF", CoverUrl = "http://imge.kugou.com/stdmusic/400/20241212/20241212154204568495.jpg", IsVip = true, WhiteTag = "原唱", HighlightTag = "最近爱听", IsFreeVipQuality = true, QualityBadge = "SQ", HasMv = true, IsLiked = true },
        new() { Index = 2, Title = "七里香", Artist = "周杰伦", Album = "七里香", DurationText = "04:59", CoverHex = "#00B42A", CoverUrl = "http://imge.kugou.com/stdmusic/400/20251212/20251212182145183539.jpg", IsVip = true, WhiteTag = "试听", HighlightTag = "万人评论", QualityBadge = "Hi-Res", HasMv = true, IsLiked = true },
        new() { Index = 3, Title = "富士山下", Artist = "陈奕迅", Album = "What's Going On...?", DurationText = "04:19", CoverHex = "#722ED1", CoverUrl = "http://imge.kugou.com/stdmusic/400/20241212/20241212154204568495.jpg", WhiteTag = "原唱", IsFreeVipQuality = true, QualityBadge = "SQ", HasMv = true },
        new() { Index = 4, Title = "凄美地", Artist = "郭顶", Album = "飞行器的执行周期", DurationText = "04:10", CoverHex = "#2F54EB", CoverUrl = "http://imge.kugou.com/stdmusic/400/20251212/20251212182145183539.jpg", HighlightTag = "万人评论", QualityBadge = "HQ", HasMv = false, IsLiked = true },
        new() { Index = 5, Title = "海阔天空", Artist = "Beyond", Album = "乐与怒", DurationText = "05:26", CoverHex = "#FA8C16", CoverUrl = "http://imge.kugou.com/stdmusic/400/20241212/20241212154204568495.jpg", WhiteTag = "原唱", HighlightTag = "最近爱听", IsFreeVipQuality = true, QualityBadge = "SQ", HasMv = true },
        new() { Index = 6, Title = "起风了", Artist = "买辣椒也用券", Album = "起风了", DurationText = "05:25", CoverHex = "#13C2C2", CoverUrl = "http://imge.kugou.com/stdmusic/400/20251212/20251212182145183539.jpg", WhiteTag = "试听", QualityBadge = "HQ", HasMv = false },
        new() { Index = 7, Title = "稻香", Artist = "周杰伦", Album = "魔杰座", DurationText = "03:43", CoverHex = "#52C41A", CoverUrl = "http://imge.kugou.com/stdmusic/400/20241212/20241212154204568495.jpg", IsVip = true, HighlightTag = "万人评论", QualityBadge = "SQ", HasMv = true },
        new() { Index = 8, Title = "若把你", Artist = "Kirsty刘瑾睿", Album = "若把你", DurationText = "03:54", CoverHex = "#EB2F96", CoverUrl = "http://imge.kugou.com/stdmusic/400/20251212/20251212182145183539.jpg", WhiteTag = "原唱", IsFreeVipQuality = true, QualityBadge = "HQ", HasMv = false }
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
        foreach (var item in PlayQueue)
            item.IsPlaying = false;
        foreach (var item in NewSongs)
            item.IsPlaying = false;
        foreach (var item in HiddenGems)
            item.IsPlaying = false;

        track.IsPlaying = true;
        CurrentTrack = track;
        TotalTimeText = track.DurationText;
        CurrentTimeText = "00:00";
        ProgressPercent = 0;
        UpdateActiveLyricByTime(TimeSpan.Zero);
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
