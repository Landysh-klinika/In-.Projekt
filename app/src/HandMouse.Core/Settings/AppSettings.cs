using System.Text.Json.Serialization;
using HandMouse.Core.Protocol;

namespace HandMouse.Core.Settings;

/// <summary>User settings stored in a local JSON file (REQ §9).</summary>
public sealed record AppSettings
{
    /// <summary>UI language: "pl" (default), "ru", "en" (REQ §8, ADR 0021, 0039).</summary>
    public string Language { get; init; } = "pl";

    public int CameraIndex { get; init; }

    public double ConfidenceThreshold { get; init; } = 0.7;

    public int HoldMs { get; init; } = 500;

    public int CooldownMs { get; init; } = 1000;

    public IReadOnlyList<string> EnabledGestures { get; init; } = GestureNames.Mandatory;

    public bool ZoomEnabled { get; init; } = true;

    public bool Preview { get; init; }

    /// <summary>Sound on in the TikTok feed (ADR 0035); shown in the settings as "Autoplay with sound" so the
    /// secret TikTok section is not given away (ADR 0042).</summary>
    public bool TikTokSound { get; init; } = true;

    /// <summary>Volume of the video / audio player, 0..100 (ADR 0040).</summary>
    public int MediaVolume { get; init; } = 100;

    /// <summary>Video / audio player muted (ADR 0040).</summary>
    public bool MediaMuted { get; init; }

    /// <summary>Recognition on at start-up (REQ §2.3: the camera turns on at launch).</summary>
    public bool RecognitionEnabled { get; init; } = true;

    /// <summary>WebSocket port; 0 = any free port on every start (ADR 0021).</summary>
    public int ServicePort { get; init; }

    /// <summary>Global hotkey that toggles recognition (REQ §1.4, ADR 0021).</summary>
    public string ToggleHotkey { get; init; } = "Ctrl+Alt+G";

    /// <summary>"System" (default), "Light" or "Dark" (REQ §8).</summary>
    public string Theme { get; init; } = "System";

    /// <summary>Screen corner of the recognition indicator: TopLeft, TopRight, BottomLeft, BottomRight.</summary>
    public string OverlayCorner { get; init; } = "BottomRight";

    /// <summary>Explorer view: "Grid" (default) or "List"; one for all folders (ADR 0024).</summary>
    public string ExplorerView { get; init; } = "Grid";

    /// <summary>Explorer sort: "Name" (default), "Modified", "Type", "Size".</summary>
    public string ExplorerSort { get; init; } = "Name";

    /// <summary>Explorer filter: "All" (default), "Documents", "Images", "Video", "Audio".</summary>
    public string ExplorerFilter { get; init; } = "All";

    /// <summary>Start folder of the explorer; null = the user's Pictures folder (REQ §2.1).</summary>
    public string? StartFolder { get; init; }

    /// <summary>Screenshot folder; null = Pictures/Screenshots (REQ §5.1).</summary>
    public string? ScreenshotFolder { get; init; }

    [JsonIgnore]
    public string ResolvedStartFolder => StartFolder ?? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

    [JsonIgnore]
    public string ResolvedScreenshotFolder => ScreenshotFolder ?? System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");

    public ServiceConfig ToServiceConfig() => new(
        CameraIndex,
        ConfidenceThreshold,
        HoldMs,
        CooldownMs,
        // the secret "T" is always on: it is not a settings toggle (ADR 0030)
        EnabledGestures.Contains(GestureNames.TPose) ? EnabledGestures : [.. EnabledGestures, GestureNames.TPose],
        ZoomEnabled,
        CursorStream: false,
        Preview);
}
