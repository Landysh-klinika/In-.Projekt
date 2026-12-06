# 0027. Screenshot with the heart gesture, help screen

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0019, 0022, REQ §5.1, §8

## Context

Stage 6: the "heart" gesture takes a screenshot of the whole screen, saved as PNG to
"Pictures/Screenshots" with date and time in the name, followed by a notification with a thumbnail
(`REQ §5.1`); a help screen with the gesture list opened from the menu (`REQ §8`). Open points: which
screen with several monitors, and how to show the notification.

## Options considered

- Screen: the screen with the app window / all monitors together / the primary monitor.
- Notification: own popup window / Windows system toast (needs an app registration with an
  AppUserModelID, Windows only, hidden in "Do not disturb").

## Decision

Agreed with the project owner:

- **The screen with the main window** (on a single-monitor laptop — the whole screen).
- **Own popup** in the indicator's style next to its corner: thumbnail, "Screenshot saved", file
  name; topmost, click-through, closes after 4 s. The overlay indicator is hidden during the capture.

Implementation and defaults (reported to the owner):
- The heart is a global action: it takes a screenshot on every page and also while TikTok is open.
- Capture: Win32 GDI `BitBlt` with `CAPTUREBLT` (Windows; other OSes show "could not be taken" for
  now). PNG via Avalonia's encoder. File `Screenshot_yyyy-MM-dd_HH-mm-ss.png` (`_2`, `_3`, ... if a
  file with that name exists) in the screenshot folder from settings (default Pictures/Screenshots,
  created if missing).
- Help: a window opened with a "?" button in the status bar and F1 (the app has no menu): icon, name
  and description of each gesture plus the keyboard / mouse equivalents, in the UI language. The
  TikTok launch is not listed (secret, Q14).

## Consequences

- macOS / Linux screen capture is to be added with the other ports.
