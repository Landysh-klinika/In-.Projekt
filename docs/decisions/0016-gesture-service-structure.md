# 0016. Gesture service structure: model, threads, fake mode, hold behaviour

- **Status:** Accepted; the model file is superseded by 0018
- **Date:** 2026-12-05
- **Related:** 0005, 0006, 0007, 0008, REQ §1

## Context

Stage 1 (gesture service) needed decisions on how to ship the MediaPipe model, how to combine
blocking camera/MediaPipe code with the asyncio WebSocket server, how the fake mode works, the
order of work, and what happens when a static gesture is held for a long time.

Findings: MediaPipe 1.3 exposes only the `mediapipe.tasks` API (no legacy `mp.solutions`); the
Gesture Recognizer model is not bundled with the package. Inference on a 640×480 frame takes ~17 ms.

## Options considered

- Model: commit to the repository / download script with checksum / Git LFS.
- Threads: dedicated recognition thread + asyncio / everything in asyncio with `to_thread` per frame /
  separate process.
- Fake mode: keyboard keys / scripted file / both.
- Scope of the first pass: steps 1–2 / step 1 only / the whole stage.
- Long hold of a static gesture: fire once per hold / repeat every cooldown while held.

## Decision

Agreed with the project owner:

- **Model in the repository**: `gesture-service/gesture_service/models/gesture_recognizer.task`,
  float16 **version 1**, downloaded from
  `https://storage.googleapis.com/mediapipe-models/gesture_recognizer/gesture_recognizer/float16/1/gesture_recognizer.task`,
  8 373 440 bytes, SHA-256 `97952348cf6a6a4915c2ea1496b4b37ebabc50cbbf80571435643c455f2b0482`
  (Apache 2.0, Google MediaPipe).
- **Recognition thread + asyncio**: `CameraWorker` runs capture → MediaPipe → filter in its own
  thread; messages go to the asyncio loop via the thread-safe `GestureServer.publish`.
- **Fake mode = keyboard** (`--fake`): arrows = swipes, Enter = like, Backspace = dislike,
  Space = open palm, H = heart, +/- = zoom, Q/Esc = quit. Line-based input as a fallback when stdin is
  not a console.
- **Steps**: 1) protocol + server + fake mode, 2) camera + MediaPipe + palm/like/dislike + filter —
  done in this pass; 3) swipes, heart, frame + fixture recorder; 4) low light, camera list, preview.
- **Static gesture fires once per hold**; to repeat, the user releases the gesture and shows it
  again. Drop-outs up to 150 ms do not count as a release. Cooldown 1 s still applies.

Defaults chosen during implementation (reported to the owner):
- Recognition starts only on `control: start` (state after connect is "stopped"); `--autostart` is a
  dev flag. When the app disconnects, recognition stops and the camera is released.
- Only one client at a time; a second one is closed with code 4001.
- Invalid app messages are logged and ignored; the connection stays open.
- Frames are mirrored before recognition, so MediaPipe handedness matches the user's real hand and
  coordinates are mirrored as `protocol.md` requires.
- Shared protocol examples live in `docs/protocol-examples/` for contract tests on both sides.

## Consequences

- +8 MB in git history; the model is pinned and works offline.
- `list_cameras` returns an empty list until step 4.
- The camera backend on Windows (DirectShow vs Media Foundation) is open question Q12.
