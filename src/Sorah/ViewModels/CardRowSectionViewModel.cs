using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Sorah.ViewModels;

/// <summary>
/// Reusable single-row responsive card carousel ViewModel with uniform card sizing
/// and bounded pagination (fewer items than a full page keep uniform size with trailing whitespace).
/// </summary>
public partial class CardRowSectionViewModel<TItem> : ViewModelBase
{
    private readonly double _targetWidth;
    private readonly double _minWidth;
    private readonly double _maxWidth;
    private readonly double _gap;
    private readonly double _aspectRatio;
    private readonly int _minPageSize;
    private readonly int _maxPageSize;
    private readonly int _baseColumns;
    private double _lastAvailableWidth;
    private int _pageIndex;

    public CardRowSectionViewModel(
        double targetWidth = 112.0,
        double minWidth = 104.0,
        double maxWidth = 156.0,
        double gap = 14.0,
        double aspectRatio = 1.0,
        int minPageSize = 5,
        int maxPageSize = 10,
        int? baseColumns = null)
    {
        _targetWidth = targetWidth;
        _minWidth = minWidth;
        _maxWidth = maxWidth;
        _gap = gap;
        _aspectRatio = aspectRatio > 0 ? aspectRatio : 1.0;
        _minPageSize = Math.Max(1, minPageSize);
        _maxPageSize = Math.Max(_minPageSize, maxPageSize);
        _baseColumns = Math.Clamp(baseColumns ?? _minPageSize, _minPageSize, _maxPageSize);

        PageSize = _minPageSize;
        CardWidth = _targetWidth;
    }

    [ObservableProperty]
    public partial int PageSize { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CardHeight))]
    public partial double CardWidth { get; set; }

    public double CardHeight => Math.Floor(CardWidth / _aspectRatio);

    private int TotalPages => Items.Count == 0
        ? 1
        : Math.Max(1, (int)Math.Ceiling((double)Items.Count / PageSize));

    public bool HasItems => Items.Count > 0;
    public bool CanPreviousPage => _pageIndex > 0;
    public bool CanNextPage => _pageIndex < TotalPages - 1;

    public ObservableCollection<TItem> Items { get; } = [];
    public ObservableCollection<TItem> VisibleItems { get; } = [];

    public void SetItems(IEnumerable<TItem> items)
    {
        Items.Clear();
        foreach (TItem item in items)
        {
            Items.Add(item);
        }

        _pageIndex = 0;
        OnPropertyChanged(nameof(HasItems));
        if (_lastAvailableWidth > 100)
        {
            RecalculateLayout(_lastAvailableWidth, forceRefresh: true);
        }
        else
        {
            RefreshVisibleItems();
        }
    }

    public void UpdateLayout(double availableWidth)
    {
        RecalculateLayout(availableWidth, forceRefresh: false);
    }

    private void RecalculateLayout(double availableWidth, bool forceRefresh)
    {
        if (availableWidth <= 100)
        {
            return;
        }

        _lastAvailableWidth = availableWidth;

        double growthRatio = Math.Clamp((availableWidth - 750.0) / 900.0, 0.0, 1.0);
        double adaptiveTarget = _targetWidth + ((_maxWidth - _targetWidth) * 0.85 * growthRatio);

        int fullPageSize = Math.Clamp(
            (int)Math.Floor((availableWidth + _gap) / (adaptiveTarget + _gap)),
            _minPageSize,
            _maxPageSize);

        while (fullPageSize < _maxPageSize && (availableWidth - (_gap * (fullPageSize - 1))) / fullPageSize > _maxWidth)
        {
            fullPageSize++;
        }

        while (fullPageSize > _minPageSize && (availableWidth - (_gap * (fullPageSize - 1))) / fullPageSize < _minWidth)
        {
            fullPageSize--;
        }

        int minSizingColumns = Math.Min(fullPageSize, _baseColumns);
        int sizingColumns = Items.Count > 0
            ? Math.Clamp(Items.Count, minSizingColumns, fullPageSize)
            : minSizingColumns;

        double cardWidth = Math.Floor(
            Math.Clamp((availableWidth - (_gap * (sizingColumns - 1))) / sizingColumns, _minWidth, _maxWidth));

        if (Math.Abs(cardWidth - CardWidth) > 0.01)
        {
            CardWidth = cardWidth;
        }

        int expectedVisible = Math.Min(fullPageSize, Items.Count);
        if (forceRefresh || fullPageSize != PageSize || VisibleItems.Count != expectedVisible)
        {
            PageSize = fullPageSize;
            RefreshVisibleItems();
        }
    }

    [RelayCommand(CanExecute = nameof(CanNextPage))]
    private void NextPage()
    {
        if (_pageIndex >= TotalPages - 1)
        {
            return;
        }

        _pageIndex++;
        RefreshVisibleItems();
    }

    [RelayCommand(CanExecute = nameof(CanPreviousPage))]
    private void PreviousPage()
    {
        if (_pageIndex <= 0)
        {
            return;
        }

        _pageIndex--;
        RefreshVisibleItems();
    }

    public void RefreshVisibleItems()
    {
        _pageIndex = Math.Clamp(_pageIndex, 0, TotalPages - 1);

        VisibleItems.Clear();
        if (Items.Count > 0)
        {
            int visibleCount = Math.Min(PageSize, Items.Count);
            int start = Items.Count <= visibleCount
                ? 0
                : Math.Min(_pageIndex * PageSize, Items.Count - visibleCount);

            for (int i = 0; i < visibleCount; i++)
            {
                VisibleItems.Add(Items[start + i]);
            }
        }

        OnPropertyChanged(nameof(CanPreviousPage));
        OnPropertyChanged(nameof(CanNextPage));
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
    }
}
