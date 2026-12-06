# 0009. Edge WebView2 for the TikTok section

- **Status:** Accepted; the WebView control is refined by 0026 (Avalonia.Controls.WebView)
- **Date:** 2026-12-05
- **Related:** Q4, 0010, REQ §4, §8, §10, §11

## Context

The TikTok section (`REQ §4`, main feature) needs an embedded browser that plays TikTok videos, keeps
the login session and lets the app control the page via JavaScript. The requirements recommended a
CefGlue-based WebView for Avalonia.

Risk found during discussion: standard CEF/Chromium builds used by CefGlue usually ship **without
proprietary codecs (H.264/AAC)**, which TikTok videos use; videos may not play without a custom CEF
build. CefGlue also adds ~150–200 MB to the installer.

## Options considered

1. **Edge WebView2 on Windows behind an abstraction** — preinstalled on Windows 10/11, plays H.264,
   no installer growth. Native window: Avalonia cannot draw on top of it ("airspace").
2. **CefGlue** — cross-platform now, but codec risk and large size.
3. **Prototype both first**, decide afterwards.

## Decision

Agreed with the project owner: option 1.

- `HandMouse.Core` defines a browser abstraction (navigate, execute script, events); the Windows
  implementation uses WebView2 hosted in Avalonia. Linux/macOS implementations come later.
- WebView2 user data folder lives in the app's user folder, so the TikTok session persists
  (`REQ §4.1`); the app never stores the login or password.
- The recognition indicator and gesture feedback (`REQ §8`) are shown in a separate transparent
  topmost overlay window, so they are visible over WebView2 and over other content.
- `REQ §11` stack table updated in both the `.docx` and `requirements.md`.

## Consequences

- If WebView2 Runtime is missing (rare on Windows 10), the installer must install the Evergreen runtime.
- WebView2 is also used to render DOCX to PDF (ADR 0010).
- Cross-platform support of the TikTok section is deferred.
