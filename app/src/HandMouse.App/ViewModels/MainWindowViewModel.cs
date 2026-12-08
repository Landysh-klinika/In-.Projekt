using System;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandMouse.App.Localization;
using HandMouse.App.Services;
using HandMouse.Core.Protocol;
using HandMouse.Core.Service;

namespace HandMouse.App.ViewModels;

/// <summary>
/// Shell: the active page (explorer, viewer) in the whole window and a status bar with service,
/// camera, recognition toggle and last gesture (ADR 0024). Routes gestures and keys to the page.
/// </summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private readonly AppController _app;
    private readonly Localizer _loc = Localizer.Instance;

    public MainWindowViewModel(AppController app, ThumbnailService thumbnails, Func<Task>? takeScreenshot = null)
    {
        _app = app;
        Explorer = new ExplorerViewModel(app, thumbnails) { OpenFile = OpenViewer };
        _currentPage = Explorer;
        // while the TikTok column is open, it gets the gestures (REQ §4.2)
        app.GestureCommand += message =>
        {
            // the heart is a global action: a screenshot everywhere, also over TikTok (REQ §5.1)
            if (message is GestureMessage { Gesture: GestureNames.Heart })
            {
                _ = takeScreenshot?.Invoke();
                return;
            }

            // the secret two-hand "T" opens TikTok from any page (Q14, ADR 0030)
            if (message is GestureMessage { Gesture: GestureNames.TPose })
            {
                if (!TikTok.IsOpen)
                    TikTok.Open();
                return;
            }

            if (!TikTok.HandleGesture(message))
                CurrentPage.HandleGesture(message);
        };
        app.PropertyChanged += OnAppChanged;
        app.Settings.Changed += (_, _) => Refresh();
        _loc.LanguageChanged += Refresh;
        Refresh();
    }

    /// <summary>Opens the settings window; set by the view.</summary>
    public Action? ShowSettings { get; set; }

    /// <summary>Opens the gesture help; set by the view.</summary>
    public Action? ShowHelp { get; set; }

    [RelayCommand]
    private void OpenHelp() => ShowHelp?.Invoke();

    public ExplorerViewModel Explorer { get; }

    public TikTokViewModel TikTok { get; } = new();

    [ObservableProperty]
    private PageViewModel _currentPage;

    /// <summary>Keyboard from the window; true if the page used the key.</summary>
    public bool HandleKey(Avalonia.Input.Key key) => CurrentPage.HandleKey(key);

    /// <summary>Ctrl+Shift+T: the "secret" TikTok shortcut until a gesture is chosen (Q14).</summary>
    public void ToggleTikTok() => TikTok.Toggle();

    private void OpenViewer(HandMouse.Core.Explorer.ViewerPlaylist playlist)
    {
        var viewer = new ViewerViewModel(playlist, _app.Settings);
        viewer.Closed = lastFile =>
        {
            CurrentPage = Explorer;
            Explorer.ReturnFromViewer(lastFile);
        };
        viewer.Failed = (file, message) =>
        {
            CurrentPage = Explorer; // REQ §2.3: a broken file -> message, back to the explorer
            Explorer.ReturnFromViewer(file);
            Explorer.ShowToast(message);
        };
        CurrentPage = viewer;
        viewer.Start();
    }

    [ObservableProperty]
    private string _recognitionText = "";

    [ObservableProperty]
    private string _toggleText = "";

    [ObservableProperty]
    private string _serviceText = "";

    [ObservableProperty]
    private bool _serviceFailed;

    [ObservableProperty]
    private string _cameraText = "";

    [ObservableProperty]
    private string _handText = "";

    [ObservableProperty]
    private bool _lowLight;

    [ObservableProperty]
    private string _lastGestureText = "";

    [ObservableProperty]
    private string _lastGestureTime = "";

    [ObservableProperty]
    private string _lastGestureIcon = "";

    [ObservableProperty]
    private string _hotkeyHint = "";

    [RelayCommand]
    private Task ToggleRecognition() => _app.ToggleRecognitionAsync();

    [RelayCommand]
    private void RestartService() => _app.RestartService();

    [RelayCommand]
    private void OpenSettings() => ShowSettings?.Invoke();

    private void OnAppChanged(object? sender, PropertyChangedEventArgs e) => Refresh();

    private void Refresh()
    {
        TikTok.SoundEnabled = _app.Settings.Current.TikTokSound;
        RecognitionText = _loc.Get(_app.RecognitionEnabled ? "RecognitionOn" : "RecognitionOff");
        ToggleText = _loc.Get(_app.RecognitionEnabled ? "TurnRecognitionOff" : "TurnRecognitionOn");

        ServiceFailed = _app.ServiceState == ServiceState.Failed;
        ServiceText = _app.ServiceState switch
        {
            ServiceState.Starting when _app.ServiceAttempt > 0 =>
                _loc.Format("ServiceRestarting", _app.ServiceAttempt, ServiceSupervisor.MaxRestarts),
            ServiceState.Starting => _loc.Get("ServiceStarting"),
            ServiceState.Connected => _loc.Get("ServiceConnected"),
            ServiceState.Failed => _app.ServiceFailure switch
            {
                ServiceFailure.NotFound => _loc.Get("ServiceFailedNotFound"),
                ServiceFailure.VersionMismatch => _loc.Get("ServiceFailedVersion"),
                ServiceFailure.ConnectionLost => _loc.Format("ServiceFailedLost", ServiceSupervisor.MaxRestarts),
                _ => _loc.Get("ServiceFailedStart"),
            },
            _ => _loc.Get("ServiceStopped"),
        };

        var status = _app.Status;
        CameraText = status?.Camera switch
        {
            CameraState.On => _loc.Get("CameraOn"),
            CameraState.Unavailable when status.Error is { } e => $"{_loc.Get("CameraUnavailable")}: {_loc.Get("CameraError_" + e.Code)}",
            CameraState.Unavailable => _loc.Get("CameraUnavailable"),
            _ => _loc.Get("CameraOff"),
        };
        HandText = _loc.Get(status?.HandPresent == true ? "Yes" : "No");
        LowLight = status?.LowLight == true;

        var gesture = _app.LastGesture;
        LastGestureText = GestureText.Name(gesture);
        LastGestureIcon = GestureText.IconKey(gesture);
        LastGestureTime = _app.LastGestureAt?.ToString("HH:mm:ss") ?? "";
        HotkeyHint = _loc.Format("HotkeyHint", _app.Settings.Current.ToggleHotkey);
    }
}
