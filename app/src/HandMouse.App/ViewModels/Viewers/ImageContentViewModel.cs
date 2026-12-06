using System.IO;
using Avalonia.Media.Imaging;
using HandMouse.Core.Viewers;

namespace HandMouse.App.ViewModels.Viewers;

/// <summary>Image fitted to the window; frame gesture zooms (1–8×) and pans (REQ §3.3).</summary>
public sealed class ImageContentViewModel : ViewerContentViewModel
{
    /// <summary>Wider images are decoded down to this width: sharp enough to zoom, bounded memory.</summary>
    private const int MaxWidth = 4096;

    public ImageContentViewModel(string path)
    {
        Zoom = new ZoomPanState(1, 8);
        var image = new Bitmap(path);
        if (image.PixelSize.Width > MaxWidth)
        {
            image.Dispose();
            using var stream = File.OpenRead(path);
            image = Bitmap.DecodeToWidth(stream, MaxWidth, BitmapInterpolationMode.HighQuality);
        }

        Image = image;
    }

    public Bitmap Image { get; }

    public override string Status => Zoom!.Scale > 1.001 ? $"{Zoom.Scale * 100:0}%" : "";

    public override void Dispose() => Image.Dispose();
}
