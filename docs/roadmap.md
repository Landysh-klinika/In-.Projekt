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
- [ ] Live check of the preview window with the owner
- [x] Live check of palm / like / dislike with a real hand — scripted test, 6/6 with rules (ADR 0018)
- [ ] Confirm the rules on a second recorded session (another time / lighting / person)

## Stage 2 — Main application core
- [ ] Shell, settings JSON (`§9`), themes (`§8`), camera list from the service (ADR 0013)
- [ ] Service lifecycle: start, 3 restarts, manual restart, on/off toggle + hotkey (`§1.2–1.4`)
- [ ] Recognition indicator and last-gesture display (`§8`)

## Stage 3 — File explorer (`§2`)
- [ ] Navigation, selection, root-folder rule, edge cases
- [ ] Grid / list, sorting, filter, thumbnails + cache
- [ ] Mouse and keyboard duplication

## Stage 4 — Viewers (`§3`)
- [ ] Images, zoom and pan during the frame gesture (ADR 0012)
- [ ] PDF; DOCX via HTML → PDF (ADR 0010)
- [ ] Video (and audio, optional) with progress bar

## Stage 5 — TikTok (`§4`, main feature)
- [x] Resolve Q4 (WebView2, ADR 0009)
- [ ] Embedded feed, gesture control, selectors in config, offline message

## Stage 6 — System actions and feedback
- [ ] Screenshot with notification (`§5.1`)
- [ ] Help screen; camera preview window in the service (`§8`, ADR 0011)

## Stage 7 — Packaging
- [ ] Resolve Q7 (installer; deferred until this stage)
- [ ] PyInstaller build of the service, single installer (`§10`)
- [ ] Check latency ≤ 300 ms and CPU ≤ 30 % (`§10`)

## Stage 8 — Optional features
- [ ] Shutdown with confirmation (`§5.2`)
- [ ] Mouse mode (`§6`)
- [ ] Digit input and "six seven" easter egg (`§7`)
- [ ] Audio formats MP3 / WAV (`§3.1`)
