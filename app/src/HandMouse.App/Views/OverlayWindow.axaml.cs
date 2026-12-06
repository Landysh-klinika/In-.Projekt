using System;
using Avalonia;
using Avalonia.Controls;
using HandMouse.App.Platform;
using HandMouse.Core.Settings;

namespace HandMouse.App.Views;

/// <summary>
/// Recognition indicator: a small topmost, click-through window in a screen corner (ADR 0009, 0022).
/// </summary>
public partial class OverlayWindow : Window
{
    private const int MarginPx = 16;
    private readonly SettingsService? _settings;

    public OverlayWindow()
    {
        InitializeComponent();
    }

    public OverlayWindow(SettingsService settings)
        : this()
    {
        _settings = settings;
        settings.Changed += (old, updated) =>
        {
            if (old.OverlayCorner != updated.OverlayCorner)
                Avalonia.Threading.Dispatcher.UIThread.Post(PlaceInCorner);
        };
        Opened += (_, _) =>
        {
            ClickThrough.Apply(this);
            PlaceInCorner();
        };
        SizeChanged += (_, _) => PlaceInCorner();
    }

    private void PlaceInCorner()
    {
        var screen = Screens.Primary ?? Screens.ScreenFromWindow(this);
        if (screen is null)
            return;
        var area = screen.WorkingArea;
        var scale = screen.Scaling;
        var width = (int)Math.Ceiling(Bounds.Width * scale);
        var height = (int)Math.Ceiling(Bounds.Height * scale);
        var corner = _settings?.Current.OverlayCorner ?? "BottomRight";
        var x = corner.EndsWith("Left", StringComparison.Ordinal) ? area.X + MarginPx : area.Right - width - MarginPx;
        var y = corner.StartsWith("Top", StringComparison.Ordinal) ? area.Y + MarginPx : area.Bottom - height - MarginPx;
        Position = new PixelPoint(x, y);
    }
}
