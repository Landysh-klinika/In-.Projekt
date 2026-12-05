# 0017. DirectShow camera backend on Windows

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** Q12, 0013, 0016, REQ §1.1, §1.5

## Context

`REQ §1.1` requires at least 15 processed frames per second at 640×480. OpenCV on Windows can open
the webcam through DirectShow or Media Foundation (MSMF). Measurements on the owner's laptop webcam
("USB2.0 HD UVC WebCam", the only camera):

| Conditions | DirectShow | MSMF |
|------------|------------|------|
| Dark, lens shutter closed (brightness 17/255) | 7.5 FPS | 30.0 FPS |
| Normal light (brightness 84–88/255) | 29.4 FPS, opens in 1.2 s | 29.9 FPS, opens in 2.9 s |

Full service pipeline (DirectShow, capture + MediaPipe + filter) in normal light: 29.8–29.9 FPS.

## Options considered

1. **DirectShow** — already implemented; opens the camera twice as fast; camera list by index matches
   (ADR 0013). FPS drops only in darkness.
2. **MSMF** — stable 30 FPS even in darkness, but ~3 s to open; camera list via `cv2-enumerate-cameras`.
3. **Setting** — DirectShow by default, MSMF selectable in `config`.

## Decision

Agreed with the project owner: option 1, DirectShow.

## Consequences

- The FPS drop in darkness is handled as the low-light case (`REQ §1.5`): the low-light warning in
  step 4 should also consider the measured FPS, not only frame brightness.
- If some camera model has problems with DirectShow, option 3 can be added with a new ADR.
