# 0019. Swipes, one-hand heart and two-hand zoom frame

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0007, 0008, 0012, 0016, 0018, REQ Gesture mapping #2, #3, #6, #7, §1.2, §1.5

## Context

Stage 1 step 3: swipes, the "heart" screenshot gesture and the "frame" zoom. The requirements do not
fix the exact hand shapes, and any hand movement (raising or lowering the hand) looks like a swipe.

A live session with the project owner (`--scenario dynamic`, ~15 FPS) showed:
- during a fast swipe the blurred hand is often lost by MediaPipe for 100–350 ms; fingers look bent
  while moving; handedness labels flip during movement;
- the owner shows the finger heart with the index finger straight up and the thumb crossing it, not
  with pinched tips;
- the owner's L-shapes are 45–85°, not a strict right angle;
- an open hand resting between swipes fired "open palm" (pause) after 0.5 s;
- moving the hand back after a swipe is as fast as the swipe itself.

## Options considered

- Swipe pose: open hand + movement rules / any hand pose / index + middle fingers only.
- Heart: two hands / one hand (Korean finger heart).
- Zoom frame: two hands in L-shapes / one-hand pinch.
- Palm vs swipe conflict: longer palm hold + block after swipes / swipe with two fingers / another
  pause gesture (requirements change).
- Return movement: block the opposite direction for 1.5 s / user rule "lower the hand" / swipes only
  away from the center.

## Decision

Agreed with the project owner:

- **Swipe** = open hand + movement rules (`dynamics.SwipeDetector`): travel ≥ 18 % of the frame
  within 0.7 s, main axis ≥ 2× the other, hand open at (or ≤ 250 ms before) the start, hand at rest
  before the start and visible for ≥ 150 ms (not entering the frame), and coming to rest inside the
  frame within 0.4 s after (not lowered out of the frame). Only the biggest (closest) hand is tracked;
  gaps up to 350 ms do not break the track; a big jump or palm-size change means another hand.
- **Heart** = one hand: index finger straight, the thumb tip on the index finger above its middle
  joint, other fingers curled; static gesture with the usual hold and cooldown.
- **Zoom frame** = both hands in L-shapes (index straight, thumb spread at ~45–135°, other fingers
  curled), held 0.3 s → `zoom start`; scale = distance between the L corners relative to the start;
  center movement pans (ADR 0012); frame lost > 0.25 s → `zoom end`; 1 s before the next session.
  While a frame is forming or zoom is active, no other gestures fire.
- **Palm vs swipe**: open palm (pause) needs a 1.5 s hold (REQ §1.2 requires *at least* 0.5 s) and is
  blocked for 2 s after any swipe.
- **Return movement**: after a swipe, the opposite direction is blocked for 1.5 s, any swipe for
  0.5 s, the same direction for the 1 s cooldown (REQ §1.2).
- `gesture_service/pipeline.py` combines zoom → swipes → static gestures per frame and is used both
  by the recognition thread and by fixture replays.
- The session is kept as a fixture (`tests/fixtures/session2_dynamic.jsonl`) with regression tests
  of the current behaviour.

## Consequences

- Known weak spots, to be tuned later with on-screen feedback in the app: swipes right / up were
  mostly missed (1 of 3), the squeeze zoom starts late when the wide frame is partly outside the
  camera view, one false zoom in natural movements.
- Protocol: `heart` now comes from one hand (`hand` = that hand, not `both`).
