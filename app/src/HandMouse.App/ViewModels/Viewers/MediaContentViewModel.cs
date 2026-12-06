using System;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandMouse.App.Viewers;
using HandMouse.Core.Protocol;
using HandMouse.Core.Viewers;
using LibVLCSharp.Shared;

namespace HandMouse.App.ViewModels.Viewers;

/// <summary>
/// Video (MP4) and audio (MP3 / WAV) with LibVLC (REQ §3.4, ADR 0025): open palm pauses / resumes,
/// progress bar with current time and duration, frame gesture zooms the video. Video frames are drawn
/// by Avalonia (<see cref="VideoFrameSink"/>).
/// </summary>
public sealed partial class MediaContentViewModel : ViewerContentViewModel
{
    private const int MaxVideoWidth = 1920;

    private readonly MediaPlayer _player;
    private readonly Media _media;
    private readonly VideoFrameSink? _sink;
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private bool _framePosted;

    public MediaContentViewModel(string path, bool isVideo)
    {
        var vlc = Vlc.LibVlc ?? throw new InvalidOperationException("libvlc is not available");
        IsVideo = isVideo;
        if (isVideo)
            Zoom = new ZoomPanState(1, 4);
        _media = new Media(vlc, new Uri(path));
        _player = new MediaPlayer(_media);
        if (isVideo)
        {
            _sink = new VideoFrameSink(_player, MaxVideoWidth);
            _sink.FrameReady += OnFrame;
        }

        _player.EndReached += (_, _) => Dispatcher.UIThread.Post(() => IsPlaying = false);
        _player.EncounteredError += (_, _) => Dispatcher.UIThread.Post(() => Failed = true);
        _clock.Tick += (_, _) => UpdateClock();
        _clock.Start();
        _player.Play();
        IsPlaying = true;
    }

    public bool IsVideo { get; }

    /// <summary>Raised on the UI thread after <see cref="Frame"/>'s pixels changed (the view repaints).</summary>
    public event Action? FrameUpdated;

    [ObservableProperty]
    private WriteableBitmap? _frame;

    [ObservableProperty]
    private bool _isPlaying;

    [ObservableProperty]
    private bool _failed;

    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    private string _timeText = "0:00 / 0:00";

    public override string Status => Zoom is { Scale: > 1.001 } z ? $"{z.Scale * 100:0}%" : "";

    [RelayCommand]
    public void TogglePause()
    {
        if (_player.State == VLCState.Ended)
        {
            _player.Stop();
            _player.Play();
            IsPlaying = true;
            return;
        }

        _player.SetPause(IsPlaying);
        IsPlaying = !IsPlaying;
    }

    /// <summary>Seek to a fraction 0..1 (click on the progress bar).</summary>
    public void Seek(double fraction)
    {
        if (_player.IsSeekable)
            _player.Position = (float)Math.Clamp(fraction, 0, 1);
    }

    public override bool HandleGesture(ServiceMessage message)
    {
        if (message is GestureMessage { Gesture: GestureNames.OpenPalm })
        {
            TogglePause(); // REQ gesture #1
            return true;
        }

        return base.HandleGesture(message);
    }

    public override bool HandleKey(Key key)
    {
        if (key == Key.Space)
        {
            TogglePause();
            return true;
        }

        return base.HandleKey(key);
    }

    private void OnFrame()
    {
        if (_framePosted)
            return; // the UI thread has not taken the previous frame yet: drop this one
        _framePosted = true;
        Dispatcher.UIThread.Post(() =>
        {
            _framePosted = false;
            _sink?.TryCopyLatest((pixels, w, h) =>
            {
                if (Frame is null || Frame.PixelSize.Width != w || Frame.PixelSize.Height != h)
                {
                    var old = Frame;
                    Frame = Bitmaps.NewFrame(w, h);
                    old?.Dispose();
                }

                Bitmaps.CopyFrame(pixels, w, h, Frame);
            });
            FrameUpdated?.Invoke();
        }, DispatcherPriority.Render);
    }

    private void UpdateClock()
    {
        var length = _player.Length;
        var time = _player.Time;
        Progress = length > 0 ? Math.Clamp((double)time / length, 0, 1) : 0;
        TimeText = $"{Format(time)} / {Format(length)}";
    }

    private static string Format(long ms)
    {
        var t = TimeSpan.FromMilliseconds(Math.Max(0, ms));
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");
    }

    public override void Dispose()
    {
        _clock.Stop();
        if (_sink is not null)
            _sink.FrameReady -= OnFrame;
        var player = _player;
        var media = _media;
        var sink = _sink;
        var frame = Frame;
        // Stop() blocks until the decoder threads end: never on the UI thread.
        Task.Run(() =>
        {
            player.Stop();
            player.Dispose();
            media.Dispose();
            sink?.Dispose();
        });
        frame?.Dispose();
    }
}
