using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Sorah.Models;

namespace Sorah.ViewModels;

/// <summary>
/// Non-generic contract for per-tab paginated search state so <see cref="SearchPageViewModel"/>
/// can observe active status, reset caches, and paginate tabs uniformly.
/// </summary>
public interface ISearchCategoryTabState : INotifyPropertyChanged
{
    bool IsInitialized { get; set; }
    bool IsLoading { get; set; }
    bool IsLoadingMore { get; set; }
    bool HasMore { get; set; }
    bool ReachedItemLimit { get; }
    string? ErrorMessage { get; set; }
    string? LoadMoreErrorMessage { get; set; }
    bool NeedsLogin { get; set; }
    int CurrentPage { get; }
    int ItemCount { get; }
    bool HasItems { get; }
    bool HasError { get; }
    bool HasLoadMoreError { get; }
    bool ShowContent { get; }
    bool IsEmpty { get; }
    bool CanLoadMore { get; }
    bool ShowEndFooter { get; }
    string EndFooterText { get; }

    void Reset();
}

/// <summary>
/// Holds paginated search results, loading/error states, and a 100-item cap for one search category tab.
/// </summary>
public sealed partial class SearchCategoryTabState<TItem> : ViewModelBase, ISearchCategoryTabState
{
    public const int MaxItems = 100;

    public ObservableCollection<TItem> Items { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(CanLoadMore))]
    [NotifyPropertyChangedFor(nameof(ShowEndFooter))]
    public partial bool IsInitialized { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowContent))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(CanLoadMore))]
    [NotifyPropertyChangedFor(nameof(ShowEndFooter))]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanLoadMore))]
    [NotifyPropertyChangedFor(nameof(ShowEndFooter))]
    public partial bool IsLoadingMore { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanLoadMore))]
    [NotifyPropertyChangedFor(nameof(ShowEndFooter))]
    public partial bool HasMore { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanLoadMore))]
    [NotifyPropertyChangedFor(nameof(ShowEndFooter))]
    [NotifyPropertyChangedFor(nameof(EndFooterText))]
    public partial bool ReachedItemLimit { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(ShowContent))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(CanLoadMore))]
    [NotifyPropertyChangedFor(nameof(ShowEndFooter))]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLoadMoreError))]
    [NotifyPropertyChangedFor(nameof(CanLoadMore))]
    [NotifyPropertyChangedFor(nameof(ShowEndFooter))]
    public partial string? LoadMoreErrorMessage { get; set; }

    [ObservableProperty]
    public partial bool NeedsLogin { get; set; }

    [ObservableProperty]
    public partial int CurrentPage { get; set; }

    [ObservableProperty]
    public partial int TotalCount { get; set; }

    public int ItemCount => Items.Count;
    public bool HasItems => Items.Count > 0;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasLoadMoreError => !string.IsNullOrWhiteSpace(LoadMoreErrorMessage);
    public bool ShowContent => !IsLoading && !HasError && HasItems;
    public bool IsEmpty => IsInitialized && !IsLoading && !HasError && !HasItems;
    public bool CanLoadMore => IsInitialized
        && !IsLoading
        && !IsLoadingMore
        && !HasError
        && !HasLoadMoreError
        && HasMore
        && Items.Count < MaxItems;
    public bool ShowEndFooter => IsInitialized
        && !IsLoading
        && !HasError
        && !IsLoadingMore
        && !HasLoadMoreError
        && HasItems
        && ReachedItemLimit;
    public string EndFooterText => ReachedItemLimit
        ? $"最多展示 {MaxItems} 条搜索结果"
        : string.Empty;

    public void Reset()
    {
        Items.Clear();
        IsInitialized = false;
        IsLoading = false;
        IsLoadingMore = false;
        HasMore = false;
        ReachedItemLimit = false;
        ErrorMessage = null;
        LoadMoreErrorMessage = null;
        NeedsLogin = false;
        CurrentPage = 0;
        TotalCount = 0;
        NotifyCollectionStateChanged();
    }

    public void AppendPage(SearchPageResult<TItem> pageResult)
    {
        ArgumentNullException.ThrowIfNull(pageResult);

        int remaining = Math.Max(0, MaxItems - Items.Count);
        bool truncatedByLimit = pageResult.Items.Count > remaining;
        int addedCount = 0;
        foreach (TItem item in pageResult.Items)
        {
            if (addedCount >= remaining)
            {
                break;
            }

            Items.Add(item);
            addedCount++;
        }

        CurrentPage = pageResult.Page;
        TotalCount = pageResult.Total;
        IsInitialized = true;
        ErrorMessage = null;
        LoadMoreErrorMessage = null;
        NeedsLogin = false;

        if (Items.Count >= MaxItems)
        {
            ReachedItemLimit = truncatedByLimit || pageResult.HasMore;
            HasMore = false;
        }
        else
        {
            ReachedItemLimit = false;
            HasMore = pageResult.HasMore && addedCount > 0;
        }

        NotifyCollectionStateChanged();
    }

    private void NotifyCollectionStateChanged()
    {
        OnPropertyChanged(nameof(ItemCount));
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(ShowContent));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(CanLoadMore));
        OnPropertyChanged(nameof(ShowEndFooter));
    }
}
