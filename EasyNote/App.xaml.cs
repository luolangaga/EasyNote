using EasyNote.Dialogs;
using EasyNote.Services;
using EasyNote.Services.UI;
using EasyNote.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace EasyNote;

public partial class App : Application
{
    private Window? _window;

    public static IServiceProvider Services { get; private set; } = null!;

    public MainWindow MainWindowRef => (MainWindow)_window!;

    public App()
    {
        UnhandledException += OnUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        InitializeComponent();

        var services = new ServiceCollection();
        services.AddSingleton<INoteService, NoteService>();
        services.AddSingleton<IMarkdownService, MarkdownService>();
        services.AddSingleton<IImagePickerService, ImagePickerService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<ITrayService, TrayService>();
        services.AddSingleton<IExportService, ExportService>();
        services.AddTransient<MainViewModel>();
        Services = services.BuildServiceProvider();

        try
        {
            var theme = Services.GetRequiredService<ISettingsService>().Settings.AppTheme;
            Pages.SettingsPage.ApplyTheme(theme);
        }
        catch { }
    }

    private async void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        await ShowCrashDialogAsync(e.Exception);
    }

    private void OnDomainUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EasyNote] DOMAIN UNHANDLED: {ex}");
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        e.SetObserved();
        System.Diagnostics.Debug.WriteLine($"[EasyNote] UNOBSERVED TASK: {e.Exception}");
    }

    private async Task ShowCrashDialogAsync(Exception ex)
    {
        try
        {
            if (_window?.Content?.XamlRoot is not null)
            {
                await CrashDialog.ShowAsync(_window.Content.XamlRoot, ex);
            }
        }
        catch { }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Activate();

        TrayService.Log("OnLaunched: window activated");

        var dq = _window!.DispatcherQueue;
        TrayService.Log($"OnLaunched: dq={dq != null}");

        dq?.TryEnqueue(
            Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
            InitializeTray);
    }

    private void InitializeTray()
    {
        TrayService.Log("InitializeTray: starting");
        try
        {
            var settingsService = Services.GetRequiredService<ISettingsService>();
            TrayService.Log($"InitializeTray: MinimizeToTray={settingsService.Settings.MinimizeToTray}");

            if (!settingsService.Settings.MinimizeToTray) return;

            var trayService = Services.GetRequiredService<ITrayService>();
            trayService.Initialize(_window!);
            trayService.RegisterHotKey();

            TrayService.Log("InitializeTray: tray+hotkey registered");

            if (settingsService.Settings.AutoStart)
                trayService.UpdateAutoStart(true);
        }
        catch (Exception ex)
        {
            TrayService.Log($"InitializeTray FAILED: {ex}");
        }
    }
}