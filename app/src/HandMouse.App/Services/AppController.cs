using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using HandMouse.App.Localization;
using HandMouse.App.Platform;
using HandMouse.Core.Protocol;
using HandMouse.Core.Service;
using HandMouse.Core.Settings;

namespace HandMouse.App.Services;

public enum HotkeyState
{
    Active,
    Invalid,
    Busy,
    Unsupported,
}

/// <summary>
/// App-wide state on the UI thread: gesture service, camera status, last gesture, recognition
/// toggle, hotkey. Applies settings changes immediately (language, theme, service config, hotkey;
/// ADR 0022). View models read it; service events are marshalled to the UI thread here.
/// </summary>
public sealed partial class AppController : ObservableObject, IAsyncDisposable
{
    private readonly ServiceSupervisor _service;
    private readonly IGlobalHotkey _hotkey;

    public AppController(SettingsService settings, ServiceSupervisor service, IGlobalHotkey hotkey)
    {
        Settings = settings;
        _service = service;
        _hotkey = hotkey;
        _recognitionEnabled = service.RecognitionEnabled;

        service.StateChanged += () => Ui(() =>
        {
            ServiceState = _service.State;
            ServiceFailure = _service.Failure;
            ServiceAttempt = _service.Attempt;
            if (ServiceState != ServiceState.Connected)
                Status = null;
        });
        service.StatusReceived += s => Ui(() => Status = s);
        service.GestureReceived += g => Ui(() => ShowGesture(g));
        service.ZoomReceived += z => Ui(() =>
        {
            if (z.Phase == ZoomPhase.Update)
                GestureCommand?.Invoke(z); // continuous zoom goes to the page, not to the indicator
            else
                ShowGesture(z);
        });
        service.CamerasReceived += c => Ui(() => Cameras = c.Cameras);
        settings.Changed += (old, updated) => Ui(() => Apply(old, updated));
    }

    public SettingsService Settings { get; }

    [ObservableProperty]
    private ServiceState _serviceState;

    [ObservableProperty]
    private ServiceFailure _serviceFailure;

    [ObservableProperty]
    private int _serviceAttempt;

    [ObservableProperty]
    private StatusMessage? _status;

    [ObservableProperty]
    private bool _recognitionEnabled;

    [ObservableProperty]
    private IReadOnlyList<CameraInfo> _cameras = [];

    [ObservableProperty]
    private HotkeyState _hotkeyState;

    /// <summary>Last gesture or finished zoom; <see cref="LastGestureAt"/> is when it came.</summary>
    [ObservableProperty]
    private ServiceMessage? _lastGesture;

    [ObservableProperty]
    private DateTime? _lastGestureAt;

    /// <summary>A short message for the indicator (e.g. "This is the root folder"), REQ §2.3.</summary>
    [ObservableProperty]
    private string _notice = "";

    [ObservableProperty]
    private DateTime? _noticeAt;

    /// <summary>Gestures and zoom events for the active page (explorer, viewer), on the UI thread.</summary>
    public event Action<ServiceMessage>? GestureCommand;

    public void ShowNotice(string text)
    {
        Notice = text;
        NoticeAt = DateTime.Now;
    }

    public IReadOnlyList<string> ServiceOutput => _service.FailureOutput;

    public void Start()
    {
        Localizer.Instance.SetLanguage(Settings.Current.Language);
        ApplyTheme(Settings.Current.Theme);
        RegisterHotkey(Settings.Current.ToggleHotkey);
        _service.Start();
    }

    public async Task ToggleRecognitionAsync()
    {
        RecognitionEnabled = !RecognitionEnabled;
        await _service.SetRecognitionAsync(RecognitionEnabled);
    }

    public void RestartService() => _service.RestartManually();

    public Task RequestCamerasAsync() => _service.RequestCamerasAsync();

    private void ShowGesture(ServiceMessage message)
    {
        LastGesture = message;
        LastGestureAt = DateTime.Now;
        GestureCommand?.Invoke(message);
    }

    private void Apply(AppSettings old, AppSettings updated)
    {
        if (old.Language != updated.Language)
            Localizer.Instance.SetLanguage(updated.Language);
        if (old.Theme != updated.Theme)
            ApplyTheme(updated.Theme);
        if (old.ToggleHotkey != updated.ToggleHotkey)
            RegisterHotkey(updated.ToggleHotkey);
        if (old.ToServiceConfig() is var a && updated.ToServiceConfig() is var b && !SameConfig(a, b))
            _ = _service.ApplyConfigAsync(b);
    }

    private static bool SameConfig(ServiceConfig a, ServiceConfig b) =>
        a with { EnabledGestures = [] } == b with { EnabledGestures = [] }
        && a.EnabledGestures.SequenceEqual(b.EnabledGestures);

    private void RegisterHotkey(string text)
    {
        if (!Hotkey.TryParse(text, out var hotkey))
        {
            _hotkey.Unregister();
            HotkeyState = HotkeyState.Invalid;
            return;
        }

        HotkeyState = _hotkey.Register(hotkey!, () => Ui(() => _ = ToggleRecognitionAsync())) switch
        {
            HotkeyResult.Registered => HotkeyState.Active,
            HotkeyResult.Busy => HotkeyState.Busy,
            _ => HotkeyState.Unsupported,
        };
    }

    private static void ApplyTheme(string theme)
    {
        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = theme switch
            {
                "Light" => ThemeVariant.Light,
                "Dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }
    }

    private static void Ui(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess())
            action();
        else
            Dispatcher.UIThread.Post(action);
    }

    public async ValueTask DisposeAsync()
    {
        _hotkey.Dispose();
        await _service.DisposeAsync();
    }
}
