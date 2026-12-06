using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using HandMouse.Core.Explorer;

namespace HandMouse.App.Services;

/// <summary>
/// Thumbnails with a disk cache (REQ §2.2, ADR 0024): <c>%LOCALAPPDATA%\HandMouse\thumbs</c>, key =
/// path + modification time + size, JPEG 256 px wide; the cache is trimmed to <see cref="LimitBytes"/>
/// (oldest first) at start-up. Images only for now; video (first frame) and PDF (first page) come
/// with the viewers' libraries in stage 4 - until then the file-type icon is shown.
/// </summary>
public sealed class ThumbnailService
{
    public const int Width = 256;
    public const long LimitBytes = 500L * 1024 * 1024;
    private const long TrimToBytes = 400L * 1024 * 1024;

    private readonly string _dir;
    private readonly SemaphoreSlim _decoders = new(3);

    public ThumbnailService(string dir)
    {
        _dir = dir;
        Directory.CreateDirectory(dir);
    }

    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HandMouse", "thumbs");

    public static bool CanMake(ExplorerEntry entry) => entry.Kind == FileKind.Image;

    /// <summary>The thumbnail, or null if there is none (unsupported type, broken file).</summary>
    public async Task<Bitmap?> GetAsync(ExplorerEntry entry, CancellationToken ct = default)
    {
        if (!CanMake(entry))
            return null;
        var cached = Path.Combine(_dir, Key(entry) + ".jpg");
        await _decoders.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await Task.Run(() => LoadOrCreate(entry, cached), ct).ConfigureAwait(false);
        }
        finally
        {
            _decoders.Release();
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

            using var stream = File.OpenRead(entry.FullPath);
            var bitmap = Bitmap.DecodeToWidth(stream, Width, BitmapInterpolationMode.MediumQuality);
            var tmp = cached + ".tmp";
            bitmap.Save(tmp, new JpegBitmapEncoderOptions { Quality = 85 });
            File.Move(tmp, cached, overwrite: true);
            return bitmap;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            return null; // broken or unreadable image: the icon is shown
        }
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
