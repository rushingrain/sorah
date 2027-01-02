using System;
using System.Net.Http;
using AsyncImageLoader.Core.Caching;
using AsyncImageLoader.Core.Pipeline;
using AsyncImageLoader.Core.Sources;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using KuGouMusic.Sdk;
using KuGouMusic.Sdk.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sorah.Services;
using Sorah.ViewModels;
using Sorah.Views;

namespace Sorah;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var imageLoader = ImageLoaderPipelineBuilder
                .RamCached(new MemoryImageCacheOptions
                {
                    MaxItems = 80,
                    SlidingExpiration = TimeSpan.FromMinutes(3),
                })
                .UseByteCache(new BoundedMemoryImageByteCache())
                .UseDecoder(new DownsamplingBitmapDecoder())
                .UseHttpClient(new HttpClient(new HttpsUpgradeImageHandler(new SocketsHttpHandler())), disposeHttpClient: true)
                .UseSourceResolver(new CompositeImageSourceResolver(
                    new DataUriImageSourceResolver(),
                    new FileImageSourceResolver(),
                    new AvaloniaAssetSourceResolver(),
                    new StorageImageSourceResolver()))
                .Build();
            AsyncImageLoader.ImageLoader.AsyncImageLoader = imageLoader;

            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
            desktop.MainWindow = new MainWindow
            {
                DataContext = mainViewModel,
            };

            var accountService = _serviceProvider.GetRequiredService<IAccountService>();
            _ = accountService.InitializeAsync();

            desktop.Exit += (_, _) =>
            {
                _serviceProvider?.Dispose();
                _serviceProvider = null;

                if (imageLoader is IDisposable disposableLoader)
                {
                    disposableLoader.Dispose();
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(new KuGouClientOptions
        {
            Platform = KuGouPlatform.Lite,
        });
        services.AddSingleton<KuGouClient>();
        services.AddSingleton<ISessionStore, FileSessionStore>();
        services.AddSingleton<IAccountService, AccountService>();
        services.AddSingleton<IMusicSearchService, MusicSearchService>();
        services.AddSingleton<LoginDialogViewModel>();
        services.AddSingleton<SearchPageViewModel>();
        services.AddSingleton<MainViewModel>();
    }
}
