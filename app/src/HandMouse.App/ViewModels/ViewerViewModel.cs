using System;
using System.ComponentModel;
using System.IO;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandMouse.App.Localization;
using HandMouse.App.ViewModels.Viewers;
using HandMouse.Core.Explorer;
using HandMouse.Core.Protocol;
using HandMouse.Core.Settings;

namespace HandMouse.App.ViewModels;

/// <summary>
/// Viewer page (REQ §3, ADR 0025): hosts the content for the current file (image, PDF, video /
/// audio, placeholder for DOCX). Swipes go to the previous / next file of the folder (in a PDF they
/// turn pages first), dislike closes and the explorer selects the last shown file (REQ §2.3).
/// </summary>
public partial class ViewerViewModel : PageViewModel
{
    private readonly ViewerPlaylist _playlist;
    private readonly SettingsService _settings;
    private readonly Localizer _loc = Localizer.Instance;

    public ViewerViewModel(ViewerPlaylist playlist, SettingsService settings)
    {
        _playlist = playlist;
        _settings = settings;
        _loc.LanguageChanged += UpdateTexts;
    }

    /// <summary>Loads the first file; call after <see cref="Closed"/> / <see cref="Failed"/> are set.</summary>
    public void Start() => Load();

    /// <summary>Called with the last shown file when the viewer closes; set by the shell.</summary>
    public Action<string>? Closed { get; set; }

    /// <summary>Called when a file cannot be opened, with the message (REQ §2.3: back to the explorer).</summary>
    public Action<string, string>? Failed { get; set; }

    [ObservableProperty]
    private string _title = "";

    [ObservableProperty]
    private string _position = "";

    [ObservableProperty]
    private string _status = "";

    [ObservableProperty]
    private ViewerContentViewModel? _content;

    private void Load()
    {
        var file = _playlist.Current;
        if (Content is { } old)
        {
            old.PropertyChanged -= OnContentChanged;
            old.Dispose();
        }

        try
        {
            Content = file.Kind switch
            {
                FileKind.Image => new ImageContentViewModel(file.FullPath),
                FileKind.Document when file.Extension == ".pdf" && PdfContentViewModel.IsSupported => new PdfContentViewModel(file.FullPath),
                FileKind.Video => new MediaContentViewModel(file.FullPath, isVideo: true, _settings),
                FileKind.Audio => new MediaContentViewModel(file.FullPath, isVideo: false, _settings),
                _ => new PlaceholderContentViewModel(new EntryViewModel(file).IconKey, _loc.Get("ViewerPlaceholder")),
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or InvalidOperationException or NotSupportedException or PDFtoImage.Exceptions.PdfException)
        {
            // REQ §2.3: a broken file -> error message, back to the explorer
            Content = null;
            Failed?.Invoke(file.FullPath, _loc.Get("Notice_OpenFailed"));
            return;
        }

        Content.PropertyChanged += OnContentChanged;
        UpdateTexts();
    }

    private void OnContentChanged(object? sender, PropertyChangedEventArgs e) => Status = Content?.Status ?? "";

    private void UpdateTexts()
    {
        Title = _playlist.Current.Name;
        Position = _loc.Format("ViewerPosition", _playlist.Index + 1, _playlist.Count);
        Status = Content?.Status ?? "";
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
        _loc.LanguageChanged -= UpdateTexts;
        Content?.Dispose();
        Content = null;
        Closed?.Invoke(_playlist.Current.FullPath);
    }

    public override bool HandleGesture(ServiceMessage message)
    {
        if (Content?.HandleGesture(message) == true)
            return true;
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
        if (Content?.HandleKey(key) == true)
            return true;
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
