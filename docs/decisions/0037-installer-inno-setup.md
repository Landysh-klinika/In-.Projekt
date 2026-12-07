# 0037. Installer: Inno Setup, Program Files, self-contained .NET, PyInstaller service

- **Status:** Accepted
- **Date:** 2026-12-07
- **Related:** 0009 (WebView2), 0020, 0021 (service locator), REQ §10, resolves Q7

## Context

Stage 7: the app must be installed with a single installer (`REQ §10`); the gesture service must not
need Python or uv on the user's PC. Q7 (installer tooling) was deferred until this stage.

## Options considered

- Tool: Inno Setup / Velopack (installer + updates, needs an update server) / WiX (MSI).
- Install scope: per user (`%LOCALAPPDATA%\Programs`, no admin) / all users (Program Files, admin).
- .NET: self-contained in the installer / require the .NET 10 Desktop Runtime.

## Decision

Agreed with the project owner:

- **Inno Setup 6** (`installer/HandMouse.iss`), **installed for all users into Program Files**
  (admin rights at install), **.NET self-contained** (win-x64).

Implementation (reported to the owner):
- `installer/build.ps1` builds everything: the gesture service with PyInstaller
  (`gesture-service/gesture-service.spec`, one folder, console exe started hidden by the app) into
  `installer/out/gesture-service`, the app with `dotnet publish -r win-x64 --self-contained
  -p:DebugType=none` into `installer/out/app`, then `ISCC` -> `installer/out/HandMouse-Setup-<ver>.exe`.
  `installer/out/` is not in git.
- The installer puts the service into `{app}\gesture-service\`, where `ServiceLocator` (ADR 0021)
  finds it; user data stays in `%APPDATA%` / `%LOCALAPPDATA%\HandMouse`.
- Wizard languages ru / pl / en; Start-menu shortcut, optional desktop shortcut, uninstaller, the app
  icon (ADR 0036).
- WebView2 is not bundled: it is part of Windows 11 and current Windows 10. If the installer does not
  find it (registry `EdgeUpdate\Clients\{F3017226-...}`), it offers to open the download page; only
  the TikTok section needs it.
- LibVLC is shipped for win-x64 only (`VlcWindowsX86Enabled` / `VlcWindowsArm64Enabled` false: -190 MB);
  native `.pdb` files of SkiaSharp are excluded.
- PyInstaller is a dev dependency of the service (`uv add --dev pyinstaller`); `matplotlib` must stay
  in the build (mediapipe imports it).

## Consequences

- Setup ~150 MB (installed ~530 MB: service ~313 MB - MediaPipe, OpenCV; app ~220 MB).
- Building the installer needs Inno Setup 6 on the build PC (`winget install JRSoftware.InnoSetup`).
- No automatic updates; a new version is installed over the old one (same AppId).
