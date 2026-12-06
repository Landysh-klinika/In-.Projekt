using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using HandMouse.App.Localization;
using HandMouse.App.Platform;
using HandMouse.App.Views;
using HandMouse.Core.Screenshots;
using HandMouse.Core.Settings;

namespace HandMouse.App.Services;

/// <summary>
/// "Heart" gesture: a PNG of the screen the main window is on, saved to the screenshot folder with
/// date and time in the name, then a notification with a thumbnail (REQ §5.1, ADR 0027). The overlay
/// indicator is hidden during the capture so it is not in the picture.
/// </summary>
public sealed class ScreenshotService(SettingsService settings, AppController app)
{
    private bool _busy;

    /// <summary>Main window (to find its screen) and the overlay (hidden during the capture).</summary>
    public Window? MainWindow { get; set; }

    public Window? Overlay { get; set; }

    public async Task TakeAsync()
    {
        if (_busy || MainWindow is null)
            return;
        _busy = true;
        var loc = Localizer.Instance;
        try
        {
            var screen = MainWindow.Screens.ScreenFromWindow(MainWindow) ?? MainWindow.Screens.Primary;
            if (screen is null || !ScreenCapture.IsSupported)
            {
                app.ShowNotice(loc.Get("Screenshot_Failed"));
                return;
            }

            var overlayWasVisible = Overlay?.IsVisible == true;
            Overlay?.Hide();
            await Task.Delay(150); // let the compositor remove the overlay from the screen
            var bitmap = await Task.Run(() => ScreenCapture.Capture(screen.Bounds));
            if (overlayWasVisible)
                Overlay?.Show();
            if (bitmap is null)
            {
                app.ShowNotice(loc.Get("Screenshot_Failed"));
                return;
            }

            var folder = settings.Current.ResolvedScreenshotFolder;
            var path = await Task.Run(() =>
            {
                Directory.CreateDirectory(folder);
                var file = ScreenshotNaming.NewPath(folder, DateTime.Now);
                bitmap.Save(file, new PngBitmapEncoderOptions());
                return file;
            });
            new ScreenshotToast(bitmap, loc.Get("Screenshot_Saved"), Path.GetFileName(path), settings.Current.OverlayCorner).Show();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            app.ShowNotice(loc.Get("Screenshot_Failed"));
        }
        finally
        {
            _busy = false;
        }
    }
}
