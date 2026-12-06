using System;
using System.IO;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using HandMouse.App.Localization;
using HandMouse.App.Viewers;
using HandMouse.Core.Protocol;
using HandMouse.Core.Viewers;
using PDFtoImage;

namespace HandMouse.App.ViewModels.Viewers;

/// <summary>
/// PDF page by page (REQ §3.2, ADR 0025): swipes turn pages, the frame gesture zooms 50–400 % and
/// pans. Pages are rendered with PDFium (PDFtoImage) in the background and re-rendered sharper after
/// zooming in.
/// </summary>
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public sealed partial class PdfContentViewModel : ViewerContentViewModel
{
    private const int BaseWidth = 1400;
    private const int MaxWidth = 5600;

    private readonly byte[] _pdf;
    private readonly Localizer _loc = Localizer.Instance;
    private CancellationTokenSource _render = new();
    private int _renderedWidth;

    /// <summary>PDFium (PDFtoImage) is available on these desktop systems.</summary>
    [SupportedOSPlatformGuard("windows")]
    [SupportedOSPlatformGuard("linux")]
    [SupportedOSPlatformGuard("macos")]
    public static bool IsSupported => OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS();

    public PdfContentViewModel(string path)
    {
        Zoom = new ZoomPanState(0.5, 4);
        _pdf = File.ReadAllBytes(path);
        PageCount = Conversion.GetPageCount(_pdf);
        if (PageCount == 0)
            throw new InvalidDataException("the PDF has no pages");
        _loc.LanguageChanged += NotifyStatus;
        RenderPage();
    }

    public int PageCount { get; }

    [ObservableProperty]
    private int _pageIndex;

    [ObservableProperty]
    private Bitmap? _page;

    public override string Status =>
        _loc.Format("PdfPage", PageIndex + 1, PageCount) + $"   {Zoom!.Scale * 100:0}%";

    /// <returns>false at the first / last page (the viewer then goes to the previous / next file).</returns>
    public bool TurnPage(int delta)
    {
        var target = PageIndex + delta;
        if (target < 0 || target >= PageCount)
            return false;
        PageIndex = target;
        Zoom!.Reset();
        RenderPage();
        NotifyStatus();
        return true;
    }

    public override bool HandleGesture(ServiceMessage message)
    {
        if (message is GestureMessage g)
        {
            switch (g.Gesture)
            {
                case GestureNames.SwipeLeft:
                    return TurnPage(-1);
                case GestureNames.SwipeRight:
                    return TurnPage(+1);
                case GestureNames.SwipeUp:
                    Zoom!.PanBy(0, 0.3); // move the page down = look higher on it
                    return true;
                case GestureNames.SwipeDown:
                    Zoom!.PanBy(0, -0.3);
                    return true;
            }
        }

        return base.HandleGesture(message);
    }

    public override bool HandleKey(Key key) => key switch
    {
        Key.Left or Key.PageUp => TurnPage(-1),
        Key.Right or Key.PageDown => TurnPage(+1),
        Key.Up => Pan(0.15),
        Key.Down => Pan(-0.15),
        _ => base.HandleKey(key),
    };

    private bool Pan(double dy)
    {
        Zoom!.PanBy(0, dy);
        return true;
    }

    protected override void OnZoomEnded()
    {
        var wanted = (int)Math.Min(MaxWidth, BaseWidth * Math.Max(1, Zoom!.Scale));
        if (wanted > _renderedWidth * 1.3)
            RenderPage(wanted);
    }

    private void NotifyStatus() => OnPropertyChanged(nameof(Status));

    private void RenderPage(int width = BaseWidth)
    {
        _render.Cancel();
        _render = new CancellationTokenSource();
        var token = _render.Token;
        var index = PageIndex;
        _ = Task.Run(() =>
        {
            using var sk = Conversion.ToImage(_pdf, index, options: new RenderOptions { Width = width, WithAspectRatio = true, WithAnnotations = true });
            return Bitmaps.FromSkia(sk);
        }, token).ContinueWith(t =>
        {
            if (t.IsCompletedSuccessfully && !token.IsCancellationRequested)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    var old = Page;
                    Page = t.Result;
                    _renderedWidth = width;
                    old?.Dispose();
                });
            }
            else if (t.IsCompletedSuccessfully)
            {
                t.Result.Dispose();
            }
        }, TaskScheduler.Default);
    }

    public override void Dispose()
    {
        _render.Cancel();
        _loc.LanguageChanged -= NotifyStatus;
        Page?.Dispose();
    }
}
