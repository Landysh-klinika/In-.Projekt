# Decisions

Every decision made on the project is recorded here as an ADR (Architecture Decision Record):
one file per decision, `NNNN-short-title.md`, using [template.md](template.md).

Rules:
- A decision is recorded **after** it is agreed with the project owner. Before that it lives in
  "Open questions" below, with the options under discussion.
- ADRs are not rewritten after acceptance. If a decision changes, write a new ADR and mark the old one
  `Superseded by NNNN`.
- Every new ADR is also mentioned in [../CHANGELOG.md](../CHANGELOG.md).

## Index

| # | Title | Status | Date |
|---|-------|--------|------|
| [0001](0001-documentation-structure.md) | Documentation structure | Accepted | 2026-12-05 |
| [0002](0002-language-policy.md) | Language policy | Accepted | 2026-12-05 |
| [0003](0003-git-workflow.md) | Git workflow | Accepted | 2026-12-05 |
| [0004](0004-repository-layout-and-naming.md) | Repository layout and naming (resolves Q1) | Accepted | 2026-12-05 |
| [0005](0005-testing-approach.md) | Testing approach (resolves Q8) | Accepted | 2026-12-05 |
| [0006](0006-gesture-classification.md) | Gesture classification method (resolves Q3) | Accepted, built-in classifier part superseded by 0018 | 2026-12-05 |
| [0007](0007-gesture-debounce-in-service.md) | Hold time, cooldown and threshold in the service (resolves Q6) | Accepted | 2026-12-05 |
| [0008](0008-ipc-protocol.md) | IPC protocol, continuous zoom (resolves Q5) | Accepted | 2026-12-05 |
| [0009](0009-webview2-for-tiktok.md) | Edge WebView2 for TikTok (resolves Q4) | Accepted, control refined by 0026 | 2026-12-05 |
| [0010](0010-docx-rendering.md) | DOCX rendering via HTML and PDF (resolves Q2) | Accepted | 2026-12-05 |
| [0011](0011-camera-preview-in-service.md) | Camera preview window shown by the service (resolves Q9) | Accepted | 2026-12-05 |
| [0012](0012-pan-during-frame-gesture.md) | Panning during the frame gesture (resolves Q10) | Accepted | 2026-12-05 |
| [0013](0013-camera-listing-by-service.md) | Camera list provided by the service (resolves Q11) | Accepted | 2026-12-05 |
| [0014](0014-project-skeleton-tooling.md) | Project skeleton tooling and versions | Accepted | 2026-12-05 |
| [0015](0015-line-endings.md) | LF line endings enforced with .gitattributes | Accepted | 2026-12-05 |
| [0016](0016-gesture-service-structure.md) | Gesture service structure: model, threads, fake mode, hold behaviour | Accepted, model file superseded by 0018 | 2026-12-05 |
| [0017](0017-camera-backend-directshow.md) | DirectShow camera backend on Windows (resolves Q12) | Accepted | 2026-12-05 |
| [0018](0018-static-gestures-by-landmark-rules.md) | Static gestures by landmark rules; Hand Landmarker only | Accepted | 2026-12-05 |
| [0019](0019-dynamic-gestures.md) | Swipes, one-hand heart and two-hand zoom frame | Accepted | 2026-12-06 |
| [0020](0020-service-lifecycle-light-cameras.md) | Exit with the app, camera list library, low-light rule | Accepted | 2026-12-06 |
| [0021](0021-app-core-languages-service-host.md) | App core: UI languages, starting the service, hotkey, settings | Accepted | 2026-12-06 |
| [0022](0022-overlay-icons-settings-window.md) | Overlay indicator, gesture icons, settings window | Accepted, icon part superseded by 0023 | 2026-12-06 |
| [0023](0023-outline-gesture-icons.md) | Outline vector gesture icons instead of emoji | Accepted | 2026-12-06 |
| [0024](0024-file-explorer.md) | File explorer: window layout, thumbnails cache, viewer placeholder | Accepted | 2026-12-06 |
| [0025](0025-viewers.md) | Viewers: PDFtoImage for PDF, LibVLC frames for video, DOCX postponed | Accepted | 2026-12-06 |
| [0026](0026-tiktok-section.md) | TikTok section: right column, Avalonia WebView, selectors in a config file (resolves Q13) | Accepted | 2026-12-06 |
| [0027](0027-screenshot-and-help.md) | Screenshot with the heart gesture, help screen | Accepted | 2026-12-06 |
| [0028](0028-gesture-tuning-heart-swipes-zoom.md) | Gesture tuning: heart rule, simpler swipes, smoothed zoom | Accepted | 2026-12-06 |
| [0029](0029-zoom-animation-and-camera-light.md) | Zoom animation in the app; camera frame rate depends on the light | Accepted | 2026-12-06 |
| [0030](0030-secret-t-gesture-opens-tiktok.md) | Secret two-hand "T" gesture opens TikTok (resolves Q14) | Accepted | 2026-12-06 |
| [0031](0031-t-gesture-top-palm-faces-camera.md) | "T" gesture: the top hand faces the camera | Accepted | 2026-12-06 |
| [0032](0032-stricter-pause-and-low-light-warning.md) | Stricter pause (still palm, 2 s); clearer low-light warning | Accepted | 2026-12-06 |
| [0033](0033-swipes-at-high-fps-and-inside-the-frame.md) | Swipes: start from a moving hand, count a lost hand, vertical swipes inside the frame | Accepted | 2026-12-06 |
| [0034](0034-pointing-up-down-and-faster-alternation.md) | Pointing up / down as the vertical "swipe"; faster left / right alternation | Accepted | 2026-12-07 |
| [0035](0035-tiktok-feed-direction-and-sound.md) | TikTok: swipe down = next video; sound on (settings toggle) | Accepted | 2026-12-07 |
| [0036](0036-app-icon.md) | Application icon: open palm with a mouse cursor | Accepted | 2026-12-07 |
| [0037](0037-installer-inno-setup.md) | Installer: Inno Setup, Program Files, self-contained .NET, PyInstaller service (resolves Q7) | Accepted | 2026-12-07 |
| [0038](0038-single-version.md) | One project version in Directory.Build.props, used by the installer | Accepted | 2026-12-07 |
| [0039](0039-polish-default-language.md) | Polish is the default language of the app and the installer | Accepted | 2026-12-08 |
| [0040](0040-player-volume.md) | Player volume: slider, mute, Up / Down / M, kept in settings | Accepted | 2026-12-08 |
| [0041](0041-libvlc-background-loading.md) | LibVLC loads in the background: warm-up at start, "Loading" in the player | Accepted | 2026-12-08 |
| [0042](0042-hide-tiktok-mentions.md) | No visible TikTok mentions outside the TikTok section | Accepted | 2026-12-08 |

## Open questions

Questions to discuss before the corresponding work starts. When one is resolved, it moves to an ADR
and is removed from this list.

| ID | Question | Options on the table | Needed before |
|----|----------|----------------------|---------------|
