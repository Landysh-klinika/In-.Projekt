# 0021. App core: UI languages, starting the service, hotkey, settings

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0002, 0013, 0017, 0020, REQ §1.2–1.4, §8, §9

## Context

Stage 2 (main application core) needed decisions the requirements and earlier ADRs left open:
the UI language (ADR 0002 left it open), how the app finds and starts the gesture service and picks
the port, what kind of hotkey toggles recognition (`REQ §1.4`), and the scope of the first pass.

## Options considered

- UI language: Russian with resource files / Russian + English now / English only. The owner added:
  three languages — Polish, Russian, English.
- Language switch: immediately without a restart / after a restart.
- Starting the service: auto-detect (bundled next to the app, otherwise the source tree with uv) and
  any free port / an explicit command in settings and fixed port 8765.
- Hotkey: global / only while the window is focused.
- Scope: the app ↔ service link first (2a), overlay / hotkey / themes / settings screen later (2b) /
  the whole stage at once.

## Decision

Agreed with the project owner:

- **UI languages: Polish, Russian, English**, chosen in settings and switched **without a restart**.
  Default for now — Russian; later — Polish. Added to the requirements (`REQ §8`) in both the `.docx`
  and `requirements.md`. Strings live in `Resources/Strings.resx` (Russian, neutral),
  `Strings.pl.resx`, `Strings.en.resx`; XAML uses `{loc:Tr Key}`, view models use `Localizer`.
- **Service start**: `ServiceLocator` looks for `gesture-service/gesture-service(.exe)` next to the app
  (installed), otherwise the nearest parent folder with `gesture-service/pyproject.toml` and runs
  `uv run --quiet python -m gesture_service` there (development). Port: setting `servicePort`,
  `0` (default) = any free port on every start. Always `--exit-on-stdin-eof` with stdin kept open
  (ADR 0020).
- **Restarts** (`REQ §1.3`): on a lost connection or process exit the supervisor restarts the
  service up to 3 times in a row, then shows the error and a "restart" button. A connection that
  lived ≥ 60 s resets the counter. A protocol version mismatch fails at once without restarts.
- **Hotkey: global**, default `Ctrl+Alt+G`, changeable in settings — because the TikTok WebView2
  takes keyboard focus, mouse mode controls other programs, and turning the camera off must always be
  possible. Windows `RegisterHotKey` behind an abstraction; in-window key on other OSes for now.
  Implemented in step 2b.
- **Scope**: step 2a first (settings, protocol client, service supervisor, simple main window with
  status, recognition toggle, last gesture, language), step 2b later (overlay indicator, hotkey,
  themes, settings screen, camera choice).

Defaults chosen during implementation (reported to the owner):
- Settings: `%APPDATA%\HandMouse\settings.json` (camelCase JSON, atomic save; a broken file is kept as
  `settings.json.bak` and defaults are used). Service log: `%LOCALAPPDATA%\HandMouse\logs\service.log`
  (service stderr only — never frames).
- Recognition is on at start-up (`REQ §2.3`), setting `recognitionEnabled`; the toggle in the window
  is not persisted.
- WebSocket client: built-in `ClientWebSocket`; no DI container or logging framework yet.

## Consequences

- Every new UI string goes into all three `.resx` files.
- Installer (Q7) must place the PyInstaller build in `gesture-service/` next to `HandMouse.exe`.
