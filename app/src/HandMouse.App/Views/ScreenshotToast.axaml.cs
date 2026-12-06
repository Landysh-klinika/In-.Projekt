using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using HandMouse.App.Platform;

namespace HandMouse.App.Views;

/// <summary>
/// Short notification with the screenshot's thumbnail (REQ §5.1, ADR 0027): topmost, click-through,
/// next to the overlay indicator's corner, closes itself after <see cref="ShownFor"/>.
/// </summary>
public partial class ScreenshotToast : Window
{
    public static readonly TimeSpan ShownFor = TimeSpan.FromSeconds(4);
    private const int MarginPx = 16;
    private const int OverlayGapPx = 80; // keep clear of the indicator in the same corner

    public ScreenshotToast()
    {
        InitializeComponent();
    }

    public ScreenshotToast(Bitmap thumbnail, string caption, string fileName, string corner)
        : this()
    {
        Thumb.Source = thumbnail;
        Caption.Text = caption;
        FileName.Text = fileName;
        Opened += (_, _) =>
        {
            ClickThrough.Apply(this);
            Place(corner);
            DispatcherTimer.RunOnce(Close, ShownFor);
        };
        SizeChanged += (_, _) => Place(corner);
    }

    private void Place(string corner)
    {
        var screen = Screens.Primary ?? Screens.ScreenFromWindow(this);
        if (screen is null)
            return;
        var area = screen.WorkingArea;
        var w = (int)Math.Ceiling(Bounds.Width * screen.Scaling);
        var h = (int)Math.Ceiling(Bounds.Height * screen.Scaling);
        var left = corner.EndsWith("Left", StringComparison.Ordinal);
        var top = corner.StartsWith("Top", StringComparison.Ordinal);
        var x = left ? area.X + MarginPx : area.Right - w - MarginPx;
        var y = top ? area.Y + MarginPx + OverlayGapPx : area.Bottom - h - MarginPx - OverlayGapPx;
        Position = new PixelPoint(x, y);
    }
}
