# 0029. Zoom animation in the app; camera frame rate depends on the light

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0025, 0028, REQ §3.2, §10

## Context

Owner's live check after ADR 0028: the heart works, left / right swipes are more stable, up / down
swipes work poorly, the zoom is smoother but still jerks a little and a zoom out starts late.

Recording `session4_vertical.jsonl` and a camera probe (frames not stored) showed:

- The laptop webcam gives **~7.5 FPS** in the room light: auto exposure makes the exposure long
  (brightness ~60 of 255). With a manual short exposure it gives 30 FPS, but the picture is almost
  black. The night recording at ~15 FPS was made under a brighter lamp. At 7.5 FPS a fast hand is
  blurred and lost: in most up swipes the hand is seen at rest, disappears and comes back.
- Zoom out started late because the hands already move during the 300 ms hold before the start.
- The remaining jerk is the step of each zoom message: one per camera frame, every ~125 ms.

## Options considered

- Up / down swipes: check again with more light first / count a movement that leaves the frame as a
  swipe (lowering the hand would become "swipe down") / a different gesture (changes the
  requirements).
- Zoom jerk: animate scale and offset in the app on every screen frame / only check the service fix.

## Decision

Agreed with the project owner:

- **Up / down swipes: check with more light first** (a lamp in front, so the camera gives 15+ FPS);
  the detector logic changes only if they are still poor then. The app already warns about low light
  when the processing rate is below 12 FPS (low-light rule, ADR 0020).
- **Zoom animation in the app:** `ZoomPanHost` moves the shown scale and offset towards the target of
  `ZoomPanState` on every screen frame (`HandMouse.Core/Viewers/ZoomPanAnimation`, exponential
  approach, time constant 90 ms); a mouse drag is shown at once.

Implementation detail (reported to the owner): in the gesture service the zoom base is the median
frame size during the hold (not the size at the start), and the service smoothing weight depends on
the time between frames (time constant 120 ms) instead of a fixed weight per frame.

## Consequences

- Gesture quality depends on the light; this is to be mentioned in the user documentation (stage 7).
- The shown zoom follows the gesture with a small delay (~0.1-0.2 s) on top of the service smoothing.
