using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using LibVLCSharp.Shared;

namespace HandMouse.App.Viewers;

/// <summary>
/// Shared LibVLC instance (video and audio, REQ §3.4, ADR 0025). Loading it scans the plugins and takes
/// a few seconds, so it runs on a thread pool thread: warmed up after the main window opens and awaited
/// by the player (ADR 0041).
/// </summary>
public static class Vlc
{
    private static readonly Lazy<Task<LibVLC?>> Loader = new(() => Task.Run(Create));

    /// <summary>Starts loading (once); the task gives null if libvlc is not available.</summary>
    public static Task<LibVLC?> LoadAsync() => Loader.Value;

    /// <summary>Blocks until loaded: for background threads only (thumbnails).</summary>
    public static LibVLC? LibVlc => LoadAsync().GetAwaiter().GetResult();

    private static LibVLC? Create()
    {
        try
        {
            LibVLCSharp.Shared.Core.Initialize();
            return new LibVLC("--no-video-title-show", "--quiet", "--no-osd");
        }
        catch (Exception e) when (e is VLCException or DllNotFoundException or InvalidOperationException)
        {
            return null; // libvlc missing: media shows an error instead of crashing the app
        }
    }
}

/// <summary>
/// Receives decoded video frames from LibVLC into memory ("RV32" = BGRA), so the video is drawn by
/// Avalonia itself: it works with Avalonia 12 and can be zoomed / overlaid like any image (ADR 0025).
/// <see cref="FrameReady"/> is raised on a LibVLC thread.
/// </summary>
public sealed class VideoFrameSink : IDisposable
{
    private readonly object _gate = new();
    private readonly int _maxWidth;
    private IntPtr _buffer;
    private byte[] _frame = [];

    public VideoFrameSink(MediaPlayer player, int maxWidth)
    {
        _maxWidth = maxWidth;
        player.SetVideoFormatCallbacks(Format, Cleanup);
        player.SetVideoCallbacks(Lock, null, Display);
    }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public event Action? FrameReady;

    /// <summary>Copies the latest frame (thread-safe); false if there is none yet.</summary>
    public bool TryCopyLatest(Action<byte[], int, int> copy)
    {
        lock (_gate)
        {
            if (Width == 0 || _frame.Length == 0)
                return false;
            copy(_frame, Width, Height);
            return true;
        }
    }

    private uint Format(ref IntPtr opaque, IntPtr chroma, ref uint width, ref uint height, ref uint pitches, ref uint lines)
    {
        if (width > _maxWidth)
        {
            height = (uint)Math.Max(1, height * _maxWidth / width);
            width = (uint)_maxWidth;
        }

        Marshal.Copy(Encoding.ASCII.GetBytes("RV32"), 0, chroma, 4);
        pitches = width * 4;
        lines = height;
        lock (_gate)
        {
            Width = (int)width;
            Height = (int)height;
            _frame = new byte[pitches * lines];
            if (_buffer != IntPtr.Zero)
                Marshal.FreeHGlobal(_buffer);
            _buffer = Marshal.AllocHGlobal((int)(pitches * lines));
        }

        return 1;
    }

    private void Cleanup(ref IntPtr opaque)
    {
    }

    private IntPtr Lock(IntPtr opaque, IntPtr planes)
    {
        Marshal.WriteIntPtr(planes, _buffer);
        return IntPtr.Zero;
    }

    private void Display(IntPtr opaque, IntPtr picture)
    {
        lock (_gate)
            Marshal.Copy(_buffer, _frame, 0, _frame.Length);
        FrameReady?.Invoke();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_buffer != IntPtr.Zero)
                Marshal.FreeHGlobal(_buffer);
            _buffer = IntPtr.Zero;
            _frame = [];
        }
    }
}
