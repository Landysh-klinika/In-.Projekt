# 0033. Swipes: start from a moving hand, count a lost hand, vertical swipes inside the frame

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0019, 0028, 0032, REQ §1.2

## Context

Owner: a swipe needs many attempts, also at ~30 FPS with good light. Recording
`session6_swipes.jsonl` (lamp on, ~28 FPS, 5+ swipes per direction the owner's natural way) showed:

- Left / right: the owner raises the hand and swipes in one motion, so the hand is already moving at
  the start; the detector required the start to be almost at rest (< 0.5 frame/s) and dropped the
  swipe. Some swipes also ended with the blurred hand lost for a moment, which discarded the swipe
  waiting for confirmation. Only 3 of 7 right swipes fired.
- Up / down: the owner starts the swipe up below the frame (the hand enters already moving) and moves
  the swipe down out of the bottom edge - by trajectory the same as raising and lowering the hand.
  Counting them (tried: up 5 of 5 when an open palm all the way was required) also turned raising the
  hand before a gesture and lowering the palm after a pause into swipes.

## Options considered

- Vertical swipes: inside the frame (raise the hand first) / counted from and to the frame edge with
  an open palm / a different gesture (changes the requirements).

## Decision

Agreed with the project owner: **vertical swipes are made inside the frame** - raise the open palm
into the frame first, then move it up / down quickly and stop in the frame. The help text says so.

Implementation (checked on sessions 1-6):
- A swipe may start from a hand moving up to 0.7 frame/s (was 0.5): the owner's left / right swipes
  that start right after raising the hand count. 0.9 also let the raise before a swipe down count as
  a swipe up.
- A swipe detected but not yet confirmed whose hand is lost (blur) at least 0.15 of the frame from
  the edge in the swipe direction fires; not for swipes down (a hand lowered to rest is lost the
  same way).
- Session 6: left 7 of 7, right 7 of 7 (was 7 / 3); up from below the frame and down out of it do not
  fire. Known: session 2 natural movements +1 false swipe, session 4 one raise inside the frame before
  a swipe down fires as a swipe up.

## Consequences

- The owner's habit for up / down swipes has to change; to be checked live.
