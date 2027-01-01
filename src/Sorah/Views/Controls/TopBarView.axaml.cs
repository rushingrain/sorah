using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Sorah.ViewModels;

namespace Sorah.Views.Controls;

public partial class TopBarView : UserControl
{
    public TopBarView()
    {
        InitializeComponent();
    }

    public Control SearchAnchor => SearchBox;
    public Control AccountAnchor => AccountTriggerButton;
    public bool IsSearchBoxFocused => SearchBox.IsFocused;

    public event EventHandler? SearchOpenRequested;
    public event EventHandler? SearchCloseRequested;
    public event EventHandler? AccountToggleRequested;

    private void OnDragSurfacePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (e.Source is Control source && source.FindAncestorOfType<Button>() is not null)
        {
            return;
        }

        if (e.Source is Control tbSource && tbSource.FindAncestorOfType<TextBox>() is not null)
        {
            return;
        }

        if (TopLevel.GetTopLevel(this) is not Window window)
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            window.WindowState = window.WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }
        else
        {
            window.BeginMoveDrag(e);
        }
    }

    private void OnSearchBoxGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.NavigationMethod is NavigationMethod.Pointer or NavigationMethod.Tab or NavigationMethod.Directional)
        {
            SearchOpenRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnSearchBoxPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        SearchOpenRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnSearchBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            TrySubmitSearch();
        }
        else if (e.Key == Key.Escape)
        {
            SearchCloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnSearchIconClicked(object? sender, RoutedEventArgs e)
    {
        TrySubmitSearch();
    }

    private void TrySubmitSearch()
    {
        if (DataContext is not MainViewModel vm || string.IsNullOrWhiteSpace(vm.SearchText))
        {
            return;
        }

        vm.SubmitSearchCommand.Execute(null);
        SearchCloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnAccountTriggerClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && !vm.IsLoggedIn)
        {
            vm.OpenLoginDialogCommand.Execute(null);
            return;
        }

        AccountToggleRequested?.Invoke(this, EventArgs.Empty);
    }
}
