# 0022. Overlay indicator, gesture icons, settings window

- **Status:** Accepted; the icon part is superseded by 0023
- **Date:** 2026-12-06
- **Related:** 0009, 0021, REQ §1.4, §8, §9

## Context

Stage 2 step 2b: the recognition indicator in a screen corner (`REQ §8`, a separate topmost window
per ADR 0009), gesture icons ("icon and name"), light / dark themes and the settings screen
(`REQ §9`).

## Options considered

- Indicator: click-through, corner chosen in settings / a draggable widget that catches clicks.
- Icons: emoji / own vector icons.
- Settings: separate window applying changes immediately / window with Save and Cancel / a section
  inside the main window.

## Decision

Agreed with the project owner:

- **Indicator**: small dark, semi-transparent panel, topmost, **click-through** (Win32
  `WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`; no-op on other OSes for
  now), never takes focus, not in the taskbar or Alt+Tab. Corner in settings (`overlayCorner`,
  default bottom right), placed in the primary screen's working area with a 16 px margin. Shows a
  camera dot (green on / grey off / red problem), 📷, ✋ (dimmed when no hand), 💡 for low light, a
  note when recognition is off or the service has a problem, and the last gesture (icon + name) for
  2 s. The app shuts down with the main window (`ShutdownMode.OnMainWindowClose`), not the last one.
- **Icons: emoji for now** (🖐 ⬅ ➡ ⬆ ⬇ 👍 👎 🫰 🔍); own vector icons are drawn in parallel to compare
  (separate session) and may replace them later with a new ADR.
- **Settings: a separate window, changes apply and save immediately** (`SettingsService.Update`),
  with "Reset all settings". Sections: interface (language, theme System / Light / Dark, indicator
  corner), recognition (camera from the service's list + refresh, confidence 0.50–0.95, hold time
  0.5–1.5 s, hotkey with status, mandatory gestures on / off, frame zoom, preview window), folders
  (start folder, screenshot folder; default = Pictures, Pictures/Screenshots).
- The main window's language selector moved to the settings window; the main window shows a
  "Settings" button and the hotkey hint.

Implementation notes:
- `AppController` keeps app-wide state on the UI thread and applies settings changes: language,
  theme (`RequestedThemeVariant`), service `config` when recognition fields change, hotkey
  re-registration.
- Global hotkey: Win32 `RegisterHotKey` with a null window on a dedicated thread with its own message
  loop (`MOD_NOREPEAT`); the result (active / invalid / busy / unsupported) is shown in settings.

## Consequences

- New UI strings go into all three `.resx` files (75 strings now).
- Overlay positioning uses the primary screen only; multi-monitor choice can come later.
