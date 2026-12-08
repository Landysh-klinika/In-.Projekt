# Changelog

Log of all actions and changes on the project, newest first. Every working session adds an entry.
Decisions are referenced by ADR number (see [decisions/README.md](decisions/README.md)).

Entry format:

```
## YYYY-MM-DD
### Added / Changed / Removed / Decided
- What was done (files) — why.
```

## 2026-12-08 (version 0.2.1, installer)

### Changed
- `app/Directory.Build.props`: version 0.2.1 (owner's choice): TikTok mentions hidden, plain window
  title. Installer rebuilt: `installer/out/HandMouse-Setup-0.2.1.exe`.

### Verified
- Owner: the renamed setting, the help texts, no tooltip and the window title look right.

## 2026-12-08 (TikTok stays secret, ADR 0042)

### Changed
- Settings checkbox "Sound in TikTok" renamed to "Autoplay with sound" (ru / pl / en); it still
  controls the TikTok sound only (`TikTokSound`).
- Help: thumbs up / down texts no longer mention TikTok (ru / pl / en); the inconspicuous TikTok
  button in the main window has no tooltip.
- Main window title is just "HandMouse" (owner's request; was "HandMouse — wireless mouse
  from hands", ru / pl / en).
- Build: 0 warnings; 106 C# tests pass.

### Decided
- ADR 0042 - no visible TikTok mentions outside the TikTok section.

## 2026-12-08 (project presentation)

### Added
- `docs/presentation/HandMouse-prezentacja.pptx`: 17-slide presentation in Polish for Politechnika
  Lubelska (biomedical engineering): goal, use cases (medicine, presentations, events, home),
  comparison tables, features, gestures, architecture, technologies, recognition, non-functional
  requirements, testing, limitations and plans. Slide numbers, muted palette, text 17-22 pt, dashed
  frames for screenshots, non-breaking spaces after single-letter words. Author name is a
  placeholder ("Imię Nazwisko").
- Owner's feedback applied: TikTok removed (secret feature), slides "non-functional requirements"
  and "testing" removed (too technical), goals rewritten from the owner's text; 15 slides now.
- Slide 14 is now "Plany rozwoju" only (limitations removed): six numbered plan cards.

## 2026-12-08 (version 0.2.0, installer)

### Changed
- `app/Directory.Build.props`: version 0.2.0 (owner's choice): Polish by default, player volume,
  background LibVLC loading.
- Installer rebuilt: `installer/out/HandMouse-Setup-0.2.0.exe`.

## 2026-12-08 (no freeze on the first media file, ADR 0041)

### Fixed
- The window froze for a couple of seconds when the first audio / video file was opened (LibVLC was
  created on the UI thread). `Vlc.LoadAsync()` creates it on a thread pool thread, warmed up when the
  main window opens; the player waits for it with a "Loading…" notice (`Media_Loading`, ru / pl / en).
  `App.axaml.cs`, `Viewers/Vlc.cs`, `MediaContentViewModel`, `MediaContentView.axaml`.

### Verified
- Owner: volume slider, mute, keys and the kept volume work (ADR 0040); the first media file opens
  without a freeze. Build: 0 warnings; 106 C# tests pass.

### Decided
- ADR 0041 - LibVLC warm-up at start plus background loading in the player.

## 2026-12-08 (player volume, ADR 0040)

### Added
- Video / audio player: volume slider (0-100 %) and mute button next to the time; keys Up / Down
  (+-5 %) and M (mute). Moving the volume up unmutes. Volume and mute are kept in the settings
  (`MediaVolume`, `MediaMuted`) for all files and the next start. `HandMouse.Core/Viewers/MediaVolume.cs`,
  `MediaContentViewModel`, `MediaContentView.axaml`, strings `Media_Mute` / `Media_Volume` (ru / pl /
  en), `MediaVolumeTests` (106 C# tests pass).
- Requirements §3.4: the volume item - in both the `.docx` and `docs/requirements.md`.

### Changed
- `docs/roadmap.md`: "Audio formats MP3 / WAV" marked done (it was done in stage 4), volume item.

### Decided
- ADR 0040 - player volume controls and keeping the volume in the settings.

## 2026-12-08 (Polish by default, ADR 0039)

### Changed
- Requirements §8: default interface language is Polish (was "Russian, later Polish") - in both
  `docx/ТЗ — Беспроводная мышь из ручек.docx` and `docs/requirements.md`.
- App: `AppSettings.Language` defaults to `"pl"`; `Localizer` starts in Polish and falls back to it
  for an unknown language. Saved settings keep their language. Tests updated.
- `installer/HandMouse.iss`: the wizard opens in Polish (`LanguageDetectionMethod=none`, Polish
  first); the language dialog is always shown and still offers Russian and English.
- `CLAUDE.md`, `docs/decisions/README.md` (ADR 0039). Installer rebuilt.

### Decided
- ADR 0039 - Polish by default in the app and the installer; the installer language is not passed
  to the app.

## 2026-12-07 (project version, ADR 0038)

### Changed
- `app/Directory.Build.props`: `<Version>0.1.0</Version>` - the single version of the app and the
  installer.
- `installer/build.ps1` reads it and passes `/DAppVersion=` to ISCC; `installer/HandMouse.iss` has no
  own version and fails without it.
- `docs/decisions/README.md` (ADR 0038), `CLAUDE.md` (how to release a version).
- Installer rebuilt: `installer/out/HandMouse-Setup-0.1.0.exe`.

### Decided
- ADR 0038 - one version in `Directory.Build.props`, raised by hand before a release; the git commit
  stays in the product version of `HandMouse.exe` (`0.1.0+<commit>`).

## 2026-12-07 (latency / CPU measurement, stage 7)

### Added
- `gesture_service/tools/bench.py`: live camera -> recognizer -> pipeline loop without WebSocket;
  prints FPS, time between frames, recognition / gesture-logic / frame-to-message time (mean, p50,
  p95, max), CPU of the process and the events. Frames are not saved.

### Verified
- Swipe delay on recordings (from the fastest moment of the movement to the event): p50 125 ms
  (session 6, ~28 FPS), 140 ms (session 2), 219 ms (session 7); single swipes up to 0.7-0.9 s when
  the hand keeps moving. Static gestures fire after their intended hold (0.5 s; pause 2 s).
- The live run of `bench` (40 s in front of the camera) and the app's CPU are postponed by the owner.

## 2026-12-07 (installer, stage 7, ADR 0037)

### Added
- `gesture-service/gesture-service.spec` (PyInstaller, one folder), PyInstaller as a dev dependency;
  `installer/HandMouse.iss` (Inno Setup: Program Files, ru / pl / en, shortcuts, uninstaller, WebView2
  check), `installer/build.ps1`; `installer/out/` in `.gitignore`; ADR 0037.
- Inno Setup 6.7.3 installed on the build PC (winget, with the owner's permission).

### Changed
- `HandMouse.App.csproj`: LibVLC for win-x64 only.
- `docs/decisions/README.md` (Q7 resolved), `docs/roadmap.md`, `CLAUDE.md` (installer command).

### Verified
- The PyInstaller service started without a camera: `hello` (protocol 3), `status` without error, exit
  code 0 on stdin EOF. The first build failed (`matplotlib` excluded, mediapipe imports it) - fixed.
- `installer/build.ps1`: `installer/out/HandMouse-Setup-0.1.0.exe`, 149 MB.
- Owner installed it (Program Files) and checked the installed app: everything works (the bundled
  service starts without uv / the source tree).

### Decided
- ADR 0037 — Inno Setup, all users / Program Files, self-contained .NET; resolves Q7.

## 2026-12-07 (application icon, ADR 0036)

### Added
- `docs/design/tools/make_app_icon.py` (three concepts, preview `docs/design/app-icon-options.png`),
  `app/src/HandMouse.App/Assets/app.ico` (16-256 px), `docs/design/app-icon.png`; ADR 0036.

### Changed
- `HandMouse.App.csproj`: `ApplicationIcon`; main / settings / help windows use `app.ico`.

### Removed
- `Assets/avalonia-logo.ico` (template logo).

### Decided
- ADR 0036 — the owner chose concept 2: open palm with a mouse cursor.

### Verified
- `dotnet build` 0 warnings.

## 2026-12-07 (TikTok: silence when the column is closed)

### Changed
- Owner: closing the TikTok column must stop the sound (the WebView stays alive to keep the feed
  position, so the video kept playing). `TikTokViewModel.OnIsOpenChanged`: on close
  `TikTokScripts.Silence` pauses and mutes all videos; on open the sound setting is applied again and
  `TikTokScripts.Resume` plays the video in view (`TikTokAction.Resume`). + 1 test (95 C# tests);
  ADR 0035 consequence, no new decision.

### Verified
- Owner: TikTok sound and feed direction work (ADR 0035). `dotnet build` 0 warnings, `dotnet test`
  95 passed. Owner's live check: closing the column silences TikTok, reopening resumes the video.

## 2026-12-07 (TikTok: feed direction and sound, ADR 0035)

### Changed
- `TikTokViewModel`: swipe down / finger down = next video, swipe up = previous (owner's request).
- `TikTokPanel`: WebView2 started with `--autoplay-policy=no-user-gesture-required`.

### Added
- `TikTokScripts.Sound` (keeps the visible videos unmuted while on) + 2 tests (94 C# tests);
  settings `TikTokSound` (default on), checkbox "Sound in TikTok" (ru / pl / en, 121 strings);
  ADR 0035.

### Verified
- `dotnet build` 0 warnings, `dotnet test` 94 passed. Not checked live yet (sound in the real feed).

### Decided
- ADR 0035 — in TikTok down = next video; sound on with a settings toggle.

## 2026-12-07 (pointing up / down, faster alternation, ADR 0034)

### Verified
- Owner's live check after ADR 0033: short swipes are missed; left / right and left / down were
  sometimes confused. Recording `session7_short.jsonl`: the hand rests at the bottom of the frame and
  is lost for 0.4-0.55 s while swiping, up to ~1 s in vertical swipes; alternating left / right every
  ~1.2 s lost the left swipes to the 1.5 s opposite-direction block. A first take of the recording was
  deleted at the owner's request (a phase done wrong).

### Added
- Rules `point_up` / `point_down`, sent as `swipe_up` / `swipe_down` (`pipeline.STATIC_ALIASES`);
  `diagnose --scenario short` / `point`; fixtures `session7_short.jsonl`, `session8_point.jsonl`;
  4 tests; ADR 0034.

### Changed
- Opposite-direction block 1 s (was 1.5 s); static gestures ignore a hand only above 1.0 frame/s (was
  0.5). `docs/protocol.md`.
- Requirements gesture table #3: swipe up / down inside the frame or the index finger pointing up /
  down — in both the `.docx` and `docs/requirements.md`. Help texts for up / down (ru / pl / en).

### Verified
- `pytest` 128 passed, ruff clean. Sessions 1-8: session 7 alternation L R R R L R L R (was L R R R R),
  session 8 pointing up 5 for 4, down 3 of 4, no dislike while pointing down.
- Owner's live check: pointing up / down and swipes work in general.

### Decided
- ADR 0034 — index finger up / down as the vertical "swipe"; opposite-direction block 1 s.

## 2026-12-06 (swipes at ~30 FPS, ADR 0033)

### Verified
- Owner: a swipe needs many attempts, also at ~30 FPS with good light. Recording
  `session6_swipes.jsonl` (~28 FPS): right swipes 3 of 7, up 0 - the hand is raised and swipes in one
  motion (start not at rest), the blurred hand is lost at the end; up / down swipes start below /
  leave through the bottom of the frame.

### Changed
- `dynamics.py`: a swipe may start from a hand moving up to 0.7 frame/s (`START_SPEED`, was 0.5); a
  pending swipe fires when its hand is lost >= 0.15 of the frame from the edge in its direction (not
  swipes down, `LOST_EDGE_MARGIN`). Tried and dropped: counting swipes from / out of the frame edge
  with an open palm (up 5 of 5, but raising / lowering the hand became swipes).
- Help texts for swipe up / down: raise the palm into the frame first, swipe and stop inside it.
- Tests: session 2 natural +1 known false swipe, session 4 one known raise as swipe up.

### Added
- `diagnose --scenario swipes`, fixture `session6_swipes.jsonl` + 2 tests, 3 synthetic tests;
  ADR 0033.

### Verified
- `pytest` 124 passed, ruff clean; session 6: left 7 / 7, right 7 / 7. Not checked live yet.

### Decided
- ADR 0033 — vertical swipes are made inside the frame.

## 2026-12-06 (stricter pause, low-light warning, ADR 0032)

### Verified
- Owner's live test in a dark room: swipes work poorly at low FPS, and the open palm fires a pause
  while the hand waits before a swipe or after a missed swipe.

### Changed
- Gesture service: pause hold 2 s (`MIN_HOLD_MS`), the hold restarts when the palm moves > 0.1 of the
  frame (`GesturePipeline._check_palm_still`, `GestureFilter.restart`); a sharp movement (> 0.8
  frame/s) of a hand in the frame for >= 300 ms blocks the pause for 2 s (`SwipeDetector.speed`,
  `track_age`). `docs/protocol.md`.
- App: low-light warning with an icon and advice in the status bar, "Low light" text in the indicator;
  strings `LowLight` (new text), `LowLightShort` (new), `Help_open_palm` (2 s, still) — 120 strings.

### Added
- 3 tests (pause needs 2 s, restarts when the palm moves, blocked after a sharp unrecognized movement);
  ADR 0032.

### Verified
- `pytest` 119 passed, ruff clean; sessions 1-5: each open-palm phase of session 1 pauses once, no
  pause in swipe phases. `dotnet build` 0 warnings, `dotnet test` 92 passed. Not checked live yet.

### Decided
- ADR 0032 — stricter pause (still palm 2 s, block after any sharp movement), clearer low-light
  warning.

## 2026-12-06 (settings: zoom icon)

### Changed
- `Views/SettingsWindow.axaml`: the "Zoom with a two-hand frame" checkbox shows the zoom icon like the
  gesture toggles above it (owner's remark). `dotnet build` 0 warnings; checked by the owner.

## 2026-12-06 (secret "T" gesture for TikTok, ADR 0030)

### Added
- `diagnose --scenario t`; recording `session5_t.jsonl` (lamp on, ~30 FPS) + 7 tests; rule
  `rules.t_pose` / `find_t_pose`; gesture `t_pose` (protocol v3, `hand: "both"`); fake-service key T.
- C#: `GestureNames.TPose`, always added to `enabled_gestures`; the T opens TikTok
  (`MainWindowViewModel`); `SecretGestureTests` (3 tests).
- ADR 0030.

### Changed
- Protocol version 2 -> 3 (`docs/protocol.md`, `docs/protocol-examples/hello.json`, `config.json` with
  `t_pose`), service and app.
- Pipeline: the two hands of a T give no one-hand gestures; swipes are dropped while a T is seen;
  hold 800 ms for the T.
- Requirements §4.1: the TikTok section is opened with the secret "T" or the secret button — in both
  the `.docx` and `docs/requirements.md`.
- `docs/decisions/README.md`: ADR 0030 in the index, Q14 removed from the open questions.

### Verified
- `pytest` 116 passed, ruff clean; `dotnet build` 0 warnings, `dotnet test` 92 passed.
- Session 5: T fired 3 of 3, no swipe while forming it, no T in any other phase of sessions 1-5.
- Seen in session 5 (not changed): at ~30 FPS clapping / rubbing hands fired 3 false swipes and the
  L-frame phase one; to be watched in the live check.
- Owner's live check: a perfectly flat (palm-down) top hand is not found by MediaPipe (seen
  edge-on), so the T is not recognized -> ADR 0031: the top hand faces the camera; requirements §4.1
  wording updated in the `.docx` and `requirements.md`, no code change.
- Owner's live check with the top palm to the camera: the T opens TikTok.

### Decided
- ADR 0031 — the top hand of the T is turned with the palm to the camera.
- ADR 0030 — the "T" only opens TikTok, secret (not in the help, not a toggle); resolves Q14.

## 2026-12-06 (gesture tuning, ADR 0028, 0029)

### Verified
- Owner's live check of stage 6: the heart almost never fires (seen as like / dislike), so the
  screenshot could not be checked; like / dislike work well; the zoom frame works but is jerky; swipes
  fire only after many attempts, sometimes in the wrong direction. Help window not checked yet.
- Rules on `session2_dynamic.jsonl`: the heart rule matches ~40 % of the heart frames.
- New recording `session3_tune.jsonl` (owner): the camera gave only ~8 FPS (session 2: ~15 FPS);
  the hand was found in 13-27 % of the frames of the right / up / heart phases - while moving, the
  blurred hand is lost. Before the changes: heart 0 of 4, left swipes fired as 3 x swipe_right.
- After the changes (`pytest` 105 passed, ruff clean), events per phase:
  - session 3: heart 1 (was 0, no likes), like 3, dislike 1, swipe left 6 with no wrong direction
    (was 3 x right); right / up / down — nothing fires (hand not seen).
  - session 2: left 5, up 1, down 3 (was 3 / 1 / 2), heart 2; right 0 + 2 wrong lefts (slow right
    swipes ~0.5 frame/s are below the speed limit, their return movements fire); natural movements:
    one false swipe (track jumps between two similar hands).
  - session 1 (static): unchanged, every gesture fires once.
- Owner's live check in the app after the changes (afternoon light): the heart works (screenshot
  taken), left / right swipes are more stable, up / down swipes still work poorly, zoom is
  smoother but needs more work. Help window still not checked.
- New recording `session4_vertical.jsonl` (up / down swipes, zoom): still ~7.5 FPS. Camera probe
  (frames not stored): auto exposure gives 7.5 FPS at brightness ~60; manual exposure gives 30 FPS
  but an almost black picture - the room is too dark for this webcam, software cannot fix it. The
  camera was left in auto exposure (checked). In most up swipes the hand is not seen while moving.
- Zoom out started late: during the 300 ms hold the hands already move, and the base was the frame
  size at the start. Now the base is the median size of the held frame and the smoothing weight
  depends on the time between frames (time constant 120 ms) - less lag at ~8 FPS. Session 4: zoom in
  x1.33-1.67 (4 of 4), zoom out x0.78 / x0.44 (was x0.71 / x0.51 with a later start); session 2:
  zoom out x0.91 (was x1.08). `pytest` 107 passed (+2 tests on session 4).
- ADR 0029: up / down swipes to be checked again with more light; zoom animated in the app -
  `HandMouse.Core/Viewers/ZoomPanAnimation` + 4 tests (89 C# tests), `ZoomPanHost` follows it on every
  screen frame (mouse drag shown at once). `dotnet build` 0 warnings, `dotnet test` 89 passed.
  `docs/architecture.md`, `docs/decisions/README.md`.
- Owner's live check with a lamp in front (after ADR 0029): everything works - heart (screenshot),
  like / dislike, swipes in all four directions, zoom in / out (smooth), help window. Stage 6 is
  verified.

### Added
- ADR 0028; `diagnose --scenario tune` (heart vs like / dislike, 5 swipes per direction);
  fixture `session3_tune.jsonl` + 3 tests; tests: heart with a bent index, swipe without a full stop,
  swipe at ~8 FPS with lost frames, zoom jitter ignored, zoom smoothing.

### Changed
- `rules.py`: heart = thumb tip on the upper index finger (`thumb_index_distance` < 0.6 palm
  sizes) + index tip raised above its knuckle + thumb tip far from the knuckle + middle / ring /
  pinky curled; the index finger may be bent. `thumbs_up` is capped by `1 - heart`.
- `dynamics.py` swipes: travel 15 % (x) / 12 % (y) of the frame, axis ratio 1.5, mean speed >= 0.7
  frame/s, the hand must be visible 100 ms before (2 frames at 8 FPS), start speed < 0.5, confirm
  when the hand slows below 0.8 inside the frame (no full stop), at least half of the movement samples
  with an open hand; tracking: a hand 2-3x smaller in place after a fast movement is the same hand,
  among hands of similar size the one nearest to the track is followed.
- `dynamics.py` zoom: exponential smoothing (0.35) of the frame size and center, dead zone 0.015
  scale / 0.006 frame.
- Tried and dropped: suppressing "return movements" by remembering small movements — it locked the
  detector into the wrong direction after a missed swipe.

### Decided
- ADR 0028 — heart rule rewritten (bent index allowed, like / dislike need the thumb off the index),
  simpler swipe detector, no fist gesture for now, zoom smoothing in the gesture service.

## 2026-12-06 (screenshot and help, stage 6)

### Added
- `HandMouse.Core/Screenshots/ScreenshotNaming` + 2 tests (85 C# tests).
- `HandMouse.App`: `Platform/ScreenCapture` (GDI BitBlt), `Services/ScreenshotService`,
  `Views/ScreenshotToast`, `Views/HelpWindow` + `HelpViewModel`; "?" button and F1; 14 new strings
  (119 in total).
- ADR 0027.

### Changed
- The heart gesture is handled globally (screenshot on any page and over TikTok).
- `docs/roadmap.md`, `docs/architecture.md`, `docs/decisions/README.md`, `CLAUDE.md`.

### Verified
- `dotnet build` 0 warnings, `dotnet test` 85 passed; the app starts and exits cleanly.
- Not verified yet: the screenshot (file, popup) and the help window — for the owner.

### Decided
- ADR 0027 — screenshot of the screen with the app, own popup with a thumbnail, help via "?" and F1.

## 2026-12-06 (TikTok, stage 5)

### Added
- Package Avalonia.Controls.WebView 12.1.2.
- `HandMouse.Core/TikTok`: `TikTokConfig`, `TikTokScripts` + 9 tests (83 C# tests).
- `HandMouse.App`: `tiktok.json` (copied next to the app), `TikTokViewModel`, `Views/TikTokPanel`; right
  column in the main window; secret TikTok button in the status bar; Ctrl+Shift+T; 2 new strings.
- ADR 0026; open question Q14 (launch gesture).

### Changed
- Gestures go to TikTok while its column is open.
- ADR 0009 marked as refined by 0026; Q13 resolved; `docs/roadmap.md`, `docs/architecture.md`, `CLAUDE.md`.

### Verified
- TikTok feed structure checked in the built-in browser (data-e2e attributes for next / previous /
  like / feed items; login dialog without an account).
- `dotnet build` 0 warnings, `dotnet test` 83 passed; the app starts and exits cleanly.
- Owner's check with the real TikTok page: column, gestures (next / previous, pause, like, close),
  reopening, persistent login — all correct.

### Decided
- ADR 0026 — right column 9:16, Avalonia.Controls.WebView with a persistent profile, secret button +
  Ctrl+Shift+T until a launch gesture is chosen, selectors in `tiktok.json`.

## 2026-12-06 (viewers, stage 4)

### Added
- Packages: PDFtoImage 5.2.1 (pinned), LibVLCSharp 3.10.2, VideoLAN.LibVLC.Windows 3.0.24.
- `HandMouse.Core/Viewers/ZoomPanState` + 6 tests (74 C# tests).
- `HandMouse.App`: `Viewers/Bitmaps`, `Viewers/Vlc` + `VideoFrameSink`, `Views/ZoomPanHost`, content view
  models and views for image, PDF, media (video / audio) and placeholder (DOCX); PDF and video thumbnails.
- ADR 0025.

### Changed
- Requirements §11: PDF viewing — PDFtoImage 5.2.1 instead of Docnet.Core, in both the `.docx` and
  `requirements.md`.
- `ViewerViewModel` hosts content; a file that fails to open returns to the explorer with a message.
- `docs/roadmap.md`, `docs/architecture.md`, `docs/decisions/README.md`, `CLAUDE.md`.

### Verified
- `dotnet build` 0 warnings, `dotnet test` 74 passed.
- Generated samples (2-page PDF, 3 s MP4, WAV, PNG): thumbnails created for the PDF (first page),
  the PNG and the MP4 (first frame "frame 0", ~15 s after start — LibVLC start-up); the app ran through
  a scripted key walk and exited with code 0; the owner's `settings.json` was changed for the test and
  restored.
- The key walk did not reach the app (another window was in front), so the viewers themselves were
  not verified by it; synthetic key presses to the desktop are not used any more. Viewers to be
  checked by the owner.
- Owner's first check: the viewer showed the content type name instead of the image. Cause: the
  content view models derived from `ObservableObject`, while the template `ViewLocator` builds views
  only for `ViewModelBase`. Fixed (`ViewerContentViewModel : ViewModelBase`).
- Owner's check after the fix: images, PDF, video and audio viewers work.

### Decided
- ADR 0025 — PDFtoImage 5.2.1, LibVLC frames drawn by Avalonia, DOCX postponed, whole stage at once.

## 2026-12-06 (file explorer, stage 3)

### Added
- `HandMouse.Core/Explorer`: `ExplorerModel`, `IFileSystem` / `PhysicalFileSystem`, `SupportedFormats`,
  `ViewerPlaylist`; settings `explorerView`, `explorerSort`, `explorerFilter`.
- `HandMouse.App`: `ExplorerView` / `ExplorerViewModel` (grid with thumbnails, list with type / date /
  size, toolbar, toasts), `ViewerView` / `ViewerViewModel` (placeholder), `PageViewModel`,
  `Services/ThumbnailService` (disk cache), gesture routing (`AppController.GestureCommand`) and notices
  on the overlay (`ShowNotice`).
- 27 new UI strings (102 in total).
- Tests: 18 explorer tests (navigation, no wrap, grid rows, list by 10, root, empty, no access, deleted
  folder, vanished folder, filter / sort, playlist, real file system). 68 C# tests.
- ADR 0024; open question Q13 (TikTok layout — owner's direction: give it a part of the screen).
- File-type icons `Icon.folder`, `Icon.document`, `Icon.image`, `Icon.video`, `Icon.audio` (outline +
  filled) from the icon session, added via the generator; existing icons unchanged; generator re-run
  reproduces the files byte-for-byte.

### Changed
- Main window: explorer on the whole window (maximized), status bar at the bottom instead of the
  status page.

### Verified
- `dotnet build` 0 warnings, `dotnet test` 68 passed.
- Live, on a generated test folder (12 images, a broken image, a subfolder, pdf / mp4 / txt): 12
  thumbnails created (256×170 JPEG, ~3 KB), none for the broken image; second start used the cache
  (0 new files); the app exited cleanly. The owner's `settings.json` was changed for the test and
  restored.
- Owner's check of the running app: gesture / keyboard / mouse navigation, grid and list, sort,
  filter, viewer placeholder, status bar, file-type icons — all correct.

### Decided
- ADR 0024 — explorer on the whole window with toolbar and status bar, disk thumbnail cache with a
  500 MB limit, viewer placeholder until stage 4, view / sort / filter remembered in settings.

## 2026-12-06 (outline gesture icons)

### Added
- From the parallel session "Vector gesture icons": `app/src/HandMouse.App/Assets/GestureIcons.axaml`
  (13 icons, outline + filled), `docs/design/gesture-icons-preview.svg`, `docs/design/gesture-icons.md`.
- `Views/IconConverter` (icon key → geometry); `GestureText.IconKey`.
- `docs/design/tools/make_gesture_icons.py` — icon generator (Skia path ops; run with
  `uv run --no-project --python 3.12 --with skia-python==144.1 ...`, see `docs/design/gesture-icons.md`).
- ADR 0023.

### Changed
- Emoji replaced by outline icons in the overlay (camera icon coloured by state, hand, low light,
  last gesture), the main window (last gesture) and the settings window (gesture list); icon
  dictionary merged in `App.axaml`.
- ADR 0022 marked as partly superseded.

### Verified
- Owner's check of step 2b: overlay, hotkey, settings window, themes — all working.
- `dotnet build` 0 warnings; the app starts with the icons and exits cleanly (exit code 0, service
  stopped).
- Icon generator re-run: `GestureIcons.axaml` and the preview SVG reproduced byte-for-byte.
- Owner's check of the icons in the running app (overlay, main window, settings) — correct.

### Decided
- ADR 0023 — outline vector icons (owner's choice after comparing with emoji and the filled variant).

## 2026-12-06 (app core, stage 2 step 2b)

### Added
- `HandMouse.Core/Settings`: `SettingsService` (shared current settings, immediate save, change
  event), `Hotkey` (parse / format); settings `theme`, `overlayCorner`, resolved default folders.
- `HandMouse.App`: `Services/AppController`, `Platform/GlobalHotkey` (Win32 `RegisterHotKey` on its own
  thread), `Platform/ClickThrough`, `Views/OverlayWindow` + `OverlayViewModel` (indicator),
  `Views/SettingsWindow` + `SettingsViewModel`, `ViewModels/GestureText` (emoji + localized names).
- 34 new UI strings in ru / pl / en (75 in total). Tests for settings service and hotkey parsing;
  50 C# tests.
- ADR 0022.
- Parallel session started to draw own vector gesture icons for comparison (owner's request).

### Changed
- Main window: "Settings" button and hotkey hint instead of the language selector; uses
  `AppController`. App shuts down with the main window (the overlay is a window too).
- `docs/architecture.md`, `docs/roadmap.md`, `CLAUDE.md`.

### Verified
- `dotnet build` 0 warnings, `dotnet test` 50 passed.
- Live: overlay window "HandMouse indicator" at the bottom right of the working area
  ((1800,974)-(1904,1016) on 1920×1032), click-through, topmost, tool window. Simulated Ctrl+Alt+G:
  recognition stopped and the camera was released; second press — camera on again.
- Found and fixed: the app did not exit when the main window was closed (the overlay kept it alive);
  after the fix the app exits and the service releases the camera.
- The settings window, overlay look, themes and corner switching were checked by the owner (see the
  next entry).

### Decided
- ADR 0022 — click-through overlay with corner in settings, emoji icons for now (own icons in
  parallel), settings window that applies changes immediately.

## 2026-12-06 (app core, stage 2 step 2a)

### Added
- Requirements §8: interface languages Polish / Russian / English, chosen in settings, switched
  without a restart, default Russian (later Polish) — in both `docx/ТЗ — Беспроводная мышь из ручек.docx`
  and `docs/requirements.md`.
- `HandMouse.Core`: `Protocol/Messages.cs`, `Protocol/ProtocolSerializer.cs`, `Settings/AppSettings.cs`,
  `Settings/SettingsStore.cs`, `Service/` (abstractions, `ServiceLocator`, `ProcessServiceLauncher`,
  `WebSocketServiceConnector`, `ServiceSupervisor`).
- `HandMouse.App`: `Localization/Localizer.cs`, `Localization/TrExtension.cs`,
  `Resources/Strings.resx` / `.pl.resx` / `.en.resx` (41 strings), new `MainWindow` and view model,
  composition in `App.axaml.cs` (settings → language → service supervisor → window; stop on exit).
- Tests: protocol contract tests on `docs/protocol-examples` (linked into the test project),
  settings store, service locator, supervisor with fake process / connection. 33 C# tests.
- ADR 0021.

### Changed
- `docs/architecture.md`, `docs/roadmap.md` (step 2a done, 2b listed), `CLAUDE.md`.

### Verified
- `dotnet build` 0 warnings, `dotnet test` 33 passed.
- Live: the app started the service itself (`uv run`, free port), connected, sent config and start,
  the camera opened; window title in Russian. Closing the window → the service got stdin EOF,
  released the camera and exited. Killing the app process (simulated crash) → the service exited by
  itself; no leftover processes.
- Owner's check of the running app: window contents, gestures in "last gesture", recognition
  on/off (camera released), live switching Russian / Polish / English, camera off on close — all correct.

### Decided
- ADR 0021 — UI in Polish / Russian / English with live switching (Russian default for now),
  service auto-detect + free port, up to 3 restarts then manual, global hotkey Ctrl+Alt+G (step 2b),
  step 2a first.

## 2026-12-06 (live check: preview window and full service)

### Verified
- Service + monitor `--preview`, 40 s, owner in front of the camera: the window "HandMouse - camera
  preview" was created by the service process; recognized through the full service pipeline:
  open palm ×2, heart, like, dislike (all right hand); one swipe_down while raising the hand at the
  start. Window closed and camera released after the client disconnected.
- Room light: brightness 40–77 but only 7.5 FPS, so `low_light` turned on by the FPS rule.
- Visual check by the owner: frame, hand skeleton over the hand, hand label and gesture, status lines
  — all correct.

## 2026-12-06 (gesture service, stage 1 step 4)

### Added
- `gesture_service/light.py` — brightness, FPS meter, low-light monitor with hysteresis.
- `gesture_service/preview.py` — preview window with the hand skeleton (`config.preview`).
- `camera.list_cameras()` via `cv2-enumerate-cameras` (new dependency); `list_cameras` now answers
  with real camera names.
- `--exit-on-stdin-eof` — the service exits when the app closes its stdin (app crash included).
- `tools/monitor.py --preview --list-cameras`.
- `tests/test_step4.py` — low light, preview drawing, camera list, real exit on stdin EOF. 97 tests.
- ADR 0020.

### Changed
- `worker.py` — FPS / brightness measurement, `low_light` in `status`, preview window, status log.
- `camera.py` — shared `BACKEND` constant (DirectShow / V4L2 / AVFoundation).
- `docs/protocol.md` (exit rule, `low_light` rule, camera list, hello example version 2),
  `docs/architecture.md`, `docs/roadmap.md`, `CLAUDE.md`.

### Verified
- `uv run pytest` 97 passed, ruff clean.
- Live (no hand, dark room at night): `cameras` = `USB2.0 HD UVC WebCam` (index 0) in ~70 ms;
  brightness 15–18, 7.5 FPS → `low_light=true` after 3 s; camera released and status reset after the
  client disconnected.
- Not verified live: the preview window.

### Decided
- ADR 0020 — exit on stdin EOF, `cv2-enumerate-cameras` for the camera list, low light by brightness
  or FPS with hysteresis.

## 2026-12-06 (dynamic gestures, stage 1 step 3)

### Added
- `gesture_service/dynamics.py` — swipe detector and two-hand frame zoom tracker.
- `gesture_service/pipeline.py` — per-frame gesture logic shared by the worker and fixture replays.
- `rules.py` — one-hand finger heart and L-shape; `recognizer.observation()` helper; hands sorted by
  size (closest first).
- `tools/diagnose.py --scenario dynamic` — scripted live test for swipes, heart, zoom, natural moves.
- `tests/fixtures/session2_dynamic.jsonl` + regression tests; `tests/handpose.py` synthetic poses;
  `tests/test_dynamics.py`. 88 tests in total.
- ADR 0019.

### Changed
- `gesture_filter.py` — open palm needs a 1.5 s hold.
- `worker.py` — uses `GesturePipeline` (emits gesture and zoom messages).
- `fake.py` — heart from one hand.
- Protocol version 1 → 2 (one-hand heart): `docs/protocol.md`, `protocol-examples/hello.json`,
  `PROTOCOL_VERSION`, `HandMouse.Core.Protocol.ProtocolInfo.Version` and tests.
- `docs/architecture.md`, `docs/roadmap.md`, `docs/decisions/README.md`.

### Verified
- Live dynamic session (1208 frames, 14.8 FPS) with the first implementation: only 1 swipe per
  phase, open palm fired between swipes, heart 0, zoom partly. Analysis of the recording: the hand is
  lost for 100–350 ms during fast swipes, fingers look bent while moving, handedness flips, the
  owner's heart and L-shape differ from the first rules.
- After tuning, replay of the same recording: swipes left 5 (no reverse), down 2, right 1, up 1;
  heart 2/2; spread zoom x1.23; squeeze zoom late (x1.05); one false zoom in natural movements;
  no pauses between swipes. Session 1 still 6/6.
- `uv run pytest` 88 passed, ruff clean; `dotnet test` after the protocol version bump.

### Decided
- ADR 0019 — open-hand swipes with movement rules, one-hand heart, two-hand L-frame zoom, palm hold
  1.5 s and blocked 2 s after swipes, opposite swipe blocked 1.5 s.

## 2026-12-05 (static gestures by landmark rules)

### Added
- `gesture_service/rules.py` — open palm / like / dislike from landmarks, scale-invariant, confidence 0..1.
- `gesture_service/tools/diagnose.py` — scripted live test (prompts in the terminal) + landmark
  recorder; replays a session through `GestureFilter`.
- `gesture_service/models/hand_landmarker.task` (extracted from the pinned bundle; SHA-256 in
  `models/README.md`).
- `tests/fixtures/session1_static.jsonl` — recorded live session (landmarks only) + regression test;
  tests for rules and handedness. 63 tests in total.
- ADR 0018.

### Changed
- `recognizer.py` — MediaPipe Hand Landmarker instead of Gesture Recognizer; gestures from rules;
  handedness label swapped to the real hand.
- `worker.py` — debug log shows hand, rule gesture, score and palm size on change.
- `tools/monitor.py` — timestamps on every line.
- ADR 0006 and 0016 marked as partly superseded by 0018; `docs/architecture.md`, `docs/roadmap.md`,
  `CLAUDE.md` updated.

### Removed
- `gesture_service/models/gesture_recognizer.task` (never committed).

### Verified
- Live test 2 (90 s): hand seen 19 times, no gesture fired. Diagnostic run: raw labels correct, but the
  hand was found only for ~0.3 s in 60 s.
- Detection variants (VIDEO 640×480 / VIDEO square / IMAGE): ~47 % of frames each — the square-frame
  hypothesis was wrong; the weak part was the built-in classifier (mostly `None`).
- Scripted test (683 frames, 14.6 FPS with 3 classifiers): hands found ~100 %; handedness swapped;
  built-in classifier would fire 2/6 gestures, landmark rules 6/6 with no false gestures
  (rules tuned on the same recording — second session still needed).
- Service with Hand Landmarker on the camera: opens, processes frames, releases the camera
  (frame dark again — brightness 17/255, 7.5 FPS, as in ADR 0017).

### Decided
- ADR 0018 — static gestures by landmark rules, Hand Landmarker model only, handedness swap,
  session recording kept as a fixture.

## 2026-12-05 (camera re-measurement)

### Verified
- Normal light, laptop webcam: raw capture DirectShow 29.4 FPS (opens in 1.2 s), MSMF 29.9 FPS
  (opens in 2.9 s); full service pipeline 29.8–29.9 FPS for 60 s; camera released after disconnect.
- Live gesture test: no hand appeared in the frame during the 60 s window (the test started before the
  owner had read the instructions) — gesture recognition with a real hand is still unverified.

### Decided
- ADR 0017 — DirectShow camera backend on Windows (resolves Q12); FPS drop in darkness handled as
  low light.

### Changed
- `docs/decisions/README.md` — Q12 removed; `docs/roadmap.md` — live gesture check added to step 4 list.

## 2026-12-05 (gesture service, stage 1 steps 1–2)

### Added
- `gesture-service/gesture_service/`: `protocol.py`, `server.py`, `service.py`, `worker.py`,
  `camera.py`, `recognizer.py`, `gesture_filter.py`, `fake.py`, `tools/monitor.py`.
- `gesture-service/gesture_service/models/gesture_recognizer.task` — MediaPipe model float16 v1
  (8.4 MB, SHA-256 in `models/README.md`).
- `docs/protocol-examples/` — one JSON example per message type, used by contract tests.
- Tests: protocol, contract, gesture filter, fake keys, server/service over a real WebSocket,
  recognizer on synthetic frames — 53 tests.
- ADR 0016; open question Q12 (camera backend on Windows).

### Changed
- `__main__.py` — real CLI: `--fake`, `--autostart`, `--model`, `--log-level`.
- `docs/protocol.md` — one client (close code 4001), initial state "stopped", invalid messages
  ignored, camera released on disconnect, once-per-hold.
- `docs/architecture.md` (service modules), `docs/roadmap.md` (steps), `CLAUDE.md`,
  `gesture-service/README.md` (commands).

### Verified
- `uv run pytest` — 53 passed; ruff check / format clean.
- Fake mode end to end: monitor client received hello, status, swipe, like, heart and a zoom session.
- Camera mode on the laptop webcam: camera opened on `control:start`, frames processed, camera
  released after the client disconnected. Measured only 7.5–8.9 FPS — the frame was dark (lens
  shutter closed, poor light). Raw capture: DirectShow 7.5 FPS, Media Foundation 30 FPS → Q12,
  to be re-measured in normal light.
- Live gesture recognition with a real hand not verified yet.

### Decided
- ADR 0016 — model in the repository (pinned v1), recognition thread + asyncio, keyboard fake mode,
  steps 1–2 first, static gestures fire once per hold.

## 2026-12-05 (line endings)

### Added
- `.gitattributes` — LF for all text files, CRLF for `*.bat` / `*.cmd` / `*.ps1`, binary for documents,
  images, media and model files.
- ADR 0015.

### Changed
- Working copies of 9 files with CRLF or mixed endings (Avalonia template files, `.gitignore`) converted
  to LF; repository content unchanged.
- `CLAUDE.md` — line-ending rule.

### Verified
- `git ls-files --eol`: all text files LF in index and working copy.
- `dotnet build` (0 warnings), `dotnet test` (2 passed), `uv run pytest` (4 passed), ruff clean.

### Decided
- ADR 0015 — LF line endings enforced with `.gitattributes`.

## 2026-12-05 (project skeleton)

### Added
- `app/` — C# solution `HandMouse.slnx`: `HandMouse.App` (Avalonia 12.2.1 MVVM, exe `HandMouse`),
  `HandMouse.Core` (`Protocol/ProtocolInfo.cs`: protocol version 1, default port 8765),
  `HandMouse.Core.Tests` (xunit.v3, 2 smoke tests); `global.json` (SDK 10.0.301, Microsoft.Testing.Platform),
  `Directory.Build.props`, `Directory.Packages.props`.
- `gesture-service/` — Python 3.12 package managed with uv: `pyproject.toml`, `uv.lock`,
  `gesture_service` (CLI `--port`, protocol constants), 4 pytest smoke tests, `tests/fixtures/`, README.
  Dependencies: mediapipe 1.3.0, opencv-contrib-python 5.1, websockets 17.4; dev: pytest, ruff.
- `.editorconfig` at the repo root; Python entries in `.gitignore`.
- ADR 0014.

### Changed
- Requirements §11: Python 3.11 → 3.12 with uv — in both the `.docx` and `requirements.md`.
- `CLAUDE.md` — build/test/run commands and conventions; `docs/architecture.md` layout;
  `docs/roadmap.md` — skeleton done.

### Verified
- `dotnet build` (0 warnings, 0 errors), `dotnet test` (2 passed), app window opens with title
  "HandMouse".
- `uv run pytest` (4 passed), `ruff check` and `ruff format --check` clean, mediapipe / cv2 / websockets
  import.

### Decided
- ADR 0014 — Python 3.12 + uv, Avalonia 12.2.1, .NET 10 pinned, skeleton only; `.slnx`, central package
  management, warnings as errors, xunit.v3 on Microsoft.Testing.Platform, `opencv-contrib-python` only.

## 2026-12-05 (discussion of open questions, part 2)

### Added
- ADR 0009–0013 in `docs/decisions/`.
- `docs/protocol.md` — `list_cameras` / `cameras` messages; panning via `zoom.center`; preview note.

### Changed
- Requirements §11 (stack): embedded browser → WebView2 behind an abstraction; DOCX viewing →
  DOCX → HTML → PDF. Applied to both `docx/ТЗ — Беспроводная мышь из ручек.docx` and
  `docs/requirements.md`.
- `docs/architecture.md`, `docs/roadmap.md` — follow ADR 0009–0013.
- `docs/decisions/README.md` — index updated; Q2, Q4, Q9, Q10, Q11 removed; Q7 marked deferred.

### Decided
- ADR 0009 — Edge WebView2 for TikTok behind a browser abstraction (CefGlue risk: no H.264 in standard
  builds, +150–200 MB); overlay as a separate topmost window.
- ADR 0010 — DOCX shown via DOCX → HTML → PDF (WebView2 print) → PDFium; one viewer for PDF and DOCX.
- ADR 0011 — camera preview is an OpenCV window of the service; frames never leave its process.
- ADR 0012 — zoomed image is panned by moving the frame gesture (`zoom.center`).
- ADR 0013 — camera list comes from the service (`list_cameras` / `cameras`).
- Q7 (installer) deferred by the owner until the packaging stage.

## 2026-12-05 (discussion of open questions)

### Added
- ADR 0004–0008 in `docs/decisions/`.
- `docs/protocol.md` — WebSocket protocol baseline, protocol_version 1.
- Open questions Q9 (camera preview), Q10 (panning a zoomed image), Q11 (camera listing).

### Changed
- `docs/architecture.md` — repository layout, classification method and protocol sections now follow
  the ADRs.
- `docs/roadmap.md` — Q1, Q3, Q5, Q6, Q8 marked resolved; dependencies on Q9, Q10 noted.
- `docs/decisions/README.md` — index updated; Q1, Q3, Q5, Q6, Q8 removed from open questions.
- `CLAUDE.md` — code name, layout, testing rules, link to `protocol.md`.

### Decided
- ADR 0004 — layout by component: `app/` (C# solution) and `gesture-service/` (Python); code name
  `HandMouse`; logic separated into `HandMouse.Core`.
- ADR 0005 — standard testing: xUnit + pytest, gesture tests on recorded landmark JSON (no images),
  protocol contract tests, fake gesture service.
- ADR 0006 — hybrid gesture classification: MediaPipe Gesture Recognizer for palm / like / dislike,
  own landmark rules for the rest.
- ADR 0007 — threshold, hold time and cooldown are enforced in the service; settings sent via `config`.
- ADR 0008 — protocol baseline (service is the WebSocket server, app passes `--port`) and continuous
  zoom for the "frame" gesture.

## 2026-12-05 (documentation setup)

### Added
- `CLAUDE.md` — working rules for Claude Code: project summary, git rules, documentation rules,
  discussion rules.
- `docs/requirements.md` — English Markdown copy of `docx/ТЗ — Беспроводная мышь из ручек.docx`,
  section numbers kept as in the original.
- `docs/architecture.md` — draft architecture (two processes: C# Avalonia app + Python MediaPipe
  service over localhost WebSocket), proposed repo layout.
- `docs/roadmap.md` — draft stage plan, mandatory features before optional ones.
- `docs/decisions/` — ADR index, template, open questions Q1–Q8.
- `docs/CHANGELOG.md` — this file.

### Changed
- `README.md` — project description and links to documentation.

### Decided
- ADR 0001 — documentation structure: CHANGELOG + ADRs; requirements kept in both `.docx` and `.md`.
- ADR 0002 — language policy: everything in English, original `.docx` stays in Russian.
- ADR 0003 — git workflow: commits only with permission, only in `dev`, English messages,
  no AI co-authorship.
