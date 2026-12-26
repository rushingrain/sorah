using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sorah.Models;

namespace Sorah.ViewModels;

/// <summary>
/// Reusable ViewModel for multi-column, fixed-row responsive track grid sections
/// with bounded pagination and zero-blank last-page fill.
/// </summary>
public partial class TrackGridSectionViewModel : ViewModelBase
{
    private readonly int _rows;
    private int _pageIndex;

    public TrackGridSectionViewModel(int rows = 3)
    {
        _rows = Math.Max(1, rows);
    }

    [ObservableProperty]
    public partial int Columns { get; set; } = 2;

    private int PageSize => Columns * _rows;

    private int TotalPages => Items.Count == 0
        ? 1
        : Math.Max(1, (int)Math.Ceiling((double)Items.Count / PageSize));

    public bool CanPreviousPage => _pageIndex > 0;
    public bool CanNextPage => _pageIndex < TotalPages - 1;

    public ObservableCollection<TrackItem> Items { get; } = [];
    public ObservableCollection<TrackItem> VisibleItems { get; } = [];

    public void SetItems(IEnumerable<TrackItem> items)
    {
        Items.Clear();
        foreach (var item in items)
        {
            Items.Add(item);
        }

        _pageIndex = 0;
        RefreshVisibleItems();
    }

    public void ClearPlayingState()
    {
        foreach (var item in Items)
        {
            item.IsPlaying = false;
        }
    }

    public void UpdateLayout(double availableWidth)
    {
        if (availableWidth <= 100)
        {
            return;
        }

        var cols = availableWidth switch
        {
            < 1080 => 2,
            < 1450 => 3,
            < 1820 => 4,
            _ => 5
        };

        if (cols != Columns || VisibleItems.Count != Math.Min(Items.Count, cols * _rows))
        {
            Columns = cols;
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
            var pageSize = Math.Min(PageSize, Items.Count);
            var start = Items.Count <= pageSize
                ? 0
                : Math.Min(_pageIndex * pageSize, Items.Count - pageSize);

            for (var i = 0; i < pageSize; i++)
            {
                var index = (start + i) % Items.Count;
                VisibleItems.Add(Items[index]);
            }
        }

        OnPropertyChanged(nameof(CanPreviousPage));
        OnPropertyChanged(nameof(CanNextPage));
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
    }
}
