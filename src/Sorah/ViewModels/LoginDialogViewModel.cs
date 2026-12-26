using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KuGouMusic.Sdk.Models.Auth;
using Sorah.Services;

namespace Sorah.ViewModels;

/// <summary>
/// ViewModel for the QR-code login modal dialog.
/// </summary>
public partial class LoginDialogViewModel : ViewModelBase
{
    private const string DefaultStatusText = "使用「酷狗音乐概念版 APP」扫码登录";
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private readonly IAccountService _accountService;
    private CancellationTokenSource? _pollingCts;

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial string? QrCodeImageUrl { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial bool IsExpired { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; } = DefaultStatusText;

    public LoginDialogViewModel(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [RelayCommand]
    public async Task OpenAsync()
    {
        IsOpen = true;
        await RefreshQrCodeAsync();
    }

    [RelayCommand]
    public async Task RefreshQrCodeAsync()
    {
        CancelPolling();

        var cts = new CancellationTokenSource();
        _pollingCts = cts;
        CancellationToken token = cts.Token;

        IsLoading = true;
        IsExpired = false;
        ErrorMessage = null;
        QrCodeImageUrl = null;
        StatusText = "正在生成二维码...";

        try
        {
            QrCodeKeyResult keyResult = await _accountService.CreateQrCodeAsync(token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(keyResult.QrcodeImageUrl))
            {
                ErrorMessage = "未能获取登录二维码，请重试";
                StatusText = "二维码生成失败";
                return;
            }

            QrCodeImageUrl = keyResult.QrcodeImageUrl;
            StatusText = DefaultStatusText;
            IsLoading = false;

            await PollQrCodeStatusAsync(keyResult.Key, token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
            {
                ErrorMessage = $"获取二维码失败：{ex.Message}";
                StatusText = "请检查网络后重试";
            }
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                IsLoading = false;
            }
        }
    }

    [RelayCommand]
    public void Close()
    {
        CancelPolling();
        IsOpen = false;
        IsLoading = false;
        IsExpired = false;
        ErrorMessage = null;
        QrCodeImageUrl = null;
        StatusText = DefaultStatusText;
    }

    private async Task PollQrCodeStatusAsync(string qrCodeKey, CancellationToken token)
    {
        using var timer = new PeriodicTimer(PollInterval);
        while (await timer.WaitForNextTickAsync(token))
        {
            QrCodeCheckResult checkResult;
            try
            {
                checkResult = await _accountService.CheckQrCodeAsync(qrCodeKey, token);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Transient polling failure; continue waiting for next tick.
                continue;
            }

            if (checkResult.Status == QrCodeLoginStatus.Expired)
            {
                IsExpired = true;
                StatusText = "二维码已过期，请点击刷新";
                return;
            }

            if (checkResult.Status == QrCodeLoginStatus.Confirmed)
            {
                Close();
                return;
            }
        }
    }

    private void CancelPolling()
    {
        _pollingCts?.Cancel();
        _pollingCts?.Dispose();
        _pollingCts = null;
    }
}
