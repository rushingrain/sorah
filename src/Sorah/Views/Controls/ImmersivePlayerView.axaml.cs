using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Sorah.Models;

namespace Sorah.Views.Controls;

public partial class ImmersivePlayerView : UserControl
{
    private readonly DispatcherTimer _seekOverlayHideTimer;
    private bool _hasInitialScrollSettled;
    private bool _isHoveringSeekPill;
    private Vector _lastScrollOffset;
    private LyricLine? _scrollFocusedLine;

    public ImmersivePlayerView()
    {
        InitializeComponent();

        _seekOverlayHideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1800)
        };
        _seekOverlayHideTimer.Tick += (_, _) =>
        {
            _seekOverlayHideTimer.Stop();
            if (!_isHoveringSeekPill)
            {
                HideSeekPointerOverlay();
            }
        };

        LyricsViewport.SizeChanged += (_, _) => UpdateSeekPointerVerticalPosition();
    }

    private void OnDragSurfacePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (e.Source is Control source)
        {
            for (var current = source; current is not null; current = current.Parent as Control)
            {
                if (current is Button)
                {
                    return;
                }
            }
        }

        if (TopLevel.GetTopLevel(this) is Window window)
        {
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
    }

    private void OnLyricsScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        var currentOffset = LyricsScrollViewer.Offset;
        if (!_hasInitialScrollSettled)
        {
            _hasInitialScrollSettled = true;
            _lastScrollOffset = currentOffset;
            return;
        }

        if (Math.Abs(currentOffset.Y - _lastScrollOffset.Y) < 0.5)
        {
            return;
        }

        _lastScrollOffset = currentOffset;
        UpdateSeekPointerVerticalPosition();
        UpdateSeekTargetLine();
        ShowSeekPointerOverlay();
    }

    private void UpdateSeekPointerVerticalPosition()
    {
        var viewportHeight = LyricsViewport.Bounds.Height;
        if (viewportHeight <= 0)
        {
            return;
        }

        var pointerY = Math.Round(viewportHeight * 0.38);
        SeekPointerOverlay.Margin = new Thickness(0, Math.Max(0, pointerY - 11), 0, 0);
    }

    private void UpdateSeekTargetLine()
    {
        var viewportHeight = LyricsViewport.Bounds.Height;
        if (viewportHeight <= 0)
        {
            return;
        }

        var pointerY = viewportHeight * 0.38;
        LyricLine? closestLine = null;
        var minDistance = double.MaxValue;

        for (var i = 0; i < LyricsItemsControl.ItemCount; i++)
        {
            if (LyricsItemsControl.ContainerFromIndex(i) is not Control container)
            {
                continue;
            }

            var topLeft = container.TranslatePoint(new Point(0, 0), LyricsViewport);
            if (topLeft is null)
            {
                continue;
            }

            var centerY = topLeft.Value.Y + container.Bounds.Height / 2.0;
            var distance = Math.Abs(centerY - pointerY);
            if (distance < minDistance && container.DataContext is LyricLine line)
            {
                minDistance = distance;
                closestLine = line;
            }
        }

        if (closestLine is not null)
        {
            if (_scrollFocusedLine is not null && _scrollFocusedLine != closestLine)
            {
                _scrollFocusedLine.IsScrollFocused = false;
            }

            _scrollFocusedLine = closestLine;
            _scrollFocusedLine.IsScrollFocused = true;
            SeekPreviewTimeText.Text = closestLine.TimeText;
        }
    }

    private void ShowSeekPointerOverlay()
    {
        SeekPointerOverlay.IsHitTestVisible = true;
        SeekPointerOverlay.Opacity = 1;
        _seekOverlayHideTimer.Stop();
        _seekOverlayHideTimer.Start();
    }

    private void HideSeekPointerOverlay()
    {
        SeekPointerOverlay.Opacity = 0;
        SeekPointerOverlay.IsHitTestVisible = false;
        if (_scrollFocusedLine is not null)
        {
            _scrollFocusedLine.IsScrollFocused = false;
            _scrollFocusedLine = null;
        }
    }

    private void OnSeekPillPointerEntered(object? sender, PointerEventArgs e)
    {
        _isHoveringSeekPill = true;
        _seekOverlayHideTimer.Stop();
    }

    private void OnSeekPillPointerExited(object? sender, PointerEventArgs e)
    {
        _isHoveringSeekPill = false;
        _seekOverlayHideTimer.Stop();
        _seekOverlayHideTimer.Start();
    }
}
