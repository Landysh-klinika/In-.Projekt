# 0020. Exit with the app, camera list library, low-light rule

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0011, 0013, 0017, REQ §1.2, §1.5, §8, §9

## Context

Stage 1 step 4 of the gesture service:
- the service must close together with the app (`REQ §1.2`), also when the app crashes or is
  killed, so the camera is not left on;
- the settings screen needs camera names with indexes that match what the service opens
  (ADR 0013, DirectShow per ADR 0017);
- low light must produce a warning (`REQ §1.5`). Measurements on the laptop webcam: dark / shutter
  closed brightness ~15–17, normal light 84–98 (0–255); in the dark DirectShow drops to 7.5 FPS.

## Options considered

Exit with the app:
1. **Exit on stdin EOF** — the app keeps the service's stdin pipe open; when the app process ends
   for any reason, the OS closes the pipe. Cross-platform, no dependencies.
2. `--parent-pid` and polling — up to 1 s delay, PID reuse, needs psutil or system calls.
3. App side only (Windows Job Object) — Windows-specific.

Camera list:
1. **`cv2-enumerate-cameras`** (MIT) — names + indexes for a chosen OpenCV backend.
2. Probing indexes 0..N — no names, slow, turns each camera on.
3. `pygrabber` — DirectShow names, Windows only.

Low light:
1. **Brightness or FPS** with hysteresis.
2. Brightness only.

## Decision

Agreed with the project owner: option 1 in each group.

- `--exit-on-stdin-eof`: a thread reads stdin; at EOF the service stops (camera released). Not
  combinable with `--fake` (which reads the keyboard from stdin).
- `camera.list_cameras()` uses `cv2_enumerate_cameras.enumerate_cameras(BACKEND)` with the same
  backend constant the capture uses (DirectShow on Windows, V4L2 on Linux, AVFoundation on macOS);
  on failure it returns an empty list. ~70 ms on the owner's laptop.
- `status.low_light` turns on after 3 s of mean brightness < 40 **or** FPS < 12, and off after 3 s of
  brightness > 55 **and** FPS > 14. Brightness is measured every 5th frame on an 80×60 copy.

Implemented together (decided earlier): the preview window of the service (ADR 0011) — OpenCV window
with the mirrored frame, hand skeletons, gesture labels, FPS, brightness and "LOW LIGHT"; turned on
and off by `config.preview`; closing it with the window's X keeps it closed until the setting is
turned on again.

## Consequences

- The app must start the service with `--exit-on-stdin-eof` and a redirected stdin that it keeps
  open (and passes `--port`).
- New dependency `cv2-enumerate-cameras` (does not pull a second OpenCV package).
- The preview window was not checked live yet (it shows the camera image on the owner's screen).
