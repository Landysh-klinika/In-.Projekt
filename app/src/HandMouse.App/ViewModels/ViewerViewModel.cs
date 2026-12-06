using System;
using System.IO;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandMouse.App.Localization;
using HandMouse.Core.Explorer;
using HandMouse.Core.Protocol;

namespace HandMouse.App.ViewModels;

/// <summary>
/// Viewer placeholder (stage 3, ADR 0024): shows images, a "coming in the next version" note for
/// other types; swipes go to the previous / next file of the folder, dislike closes (REQ §2.3).
/// Real viewers replace it in stage 4.
/// </summary>
public partial class ViewerViewModel : PageViewModel
{
    private readonly ViewerPlaylist _playlist;
    private readonly Localizer _loc = Localizer.Instance;

    public ViewerViewModel(ViewerPlaylist playlist)
    {
        _playlist = playlist;
        _loc.LanguageChanged += Load;
        Load();
    }

    /// <summary>Called with the last shown file when the viewer closes; set by the shell.</summary>
    public Action<string>? Closed { get; set; }

    [ObservableProperty]
    private string _title = "";

    [ObservableProperty]
    private string _position = "";

    [ObservableProperty]
    private Bitmap? _image;

    [ObservableProperty]
    private bool _isImage;

    [ObservableProperty]
    private string _iconKey = "";

    [ObservableProperty]
    private string _message = "";

    private void Load()
    {
        var file = _playlist.Current;
        Title = file.Name;
        Position = _loc.Format("ViewerPosition", _playlist.Index + 1, _playlist.Count);
        IconKey = new EntryViewModel(file).IconKey;
        Image?.Dispose();
        Image = null;
        IsImage = false;
        Message = "";
        if (file.Kind == FileKind.Image)
        {
            try
            {
                using var stream = File.OpenRead(file.FullPath);
                Image = Bitmap.DecodeToWidth(stream, 2560, BitmapInterpolationMode.HighQuality);
                IsImage = true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException)
            {
                Message = _loc.Get("Notice_OpenFailed");
            }
        }
        else
        {
            Message = _loc.Get("ViewerPlaceholder");
        }
    }

    [RelayCommand]
    private void Next()
    {
        if (_playlist.Next())
            Load();
    }

    [RelayCommand]
    private void Previous()
    {
        if (_playlist.Previous())
            Load();
    }

    [RelayCommand]
    private void Close()
    {
        _loc.LanguageChanged -= Load;
        Image?.Dispose();
        Closed?.Invoke(_playlist.Current.FullPath);
    }

    public override bool HandleGesture(ServiceMessage message)
    {
        if (message is not GestureMessage g)
            return false;
        switch (g.Gesture)
        {
            case GestureNames.SwipeLeft:
                Previous();
                return true;
            case GestureNames.SwipeRight:
                Next();
                return true;
            case GestureNames.ThumbsDown:
                Close();
                return true;
            default:
                return false;
        }
    }

    public override bool HandleKey(Key key)
    {
        switch (key)
        {
            case Key.Left:
                Previous();
                return true;
            case Key.Right:
                Next();
                return true;
            case Key.Back or Key.Escape:
                Close();
                return true;
            default:
                return false;
        }
    }
}
