using System.IO;
using System.Windows;
using System.Windows.Threading;
using kunsvideo.App.Services;
using kunsvideo.App.ViewModels;
using kunsvideo.App.Views;
using kunsvideo.Core.Abstractions;
using kunsvideo.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace kunsvideo.App;

/// <summary>
/// Application entry point configuring Serilog, themes, localization, and dependency injection.
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ConfigureLogging();

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;

        var settingsService = new JsonSettingsService();
        var initialSettings = settingsService.Load();
        ThemeAndLanguageService.ApplyTheme(initialSettings.Theme);
        ThemeAndLanguageService.ApplyLanguage(initialSettings.Language);

        var services = new ServiceCollection();
        services.AddSingleton<ISettingsService>(settingsService);
        services.AddSingleton<IRecorderService, ScreenRecorderService>();
        services.AddSingleton<IMediaPostProcessor, FfmpegMediaPostProcessor>();
        services.AddSingleton<Action<Action>>(sp => action =>
        {
            if (Dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                Dispatcher.InvokeAsync(action);
            }
        });
        services.AddSingleton<Func<Task<bool>>>(sp => () =>
        {
            var countdown = new CountdownWindow();
            return countdown.RunCountdownAsync(3);
        });
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        _serviceProvider = services.BuildServiceProvider();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }

    private static void ConfigureLogging()
    {
        var logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "kunsvideo",
            "logs");

        Directory.CreateDirectory(logDirectory);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Debug()
            .WriteTo.File(
                Path.Combine(logDirectory, "kunsvideo-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14)
            .CreateLogger();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unhandled UI dispatcher exception.");
    }

    private void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            Log.Fatal(ex, "Unhandled AppDomain exception (IsTerminating={IsTerminating}).", e.IsTerminating);
        }
    }
}
