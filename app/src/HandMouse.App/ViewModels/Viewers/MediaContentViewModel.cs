using System;
using System.Threading.Tasks;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandMouse.App.Viewers;
using HandMouse.Core.Protocol;
using HandMouse.Core.Settings;
using HandMouse.Core.Viewers;
using LibVLCSharp.Shared;

namespace HandMouse.App.ViewModels.Viewers;

/// <summary>
/// Video (MP4) and audio (MP3 / WAV) with LibVLC (REQ §3.4, ADR 0025): open palm pauses / resumes,
/// progress bar with current time and duration, frame gesture zooms the video. Video frames are drawn
/// by Avalonia (<see cref="VideoFrameSink"/>). Volume slider, mute button, Up / Down and M keys; the
/// volume is kept in the settings (ADR 0040). LibVLC loads in the background; until it is ready the
/// view shows "Loading" and the window stays responsive (ADR 0041).
/// </summary>
public sealed partial class MediaContentViewModel : ViewerContentViewModel
{
    private const int MaxVideoWidth = 1920;

    private MediaPlayer? _player;
    private Media? _media;
    private VideoFrameSink? _sink;
    private readonly SettingsService _settings;
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private bool _framePosted;
    private bool _disposed;

    public MediaContentViewModel(string path, bool isVideo, SettingsService settings)
    {
        _settings = settings;
        _volume = MediaVolume.Clamp(settings.Current.MediaVolume);
        _isMuted = settings.Current.MediaMuted;
        IsVideo = isVideo;
        if (isVideo)
            Zoom = new ZoomPanState(1, 4);
        _clock.Tick += (_, _) => UpdateClock();

        var loading = Vlc.LoadAsync();
        if (loading.IsCompletedSuccessfully)
            Start(path, loading.Result);
        else
            _ = StartWhenLoadedAsync(path, loading);
    }

    private async Task StartWhenLoadedAsync(string path, Task<LibVLC?> loading)
    {
        IsLoading = true;
        var vlc = await loading; // continues on the UI thread
        IsLoading = false;
        if (!_disposed)
            Start(path, vlc);
    }

    private void Start(string path, LibVLC? vlc)
    {
        if (vlc is null)
        {
            Failed = true; // libvlc is not available
            return;
        }

        _media = new Media(vlc, new Uri(path));
        _player = new MediaPlayer(_media);
        if (IsVideo)
        {
            _sink = new VideoFrameSink(_player, MaxVideoWidth);
            _sink.FrameReady += OnFrame;
        }

        // libvlc may reset the volume when the audio output starts: apply it again then
        _player.Playing += (_, _) => Dispatcher.UIThread.Post(ApplyVolume);
        _player.EndReached += (_, _) => Dispatcher.UIThread.Post(() => IsPlaying = false);
        _player.EncounteredError += (_, _) => Dispatcher.UIThread.Post(() => Failed = true);
        _clock.Start();
        ApplyVolume();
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

    /// <summary>LibVLC is still loading (first media file after start).</summary>
    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    private string _timeText = "0:00 / 0:00";

    /// <summary>Volume in percent, 0..100 (slider).</summary>
    [ObservableProperty]
    private double _volume;

    [ObservableProperty]
    private bool _isMuted;

    public override string Status => Zoom is { Scale: > 1.001 } z ? $"{z.Scale * 100:0}%" : "";

    [RelayCommand]
    public void TogglePause()
    {
        if (_player is null)
            return;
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

    [RelayCommand]
    public void ToggleMute() => IsMuted = !IsMuted;

    partial void OnVolumeChanged(double value)
    {
        var volume = MediaVolume.Clamp((int)Math.Round(value));
        if (volume != value)
        {
            Volume = volume;
            return;
        }

        if (volume > 0 && IsMuted)
            IsMuted = false; // moving the volume up turns the sound back on
        ApplyVolume();
        _settings.Update(s => s with { MediaVolume = volume });
    }

    partial void OnIsMutedChanged(bool value)
    {
        ApplyVolume();
        _settings.Update(s => s with { MediaMuted = value });
    }

    private void ApplyVolume()
    {
        if (_disposed || _player is null)
            return; // still loading, or a posted Playing event after the viewer closed
        _player.Volume = (int)Volume;
        _player.Mute = IsMuted;
    }

    /// <summary>Seek to a fraction 0..1 (click on the progress bar).</summary>
    public void Seek(double fraction)
    {
        if (_player is { IsSeekable: true })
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
        switch (key)
        {
            case Key.Space:
                TogglePause();
                return true;
            case Key.Up:
                Volume = MediaVolume.Change((int)Volume, +1);
                return true;
            case Key.Down:
                Volume = MediaVolume.Change((int)Volume, -1);
                return true;
            case Key.M:
                ToggleMute();
                return true;
            default:
                return base.HandleKey(key);
        }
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
        if (_player is null)
            return;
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
        _disposed = true;
        _clock.Stop();
        if (_sink is not null)
            _sink.FrameReady -= OnFrame;
        var player = _player;
        var media = _media;
        var sink = _sink;
        var frame = Frame;
        // Stop() blocks until the decoder threads end: never on the UI thread.
        if (player is null)
            return; // LibVLC never loaded: nothing was created
        Task.Run(() =>
        {
            player.Stop();
            player.Dispose();
            media?.Dispose();
            sink?.Dispose();
        });
        frame?.Dispose();
    }
}
