# 0026. TikTok section: right column, Avalonia WebView, selectors in a config file

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** refines 0009 (WebView2), resolves Q13; Q14; REQ §4, gesture mapping #1, #2, #4, #5

## Context

Stage 5: the TikTok feed inside the app (`REQ §4`). ADR 0009 chose Edge WebView2 behind an
abstraction. The owner asked that TikTok gets a part of the screen when it starts (Q13). The user
must be able to watch TikTok without mouse and keyboard, so opening it needs a gesture too.

Findings: the official **Avalonia.Controls.WebView 12.1.2** (AvaloniaUI, MIT, built for Avalonia 12)
uses WebView2 on Windows and WebKit on macOS / Linux, supports JavaScript, persistent profile folders,
cookies and print-to-PDF. The TikTok web feed (checked in a browser on 2026-12-06) has stable
`data-e2e` attributes: `feed-navigation-next` / `feed-navigation-prev` buttons, `like-icon` in each
`recommend-list-item-container`, `feed-video`; without login TikTok shows a login dialog.

## Options considered

- Layout (Q13): a column on the right of the main window / a separate window at the screen edge /
  the whole window.
- WebView: Avalonia.Controls.WebView / own WebView2 hosting.
- Opening TikTok by gesture: a "TikTok" tile in the root folder / a separate gesture / button only.

## Decision

Agreed with the project owner:

- **Right column in the main window**, width 9:16 of the content height (min 320 px), the explorer
  stays on the left. While the column is open, all gestures go to TikTok (`REQ §4.2`): swipe right /
  up — next video, swipe left / down — previous (`REQ` gesture #2 names left / right; up / down follow
  the feed's own direction), open palm — pause / resume the visible video, like — like it, dislike —
  close the column (back to the explorer).
- **Avalonia.Controls.WebView 12.1.2** (`NativeWebView`) — still WebView2 on Windows as in ADR 0009,
  through a cross-platform control instead of an own wrapper. The WebView is created on first open and
  kept, its profile folder is `%LOCALAPPDATA%\HandMouse\webview`: the user logs in to TikTok in the page
  and the session persists; the app never handles the password (`REQ §4.1`).
- **Opening**: a launch gesture will be invented later (open question Q14). For now an inconspicuous
  "secret" button — a small unlabelled icon at the right of the status bar, 25 % opacity, fully
  visible on hover — and the shortcut `Ctrl+Shift+T`.
- **Selectors in `tiktok.json`** (`REQ §4.3`) next to the app; `%APPDATA%\HandMouse\tiktok.json`
  overrides it; missing / broken files fall back to built-in defaults. Actions run as small scripts
  in the page: click the first matching next / previous / like element (fallback: scroll to the
  neighbouring feed item), play / pause the most visible video. Selectors are embedded as JSON so they
  cannot break the script.
- No internet → "No internet connection" with a "Retry" button instead of the page (`REQ §4.3`).

## Consequences

- If TikTok changes its markup, only `tiktok.json` needs updating.
- The WebView is a native window: nothing can be drawn over the column; the overlay indicator is a
  separate window anyway (ADR 0009).
- Q14: choose and implement a launch gesture (service + app).
