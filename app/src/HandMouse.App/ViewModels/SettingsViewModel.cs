using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandMouse.App.Localization;
using HandMouse.App.Services;
using HandMouse.Core.Protocol;
using HandMouse.Core.Settings;

namespace HandMouse.App.ViewModels;

public partial class GestureToggle(string gesture, string label, bool enabled) : ObservableObject
{
    public string Gesture { get; } = gesture;

    public string IconKey => GestureText.IconKey(Gesture);

    [ObservableProperty]
    private string _label = label;

    [ObservableProperty]
    private bool _isEnabled = enabled;
}

/// <summary>
/// Settings window (REQ §9, ADR 0022): every change is applied and saved at once through
/// <see cref="SettingsService"/>; no Save / Cancel.
/// </summary>
public partial class SettingsViewModel : ViewModelBase
{
    private static readonly string[] LanguageCodes = ["ru", "pl", "en"];
    private static readonly string[] ThemeValues = ["System", "Light", "Dark"];
    private static readonly string[] CornerValues = ["TopLeft", "TopRight", "BottomLeft", "BottomRight"];

    private readonly AppController _app;
    private readonly SettingsService _settings;
    private readonly Localizer _loc = Localizer.Instance;
    private bool _loading;

    public SettingsViewModel(AppController app)
    {
        _app = app;
        _settings = app.Settings;
        Gestures = new ObservableCollection<GestureToggle>(
            GestureNames.Mandatory.Select(g => new GestureToggle(g, "", true)));
        foreach (var toggle in Gestures)
            toggle.PropertyChanged += OnGestureToggled;
        _settings.Changed += (_, _) => Load();
        _loc.LanguageChanged += Load;
        app.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AppController.Cameras) or nameof(AppController.HotkeyState))
                Load();
        };
        Load();
    }

    /// <summary>Folder picker supplied by the view; returns null when cancelled.</summary>
    public Func<string, Task<string?>>? PickFolder { get; set; }

    public string[] LanguageNames { get; } = ["Русский", "Polski", "English"];

    public ObservableCollection<GestureToggle> Gestures { get; }

    [ObservableProperty]
    private int _languageIndex;

    [ObservableProperty]
    private IReadOnlyList<string> _themeNames = [];

    [ObservableProperty]
    private int _themeIndex;

    [ObservableProperty]
    private IReadOnlyList<string> _cornerNames = [];

    [ObservableProperty]
    private int _cornerIndex;

    [ObservableProperty]
    private IReadOnlyList<string> _cameraNames = [];

    [ObservableProperty]
    private int _cameraPosition;

    [ObservableProperty]
    private double _confidence;

    [ObservableProperty]
    private string _confidenceText = "";

    [ObservableProperty]
    private double _holdSeconds;

    [ObservableProperty]
    private string _holdText = "";

    [ObservableProperty]
    private bool _zoomEnabled;

    [ObservableProperty]
    private bool _preview;

    [ObservableProperty]
    private bool _tikTokSound;

    [ObservableProperty]
    private string _hotkeyText = "";

    [ObservableProperty]
    private string _hotkeyStatus = "";

    [ObservableProperty]
    private bool _hotkeyOk;

    [ObservableProperty]
    private string _startFolder = "";

    [ObservableProperty]
    private string _screenshotFolder = "";

    private IReadOnlyList<CameraInfo> CameraList =>
        _app.Cameras.Count > 0 ? _app.Cameras : [new CameraInfo(_settings.Current.CameraIndex, "")];

    private void Load()
    {
        _loading = true;
        try
        {
            var s = _settings.Current;
            LanguageIndex = Math.Max(0, Array.IndexOf(LanguageCodes, s.Language));
            ThemeNames = ThemeValues.Select(v => _loc.Get("Theme_" + v)).ToList();
            ThemeIndex = Math.Max(0, Array.IndexOf(ThemeValues, s.Theme));
            CornerNames = CornerValues.Select(v => _loc.Get("Corner_" + v)).ToList();
            CornerIndex = Math.Max(0, Array.IndexOf(CornerValues, s.OverlayCorner));

            var cameras = CameraList;
            CameraNames = cameras
                .Select(c => string.IsNullOrEmpty(c.Name) ? _loc.Format("CameraNumbered", c.Index) : c.Name)
                .ToList();
            CameraPosition = Math.Max(0, cameras.ToList().FindIndex(c => c.Index == s.CameraIndex));

            Confidence = s.ConfidenceThreshold;
            ConfidenceText = s.ConfidenceThreshold.ToString("0.00", System.Globalization.CultureInfo.CurrentUICulture);
            HoldSeconds = s.HoldMs / 1000.0;
            HoldText = _loc.Format("Seconds", s.HoldMs / 1000.0);
            ZoomEnabled = s.ZoomEnabled;
            Preview = s.Preview;
            TikTokSound = s.TikTokSound;
            foreach (var toggle in Gestures)
            {
                toggle.Label = _loc.Get("Gesture_" + toggle.Gesture);
                toggle.IsEnabled = s.EnabledGestures.Contains(toggle.Gesture);
            }

            HotkeyText = s.ToggleHotkey;
            HotkeyOk = _app.HotkeyState == HotkeyState.Active;
            HotkeyStatus = _loc.Get(_app.HotkeyState switch
            {
                HotkeyState.Active => "HotkeyActive",
                HotkeyState.Busy => "HotkeyBusy",
                HotkeyState.Unsupported => "HotkeyUnsupported",
                _ => "HotkeyInvalid",
            });
            StartFolder = s.ResolvedStartFolder;
            ScreenshotFolder = s.ResolvedScreenshotFolder;
        }
        finally
        {
            _loading = false;
        }
    }

    private void Update(Func<AppSettings, AppSettings> change)
    {
        if (!_loading)
            _settings.Update(change);
    }

    partial void OnLanguageIndexChanged(int value) => Update(s => s with { Language = LanguageCodes[Math.Clamp(value, 0, 2)] });

    partial void OnThemeIndexChanged(int value)
    {
        if (value >= 0)
            Update(s => s with { Theme = ThemeValues[value] });
    }

    partial void OnCornerIndexChanged(int value)
    {
        if (value >= 0)
            Update(s => s with { OverlayCorner = CornerValues[value] });
    }

    partial void OnCameraPositionChanged(int value)
    {
        var cameras = CameraList;
        if (value >= 0 && value < cameras.Count)
            Update(s => s with { CameraIndex = cameras[value].Index });
    }

    partial void OnConfidenceChanged(double value) => Update(s => s with { ConfidenceThreshold = Math.Round(value, 2) });

    partial void OnHoldSecondsChanged(double value) => Update(s => s with { HoldMs = (int)Math.Round(value * 10) * 100 });

    partial void OnZoomEnabledChanged(bool value) => Update(s => s with { ZoomEnabled = value });

    partial void OnPreviewChanged(bool value) => Update(s => s with { Preview = value });

    partial void OnTikTokSoundChanged(bool value) => Update(s => s with { TikTokSound = value });

    private void OnGestureToggled(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GestureToggle.IsEnabled))
            Update(s => s with { EnabledGestures = Gestures.Where(g => g.IsEnabled).Select(g => g.Gesture).ToList() });
    }

    [RelayCommand]
    private void ApplyHotkey()
    {
        var text = Hotkey.TryParse(HotkeyText, out var hotkey) ? hotkey!.ToString() : HotkeyText.Trim();
        Update(s => s with { ToggleHotkey = text });
        Load();
    }

    [RelayCommand]
    private Task RefreshCameras() => _app.RequestCamerasAsync();

    [RelayCommand]
    private async Task ChooseStartFolder()
    {
        if (PickFolder is not null && await PickFolder(StartFolder) is { } folder)
            Update(s => s with { StartFolder = folder });
    }

    [RelayCommand]
    private void DefaultStartFolder() => Update(s => s with { StartFolder = null });

    [RelayCommand]
    private async Task ChooseScreenshotFolder()
    {
        if (PickFolder is not null && await PickFolder(ScreenshotFolder) is { } folder)
            Update(s => s with { ScreenshotFolder = folder });
    }

    [RelayCommand]
    private void DefaultScreenshotFolder() => Update(s => s with { ScreenshotFolder = null });

    [RelayCommand]
    private void Reset() => _settings.ResetToDefaults();
}
