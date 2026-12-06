using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using HandMouse.App.ViewModels.Viewers;
using HandMouse.App.Viewers;
using HandMouse.Core.Explorer;
using LibVLCSharp.Shared;
using PDFtoImage;

namespace HandMouse.App.Services;

/// <summary>
/// Thumbnails with a disk cache (REQ §2.2, ADR 0024): <c>%LOCALAPPDATA%\HandMouse\thumbs</c>, key =
/// path + modification time + size, JPEG 256 px wide; the cache is trimmed to <see cref="LimitBytes"/>
/// (oldest first) at start-up. Images, PDF (first page, PDFium) and video (first frame, LibVLC);
/// other types and broken files show the file-type icon (ADR 0025).
/// </summary>
public sealed class ThumbnailService
{
    public const int Width = 256;
    public const long LimitBytes = 500L * 1024 * 1024;
    private const long TrimToBytes = 400L * 1024 * 1024;

    private readonly string _dir;
    private readonly SemaphoreSlim _decoders = new(3);
    private readonly SemaphoreSlim _videoDecoders = new(1); // a video decoder is heavy: one at a time

    public ThumbnailService(string dir)
    {
        _dir = dir;
        Directory.CreateDirectory(dir);
    }

    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HandMouse", "thumbs");

    public static bool CanMake(ExplorerEntry entry) => entry.Kind switch
    {
        FileKind.Image => true,
        FileKind.Document => entry.Extension == ".pdf" && PdfContentViewModel.IsSupported,
        FileKind.Video => true,
        _ => false,
    };

    /// <summary>The thumbnail, or null if there is none (unsupported type, broken file).</summary>
    public async Task<Bitmap?> GetAsync(ExplorerEntry entry, CancellationToken ct = default)
    {
        if (!CanMake(entry))
            return null;
        var cached = Path.Combine(_dir, Key(entry) + ".jpg");
        var gate = entry.Kind == FileKind.Video && !File.Exists(cached) ? _videoDecoders : _decoders;
        await gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await Task.Run(() => LoadOrCreate(entry, cached), ct).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private static Bitmap? LoadOrCreate(ExplorerEntry entry, string cached)
    {
        try
        {
            if (File.Exists(cached))
            {
                File.SetLastWriteTimeUtc(cached, DateTime.UtcNow); // "recently used" for trimming
                return new Bitmap(cached);
            }

            var bitmap = Create(entry);
            if (bitmap is null)
                return null;
            var tmp = cached + ".tmp";
            bitmap.Save(tmp, new JpegBitmapEncoderOptions { Quality = 85 });
            File.Move(tmp, cached, overwrite: true);
            return bitmap;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException or PDFtoImage.Exceptions.PdfException or VLCException)
        {
            return null; // broken or unreadable file: the icon is shown
        }
    }

    private static Bitmap? Create(ExplorerEntry entry)
    {
        switch (entry.Kind)
        {
            case FileKind.Image:
                using (var stream = File.OpenRead(entry.FullPath))
                    return Bitmap.DecodeToWidth(stream, Width, BitmapInterpolationMode.MediumQuality);
            case FileKind.Document when PdfContentViewModel.IsSupported:
                using (var page = Conversion.ToImage(File.ReadAllBytes(entry.FullPath), 0, options: new RenderOptions { Width = Width, WithAspectRatio = true }))
                    return Bitmaps.FromSkia(page);
            case FileKind.Video:
                return FirstVideoFrame(entry.FullPath);
            default:
                return null;
        }
    }

    /// <summary>First decoded frame of a video, at most <see cref="Width"/> wide; null after 5 s.</summary>
    private static WriteableBitmap? FirstVideoFrame(string path)
    {
        if (Vlc.LibVlc is not { } vlc)
            return null;
        using var media = new Media(vlc, new Uri(path));
        media.AddOption(":no-audio");
        using var player = new MediaPlayer(media);
        using var sink = new VideoFrameSink(player, Width);
        using var got = new ManualResetEventSlim();
        sink.FrameReady += got.Set;
        player.Play();
        WriteableBitmap? frame = null;
        if (got.Wait(TimeSpan.FromSeconds(5)))
        {
            sink.TryCopyLatest((pixels, w, h) =>
            {
                frame = Bitmaps.NewFrame(w, h);
                Bitmaps.CopyFrame(pixels, w, h, frame);
            });
        }

        sink.FrameReady -= got.Set;
        player.Stop(); // joins the decoder threads before the sink's buffer is freed
        return frame;
    }

    /// <summary>Deletes the oldest cached thumbnails when the cache is over the limit.</summary>
    public void Trim()
    {
        try
        {
            var files = new DirectoryInfo(_dir).GetFiles("*.jpg").OrderBy(f => f.LastWriteTimeUtc).ToList();
            var total = files.Sum(f => f.Length);
            if (total <= LimitBytes)
                return;
            foreach (var f in files)
            {
                if (total <= TrimToBytes)
                    break;
                total -= f.Length;
                f.Delete();
            }
        }
        catch (IOException)
        {
            // trimming is best effort
        }
    }

    private static string Key(ExplorerEntry e)
    {
        var text = $"{e.FullPath.ToLowerInvariant()}|{e.Modified.Ticks}|{e.Size}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..32].ToLowerInvariant();
    }
}
