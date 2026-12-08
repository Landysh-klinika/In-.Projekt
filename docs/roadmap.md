# Roadmap

> **Status: draft**, to be agreed with the project owner. Order follows the rule from the
> requirements: mandatory functionality first, "(optional)" items after it.
> Mark items `[x]` when done and log it in [CHANGELOG.md](CHANGELOG.md).

## Stage 0 — Project setup
- [x] Documentation skeleton, `CLAUDE.md`
- [x] Resolve Q1 (repository layout, ADR 0004), Q8 (testing approach, ADR 0005)
- [x] Solution / project skeleton for the C# app and the Python service (ADR 0014)

## Stage 1 — Gesture service (mandatory gestures)
- [x] Resolve Q3 (classification, ADR 0006), Q5 (IPC protocol, ADR 0008), Q6 (debounce location, ADR 0007)
- [x] Step 1: protocol module, WebSocket server, fake keyboard mode, monitor tool (ADR 0016)
- [x] Step 2: camera capture, MediaPipe, open palm / like / dislike, threshold / hold / cooldown
  (`REQ §1.1`, `§1.2`)
- [x] Step 3: swipes, one-hand heart, two-hand frame zoom, gesture pipeline, dynamic scenario +
  fixture (ADR 0019)
- [ ] Tune with on-screen feedback: swipes right / up (1 of 3 in the recording), late squeeze zoom,
  false zoom in natural movements (ADR 0019)
- [x] Step 4: low-light warning by brightness or FPS (`§1.5`), camera list (ADR 0013), preview
  window (ADR 0011), exit on stdin EOF together with the app (ADR 0020)
- [x] Live check of the preview window with the owner (2026-12-06)
- [x] Live check of palm / like / dislike with a real hand — scripted test, 6/6 with rules (ADR 0018)
- [ ] Confirm the rules on a second recorded session (another time / lighting / person)

## Stage 2 — Main application core
- [x] Step 2a (ADR 0021): settings JSON (`§9`), protocol client + contract tests, service
  supervisor (start, free port, 3 restarts, manual restart, exit with the app), recognition
  on/off button (`§1.2–1.4`), main window with service / camera / hand / low light / last gesture,
  UI in Russian / Polish / English with live switching (`§8`)
- [x] Step 2b (ADR 0022): click-through overlay indicator with the last gesture, global hotkey
  Ctrl+Alt+G, light / dark / system theme, settings window (applies immediately) with camera
  choice, thresholds, gestures, hotkey, folders, preview
- [x] Compare emoji with own vector gesture icons — outline icons chosen (ADR 0023)

## Stage 3 — File explorer (`§2`)
- [x] Navigation, selection, root-folder rule, edge cases (ADR 0024)
- [x] Grid / list, sorting, filter, image thumbnails + disk cache; view / sort / filter remembered
- [x] Mouse and keyboard duplication; viewer placeholder with previous / next and close
- [x] Video / PDF thumbnails (stage 4)

## Stage 4 — Viewers (`§3`, ADR 0025)
- [x] Images: fit, zoom 1–8× and pan with the frame gesture, wheel, drag, keys
- [x] PDF (PDFtoImage 5.2.1): page by page, zoom 50–400 %, sharper re-render after zoom
- [x] Video and audio (LibVLC, frames drawn by Avalonia): pause with open palm, progress bar, seek
- [x] PDF / video thumbnails
- [ ] DOCX — postponed by the owner (placeholder for now; ADR 0010 if taken up again)

## Stage 5 — TikTok (`§4`, main feature, ADR 0026)
- [x] Resolve Q4 (WebView2, ADR 0009) and Q13 (right column)
- [x] Avalonia.Controls.WebView with a persistent profile, TikTok column 9:16 on the right
- [x] Gestures: next / previous, pause, like, dislike closes; selectors in `tiktok.json`; offline message
- [x] Secret button + Ctrl+Shift+T to open
- [x] Q14: launch gesture — secret two-hand "T" (ADR 0030)

## Stage 6 — System actions and feedback (ADR 0027)
- [x] Screenshot with the heart: screen with the app, PNG in the screenshot folder, popup with a thumbnail (`§5.1`)
- [x] Help screen with the gestures ("?" button, F1) (`§8`)
- [x] Camera preview window in the service (`§8`, ADR 0011 — done in stage 1)

## Stage 7 — Packaging
- [x] Resolve Q7 (installer) — Inno Setup, Program Files, self-contained .NET (ADR 0037)
- [x] PyInstaller build of the service, single installer (`§10`) — `installer/build.ps1`
- [x] Application icon (ADR 0036)
- [ ] Check latency ≤ 300 ms and CPU ≤ 30 % (`§10`) — tool ready
  (`uv run python -m gesture_service.tools.bench --seconds 40`); swipe delay from recordings done;
  the live run (40 s of gestures) is postponed by the owner

## Stage 8 — Optional features
- [ ] Shutdown with confirmation (`§5.2`)
- [ ] Mouse mode (`§6`)
- [ ] Digit input and "six seven" easter egg (`§7`)
- [x] Audio formats MP3 / WAV (`§3.1`) — done in stage 4 (LibVLC)
- [x] Player volume: slider, mute, Up / Down / M, kept in settings (`§3.4`, ADR 0040)
