# Roadmap

> **Status: draft**, to be agreed with the project owner. Order follows the rule from the
> requirements: mandatory functionality first, "(optional)" items after it.
> Mark items `[x]` when done and log it in [CHANGELOG.md](CHANGELOG.md).

## Stage 0 — Project setup
- [x] Documentation skeleton, `CLAUDE.md`
- [ ] Resolve Q1 (repository layout), Q8 (testing approach)
- [ ] Solution / project skeleton for the C# app and the Python service

## Stage 1 — Gesture service (mandatory gestures)
- [ ] Resolve Q3 (classification), Q5 (IPC protocol), Q6 (debounce location)
- [ ] Camera capture, error on unavailable camera (`REQ §1.1`)
- [ ] Hand landmarks, mandatory gestures 1–7 (`REQ` Gesture mapping, `§1.2`)
- [ ] WebSocket server and message format (`§1.3`)
- [ ] Low-light warning (`§1.5`)

## Stage 2 — Main application core
- [ ] Shell, settings JSON (`§9`), themes (`§8`)
- [ ] Service lifecycle: start, 3 restarts, manual restart, on/off toggle + hotkey (`§1.2–1.4`)
- [ ] Recognition indicator and last-gesture display (`§8`)

## Stage 3 — File explorer (`§2`)
- [ ] Navigation, selection, root-folder rule, edge cases
- [ ] Grid / list, sorting, filter, thumbnails + cache
- [ ] Mouse and keyboard duplication

## Stage 4 — Viewers (`§3`)
- [ ] Images, zoom and pan
- [ ] PDF; DOCX after Q2
- [ ] Video (and audio, optional) with progress bar

## Stage 5 — TikTok (`§4`, main feature)
- [ ] Resolve Q4 (WebView)
- [ ] Embedded feed, gesture control, selectors in config, offline message

## Stage 6 — System actions and feedback
- [ ] Screenshot with notification (`§5.1`)
- [ ] Help screen, camera preview window (`§8`)

## Stage 7 — Packaging
- [ ] Resolve Q7 (installer)
- [ ] PyInstaller build of the service, single installer (`§10`)
- [ ] Check latency ≤ 300 ms and CPU ≤ 30 % (`§10`)

## Stage 8 — Optional features
- [ ] Shutdown with confirmation (`§5.2`)
- [ ] Mouse mode (`§6`)
- [ ] Digit input and "six seven" easter egg (`§7`)
- [ ] Audio formats MP3 / WAV (`§3.1`)
