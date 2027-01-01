using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sorah.ViewModels;
using Sorah.Views.Controls;

namespace Sorah.Views;

public partial class MainWindow : Window
{
    private bool _suppressSearchRefocusOnActivate;

    public MainWindow()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, OnWindowPointerPressed, RoutingStrategies.Tunnel);
        Activated += OnWindowActivated;
        Deactivated += OnWindowDeactivated;
        SizeChanged += OnWindowSizeChanged;

        TopBar.SearchOpenRequested += (_, _) => OpenSearchOverlay();
        TopBar.SearchCloseRequested += (_, _) =>
        {
            CloseSearchOverlay();
            ClearInputFocus();
        };
        TopBar.AccountToggleRequested += (_, _) => ToggleAccountOverlay();
    }

    private void OnWindowActivated(object? sender, EventArgs e)
    {
        if (!_suppressSearchRefocusOnActivate)
        {
            return;
        }

        _suppressSearchRefocusOnActivate = false;
        if (TopBar.IsSearchBoxFocused)
        {
            CloseSearchOverlay();
            ClearInputFocus();
        }
    }

    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        if (TopBar.IsSearchBoxFocused || SearchPopupBorder.Classes.Contains("open"))
        {
            _suppressSearchRefocusOnActivate = true;
            CloseSearchOverlay();
            ClearInputFocus();
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (!IsActive)
            {
                BottomPlayerBar.CloseVolumePopupImmediately();
            }
        }, DispatcherPriority.Background);
    }

    private void ClearInputFocus()
    {
        if (FocusManager?.GetFocusedElement() is not null && !ReferenceEquals(FocusManager.GetFocusedElement(), RootLayout))
        {
            RootLayout.Focus(NavigationMethod.Unspecified);
        }
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (SearchPopupBorder.Classes.Contains("open"))
        {
            PositionSearchOverlay();
        }

        if (AccountPopupBorder.Classes.Contains("open"))
        {
            PositionAccountOverlay();
        }
    }

    private void OpenSearchOverlay()
    {
        CloseAccountOverlay();
        PositionSearchOverlay();
        SearchPopupBorder.IsHitTestVisible = true;
        SearchPopupBorder.Classes.Set("open", true);
    }

    private void CloseSearchOverlay()
    {
        SearchPopupBorder.Classes.Set("open", false);
        SearchPopupBorder.IsHitTestVisible = false;
    }

    private void ToggleAccountOverlay()
    {
        if (AccountPopupBorder.Classes.Contains("open"))
        {
            CloseAccountOverlay();
        }
        else
        {
            CloseSearchOverlay();
            PositionAccountOverlay();
            AccountPopupBorder.IsHitTestVisible = true;
            AccountPopupBorder.Classes.Set("open", true);
        }
    }

    private void CloseAccountOverlay()
    {
        AccountPopupBorder.Classes.Set("open", false);
        AccountPopupBorder.IsHitTestVisible = false;
    }

    private void PositionSearchOverlay()
    {
        var pos = TopBar.SearchAnchor.TranslatePoint(new Point(0, 0), this);
        if (pos is null)
        {
            return;
        }

        var left = Math.Clamp(pos.Value.X - 28, 12, Math.Max(12, Bounds.Width - 312));
        SearchPopupBorder.Margin = new Thickness(left, 82, 0, 0);
    }

    private void PositionAccountOverlay()
    {
        var pos = TopBar.AccountAnchor.TranslatePoint(new Point(TopBar.AccountAnchor.Bounds.Width, 0), this);
        if (pos is null)
        {
            return;
        }

        var left = Math.Clamp(pos.Value.X - 244, 12, Math.Max(12, Bounds.Width - 256));
        AccountPopupBorder.Margin = new Thickness(left, 82, 0, 0);
    }

    private void OnSearchSuggestionClicked(object? sender, RoutedEventArgs e)
    {
        CloseSearchOverlay();
        ClearInputFocus();
    }

    private void OnAccountMenuItemClicked(object? sender, RoutedEventArgs e)
    {
        CloseAccountOverlay();
    }

    private void OnWindowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var source = e.Source as Control;

        if (DataContext is MainViewModel { IsQueueDrawerOpen: true } vm)
        {
            var insideDrawer = source?.FindAncestorOfType<QueueDrawerView>() is not null;
            if (!insideDrawer)
            {
                vm.IsQueueDrawerOpen = false;
                ClearInputFocus();
                e.Handled = true;
                return;
            }
        }

        if (AccountPopupBorder.Classes.Contains("open"))
        {
            var insideAccountTrigger = source?.FindAncestorOfType<Button>()?.Name == "AccountTriggerButton";
            var insideAccountCard = IsInsideNamedBorder(source, "AccountPopupBorder");
            if (!insideAccountTrigger && !insideAccountCard)
            {
                CloseAccountOverlay();
            }
        }

        var insideSearchBox = source?.FindAncestorOfType<TextBox>()?.Name == "SearchBox";
        var insideSearchCard = IsInsideNamedBorder(source, "SearchPopupBorder");

        if (SearchPopupBorder.Classes.Contains("open") && !insideSearchBox && !insideSearchCard)
        {
            CloseSearchOverlay();
        }

        if (source?.FindAncestorOfType<TextBox>() is not null)
        {
            return;
        }

        ClearInputFocus();
    }

    private static bool IsInsideNamedBorder(Control? control, string borderName)
    {
        while (control is not null)
        {
            if (control is Border b && b.Name == borderName)
            {
                return true;
            }

            control = control.Parent as Control;
        }

        return false;
    }
}
