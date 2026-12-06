# 0028. Gesture tuning: heart rule, simpler swipes, smoothed zoom

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0018, 0019, 0027, REQ §1.2, §5.1

## Context

The owner's live check of stage 6 (2026-12-06):

- The heart almost never fires: the hand is recognized as a like / dislike instead, so no screenshot
  could be taken. In a finger heart the index finger is often bent; with a bent index the like rule
  sees "four fingers curled + thumb up". On the recorded session 2 the heart rule matched only about
  40 % of the heart frames.
- Like / dislike work well.
- The zoom frame works but the zoom is jerky.
- Swipes are almost dead: they fire after many attempts, sometimes in the wrong direction. The
  detector has many conditions at once: start from rest, open hand, travel >= 18 % of the frame in
  0.7 s, main axis 2x the other one, then the hand must stop inside the frame within 0.4 s.

The owner suggested a fist as a "transition" between gestures.

## Options considered

- Heart: rewrite the rule / only widen the thresholds / replace the gesture (changes the
  requirements).
- Swipes: simplify the detector / only tune the numbers / detect by peak speed instead of travel.
- Fist: not now / optional "reset" gesture / mandatory before every gesture (changes the
  requirements).
- Zoom: smoothing in the gesture service / animation in the app / both.

## Decision

Agreed with the project owner:

- **Heart rule rewritten:** the thumb tip lies on the upper part of the index finger, the index finger
  may be bent (not fully curled), middle / ring / pinky curled. The like / dislike rules get the
  opposite condition: the thumb tip is **not** on the index finger. Thresholds are tuned on a new
  recording of the owner's heart.
- **Swipe detector simplified:** no mandatory stop at the end (it is enough that the hand does not
  leave the frame), a softer "start from rest", axis ratio about 1.5, travel about 12-15 % of the
  frame. False swipes are still suppressed by the existing blocks (return movement, cooldown). Numbers
  are tuned on a new recording.
- **No fist gesture for now:** the filter already needs a gesture to be released before it fires
  again. To be revisited if gestures are still confused after the tuning.
- **Zoom smoothing in the gesture service:** exponential smoothing of the scale and the frame center
  plus a small dead zone for jitter; the protocol does not change.

## Consequences

- A new fixture (session 3) with the owner's heart and swipes; the tests on sessions 1-2 must keep
  passing (like / dislike / open palm must not get worse).
- Zoom reacts a little later because of the smoothing (a few frames).
