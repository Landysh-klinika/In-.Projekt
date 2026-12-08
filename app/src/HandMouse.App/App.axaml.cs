using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using HandMouse.App.Platform;
using HandMouse.App.Services;
using HandMouse.App.Viewers;
using HandMouse.App.ViewModels;
using HandMouse.App.Views;
using HandMouse.Core.Service;
using HandMouse.Core.Settings;

namespace HandMouse.App;

public partial class App : Application
{
    private AppController? _controller;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && !Design.IsDesignMode)
        {
            // The overlay indicator is a window too: the app ends with the main window, not the last one.
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            var settings = SettingsService.Load(new SettingsStore(SettingsStore.DefaultPath));

            // The gesture service: bundled next to the app or, in development, from the source tree.
            var command = ServiceLocator.Find(AppContext.BaseDirectory);
            var logFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HandMouse", "logs", "service.log");
            var launcher = command is null ? null : new ProcessServiceLauncher(command, logFile);
            var current = settings.Current;
            var service = new ServiceSupervisor(launcher, new WebSocketServiceConnector(), current.ToServiceConfig(), current.RecognitionEnabled)
            {
                Port = current.ServicePort,
            };

            var controller = _controller = new AppController(settings, service, GlobalHotkeyFactory.Create());
            controller.Start();

            var thumbnails = new ThumbnailService(ThumbnailService.DefaultDirectory);
            Task.Run(thumbnails.Trim); // keep the cache under its limit (ADR 0024)
            var screenshots = new ScreenshotService(settings, controller);
            desktop.MainWindow = new MainWindow(
                new MainWindowViewModel(controller, thumbnails, screenshots.TakeAsync),
                () => new SettingsViewModel(controller));
            var overlay = new OverlayWindow(settings) { DataContext = new OverlayViewModel(controller) };
            screenshots.MainWindow = desktop.MainWindow;
            screenshots.Overlay = overlay;
            desktop.MainWindow.Opened += (_, _) =>
            {
                overlay.Show();
                _ = Vlc.LoadAsync(); // warm up the media player in the background (ADR 0041)
            };
            desktop.Exit += (_, _) =>
            {
                overlay.Close();
                Stop();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void Stop()
    {
        // Unregisters the hotkey and closes the service's stdin: it releases the camera and exits (ADR 0020).
        var controller = _controller;
        _controller = null;
        if (controller is not null)
            Task.Run(async () => await controller.DisposeAsync()).Wait(TimeSpan.FromSeconds(5));
    }
}
