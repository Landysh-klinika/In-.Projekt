# Architecture

> **Status: draft.** Derived from the requirements ([requirements.md](requirements.md), `REQ §1`, `§10`, `§11`).
> Anything marked *(open)* is not decided yet — see the open questions in
> [decisions/README.md](decisions/README.md). Update this file whenever an ADR changes the architecture.

## 1. Overview

The system consists of two local processes on the user's computer:

```
┌──────────────────────────────────────────┐        WebSocket (localhost, JSON)        ┌──────────────────────────────┐
│  Main application (C#, .NET 10, Avalonia)│ ◀──────────────────────────────────────── │  Gesture service (Python)    │
│                                          │   gesture events, cursor coordinates      │                              │
│  • UI: explorer, viewers, TikTok, overlay│ ──────────────────────────────────────▶   │  • Webcam capture (OpenCV)   │
│  • Gesture → action dispatch             │   control commands (start/stop, config)   │  • MediaPipe hand landmarks  │
│  • Service lifecycle supervisor          │                                           │  • Gesture classification    │
│  • Settings (JSON)                       │                                           │  • Hold time / cooldown      │
└──────────────────────────────────────────┘                                           └──────────────────────────────┘
          │ starts / restarts / stops the service process (REQ §1.2, §1.3)                        │ camera frames stay in memory
          ▼                                                                                        ▼ (REQ §1.1, §10)
```

- The **main application** owns the UI and all user-visible behaviour. It starts the gesture service
  as a child process, supervises it (up to 3 restarts on connection loss, `REQ §1.3`) and stops it on exit.
- The **gesture service** owns the camera. It turns frames into discrete gesture events and, in mouse
  mode, a stream of fingertip coordinates. It never writes frames to disk or sends them anywhere.

## 2. Main application (C#)

`HandMouse.Core` (no UI): `Protocol/` — messages and JSON serializer (contract-tested against
`docs/protocol-examples`); `Settings/` — `AppSettings`, `SettingsStore`
(`%APPDATA%\HandMouse\settings.json`); `Service/` — `ServiceLocator` (bundled exe or `uv run` in the
source tree), `ProcessServiceLauncher` (`--port N --exit-on-stdin-eof`, stdin kept open, stderr to
`%LOCALAPPDATA%\HandMouse\logs\service.log`), `WebSocketServiceConnector`, `ServiceSupervisor`
(start, connect, config / control, up to 3 restarts, manual restart; ADR 0021).

`HandMouse.App`: `Localization/` — `Localizer` + `{loc:Tr Key}` over `Resources/Strings*.resx`
(ru / pl / en, live switch); `Services/AppController` — app-wide state on the UI thread, applies
settings (language, theme, service config, hotkey); `Platform/` — `GlobalHotkey` (Win32
`RegisterHotKey`), `ClickThrough` (overlay window styles); `Views/` — `MainWindow`,
`OverlayWindow` (indicator), `SettingsWindow`; `ViewModels/` for each (ADR 0021, 0022).
`HandMouse.Core/Explorer` (ADR 0024): `ExplorerModel` (navigation, edge cases, sort, filter),
`IFileSystem` / `PhysicalFileSystem`, `ViewerPlaylist`. In `HandMouse.App`: `MainWindowViewModel` is the
shell (current page + status bar), pages derive from `PageViewModel` (`ExplorerViewModel`,
`ViewerViewModel` placeholder) and get gestures from `AppController.GestureCommand` and keys from the
window; `Services/ThumbnailService` keeps the disk cache.
Viewers (ADR 0025): `HandMouse.Core/Viewers/ZoomPanState` (frame-gesture zoom / pan, tested);
`ViewerViewModel` hosts content view models (`ImageContentViewModel`, `PdfContentViewModel` with
PDFtoImage, `MediaContentViewModel` with LibVLC + `Viewers/VideoFrameSink`, `PlaceholderContentViewModel`
for DOCX); `Views/ZoomPanHost` applies zoom / pan to any content, animated towards the
target by `HandMouse.Core/Viewers/ZoomPanAnimation` (ADR 0029).
TikTok (ADR 0026): `HandMouse.Core/TikTok` — `TikTokConfig` (`tiktok.json`, user override) and
`TikTokScripts` (page scripts per action, tested); `TikTokViewModel` + `Views/TikTokPanel` (NativeWebView,
profile `%LOCALAPPDATA%\HandMouse\webview`) in a right column of the main window; the shell routes
gestures to TikTok while it is open.
Screenshots and help (ADR 0027): `HandMouse.Core/Screenshots/ScreenshotNaming`, `Platform/ScreenCapture`
(GDI), `Services/ScreenshotService`, `Views/ScreenshotToast`, `Views/HelpWindow` + `HelpViewModel`.
`HandMouse.Core/Settings` also has `SettingsService` (current settings, save + change event) and
`Hotkey` (parse / format `Ctrl+Alt+G`).

| Area | Responsibility | Requirement |
|------|----------------|-------------|
| Shell / navigation | Switch between Explorer, Viewer, TikTok sections | §2, §3, §4 |
| Gesture input | WebSocket client, message parsing, mapping gesture → command for the active section | §1.3 |
| Explorer | Folder listing, selection model, grid/list, sorting, filter, thumbnails + cache | §2 |
| Viewers | PDF and DOCX (DOCX → HTML → PDF, ADR 0010), images with zoom/pan (ADR 0012), video/audio | §3 |
| TikTok | Browser abstraction, WebView2 on Windows (ADR 0009); gesture → DOM actions via selectors from a config file | §4 |
| System actions | Screenshot, shutdown (optional), mouse emulation (optional) | §5, §6 |
| Overlay / feedback | Separate transparent topmost overlay window for the indicator and last gesture (ADR 0009); help screen, themes. Camera preview is a service window (ADR 0011) | §8 |
| Settings | Load/save JSON in the user's folder | §9 |

UI pattern: MVVM with CommunityToolkit.Mvvm. Every gesture-driven action must also be reachable by
mouse and keyboard (`REQ §2.1`).

Gesture dispatch idea: each section (Explorer, Viewer, TikTok) implements a common "gesture target"
interface; the shell routes incoming gestures to the active section. This keeps the
"same gesture — different action per context" table (`REQ` Gesture mapping) in one place per section.

## 3. Gesture service (Python)

Pipeline per frame (target ≥ 15 FPS at 640×480, `REQ §1.1`):

1. Capture frame (OpenCV) — selected camera from settings.
2. MediaPipe: up to 2 hands, 21 landmarks each, handedness.
3. Classify static gestures (palm, like, dislike, heart, …) and dynamic gestures (swipe, frame) from
   the landmark trajectory over the last 0.3–0.7 s.
4. Apply confidence threshold (default 0.7), hold time (≥ 0.5 s for static), cooldown (1 s per gesture).
5. Emit event over WebSocket.

Modules (`gesture-service/gesture_service/`, ADR 0016):

| Module | Role |
|--------|------|
| `__main__.py` | CLI (`--port`, `--fake`, `--autostart`, `--model`), wiring |
| `server.py` | WebSocket server, one client, thread-safe `publish` |
| `service.py` | Handles `config` / `control` / `list_cameras`, connect / disconnect |
| `protocol.py` | Message builders and parser of app messages |
| `worker.py` | Recognition thread: camera → recognizer → filter → messages, `status` |
| `camera.py` | OpenCV capture (DirectShow on Windows), mirrored RGB frames, camera errors, camera list |
| `light.py` | Brightness, FPS meter, low-light monitor with hysteresis (ADR 0020) |
| `preview.py` | Preview window: frame + hand skeleton + status lines (ADR 0011) |
| `recognizer.py` | MediaPipe Hand Landmarker (VIDEO mode) → `HandObservation` (real hand, landmarks, rule gesture) |
| `rules.py` | Landmark rules: open palm, like, dislike, one-hand heart, L-shape (ADR 0018, 0019) |
| `dynamics.py` | Swipe detector (one tracked hand) and two-hand frame zoom tracker (ADR 0019) |
| `pipeline.py` | Per-frame logic: zoom → swipes → static gestures; shared by worker and replays |
| `gesture_filter.py` | Threshold, hold time (once per hold; palm 1.5 s), cooldown, enabled list |
| `fake.py` | Keyboard backend for `--fake` |
| `tools/monitor.py` | Dev client that prints all messages (`--preview`, `--list-cameras`) |
| `tools/diagnose.py` | Scripted live test of static gestures + landmark recorder for fixtures |
| `models/` | `hand_landmarker.task` (pinned, in git) |

Classification: MediaPipe Hand Landmarker finds hands and 21 landmarks; static gestures (palm, like,
dislike) are classified by our landmark rules (ADR 0018); swipes, frame and heart will use the same
landmarks. Threshold, hold time and cooldown are applied in the service using values from the app's
`config` message (ADR 0007).

## 4. IPC protocol (WebSocket, JSON)

Base format from `REQ §1.3`:

```json
{ "gesture": "like", "hand": "right", "confidence": 0.92, "timestamp": 1764950400123, "position": { "x": 0.51, "y": 0.42 } }
```

Full specification: [protocol.md](protocol.md) (ADR 0008). The service is the WebSocket server on
`127.0.0.1`; the app connects with the port it passed via `--port`. Message types: `hello`, `gesture`,
`zoom` (continuous frame zoom), `cursor`, `status` (service → app); `config`, `control` (app → service).

## 5. Repository layout (ADR 0004)

```
app/
  HandMouse.slnx            (+ global.json, Directory.Build.props, Directory.Packages.props)
  src/
    HandMouse.App/          Avalonia UI
    HandMouse.Core/         UI-independent logic (gesture dispatch, explorer model, settings, IPC client)
  tests/
    HandMouse.Core.Tests/   xUnit
gesture-service/
  pyproject.toml            (+ uv.lock, .python-version = 3.12)
  gesture_service/          Python package
  tests/                    pytest, landmark fixtures in tests/fixtures/
docs/
docx/
```

Testing approach: ADR 0005 (unit tests, landmark fixtures, protocol contract tests, fake gesture service).

## 6. Non-functional constraints to keep in mind

- Gesture → action latency ≤ 300 ms (`REQ §10`).
- CPU ≤ 30 % on a mid-range PC during recognition.
- Windows 10/11 first; do not use Windows-only APIs without an abstraction (Linux/macOS later).
- Single installer; Python service shipped pre-built with PyInstaller.
- Privacy: no frames on disk or network — this applies to logs and debug tooling too.
