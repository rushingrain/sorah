using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using Sorah.ViewModels;

namespace Sorah.Views.Controls;

public partial class BottomPlayerBarView : UserControl
{
    private readonly DispatcherTimer _volumeCloseTimer;

    public BottomPlayerBarView()
    {
        InitializeComponent();
        _volumeCloseTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(180)
        };
        _volumeCloseTimer.Tick += (_, _) =>
        {
            _volumeCloseTimer.Stop();
            VolumePopup.IsOpen = false;
        };
    }

    public void CloseVolumePopupImmediately()
    {
        _volumeCloseTimer.Stop();
        VolumePopup.IsOpen = false;
    }

    private void OnProgressHoverEntered(object? sender, PointerEventArgs e)
    {
        if (DataContext is MainViewModel { IsImmersivePlayerOpen: true })
        {
            return;
        }

        ProgressTopShadow.IsVisible = true;
        HoverTimePill.IsVisible = true;
        UpdateHoverTimePillPosition();
        Dispatcher.UIThread.Post(UpdateHoverTimePillPosition, DispatcherPriority.Render);
    }

    private void OnProgressHoverExited(object? sender, PointerEventArgs e)
    {
        ProgressTopShadow.IsVisible = false;
        HoverTimePill.IsVisible = false;
    }

    private void OnProgressValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (HoverTimePill.IsVisible)
        {
            UpdateHoverTimePillPosition();
        }
    }

    private void OnProgressHostSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (HoverTimePill.IsVisible)
        {
            UpdateHoverTimePillPosition();
        }
    }

    private void UpdateHoverTimePillPosition()
    {
        var hostWidth = ProgressHost.Bounds.Width;
        if (hostWidth <= 0)
        {
            return;
        }

        var pillWidth = HoverTimePill.Bounds.Width > 0 ? HoverTimePill.Bounds.Width : 92;
        var ratio = Math.Clamp(ProgressSlider.Value / 100.0, 0.0, 1.0);
        var anchorX = ratio * hostWidth;
        var maxLeft = Math.Max(8, hostWidth - pillWidth - 8);
        var left = Math.Clamp(anchorX - pillWidth / 2.0, 8, maxLeft);

        HoverTimePill.Margin = new Thickness(left, -42, 0, 0);
    }

    private void OnVolumeHoverEntered(object? sender, PointerEventArgs e)
    {
        _volumeCloseTimer.Stop();
        VolumePopup.IsOpen = true;
    }

    private void OnVolumeHoverExited(object? sender, PointerEventArgs e)
    {
        _volumeCloseTimer.Stop();
        _volumeCloseTimer.Start();
    }
}
