# 0018. Static gestures by landmark rules; MediaPipe Hand Landmarker only

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** supersedes the built-in-classifier part of 0006 and the model file of 0016; 0005, 0007

## Context

ADR 0006 used MediaPipe's built-in Gesture Recognizer classes for open palm / like / dislike.
Live tests with the project owner on the laptop webcam showed it does not work well enough:

- Hands were detected fine (~100 % of frames in the scripted test), but the built-in classifier
  mostly answered `None` or gave scores below the 0.7 threshold: palm ~0.42 (right) and ~0.02
  (left), like ~0.63. Only 2 of 6 gestures would fire through the hold filter.
- MediaPipe's handedness labels for our mirrored frames were the wrong way round (right hand
  labelled "Left" in 66 of 68 frames, and vice versa).
- The owner keeps the thumb next to the index finger when showing an open palm.
- The other (resting) hand was often visible at the bottom of the frame.

A scripted test (`tools/diagnose.py`) recorded landmarks of a session (6 gestures) and compared methods
by replaying it through the real `GestureFilter`:

| Method | Correct gestures fired | False |
|--------|-----------------------|-------|
| Built-in classifier, threshold 0.7 (ADR 0006) | 2 / 6 | 0 |
| Built-in classifier, threshold 0.5 | 5 / 6 (left palm missed) | 0 |
| **Landmark rules** | **6 / 6** | **0** |
| Rules OR built-in ≥ 0.5 | 6 / 6 | 1 |

The rules were tuned on this same recording, so a second session is needed to confirm.

## Options considered

1. **Rules + Hand Landmarker** — all static gestures by our rules; MediaPipe only finds hands and
   landmarks with the lighter Hand Landmarker model (no gesture embedder/classifier).
2. Rules, keep the Gesture Recognizer model (classifier output unused).
3. Built-in classifier with threshold 0.5.

## Decision

Agreed with the project owner: option 1.

- `gesture_service/rules.py`: open palm = four fingers straight (thumb ignored); like / dislike =
  four fingers curled, thumb away from the index MCP and pointing up / down (within ~45°). All checks
  are scale-invariant (distances divided by palm size); each rule returns a confidence 0..1, and the
  common threshold, hold time and cooldown (ADR 0007) apply unchanged.
- Model: `gesture_service/models/hand_landmarker.task`, extracted unchanged from the pinned Gesture
  Recognizer bundle float16 v1; 7 819 105 bytes, SHA-256
  `1c454b1f487e6a9f46d1e2cda05454c00189735d250e427d3b472e30c843ede1`. `gesture_recognizer.task` is
  removed (it was never committed). Inference on a blank 640×480 frame: ~12 ms instead of ~17 ms.
- Handedness: MediaPipe's label is swapped to get the user's real hand.
- The recorded session is kept as a fixture (`tests/fixtures/session1_static.jsonl`, landmarks only)
  with a regression test: every gesture fires exactly once, nothing fires while the hand is down.

## Consequences

- Rules are explainable and tunable on recorded fixtures; new gestures (swipes, heart, frame) use the
  same landmarks (step 3).
- Rule thresholds may need retuning for other people / cameras — more recorded sessions should be
  added as fixtures.
- A smaller "other hand" in the frame is not filtered yet; it produced no false gestures with the rules
  in the recording. Revisit together with "closest hand" (`REQ §1.5`) in step 3/4.
