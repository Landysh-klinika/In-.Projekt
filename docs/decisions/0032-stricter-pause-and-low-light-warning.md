# 0032. Stricter pause (still palm, 2 s); clearer low-light warning

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0019, 0020, 0028, 0029, REQ §1.2, §10

## Context

Owner's live test in a dark room (~7.5 FPS): swipes work poorly, and the open palm often fires a
pause instead - while the hand waits before a swipe or after a swipe that was not recognized. The
pause was blocked for 2 s only after a *recognized* swipe, and needed a 1.5 s hold of an open palm,
moving or not (only fast hands were ignored). The low-light warning was a small note in the status
bar and an icon in the indicator.

## Options considered

- Pause: stricter (still palm, longer hold, block after any sharp movement) / only a longer hold
  (2.5 s) / a different pause gesture (changes the requirements).
- Low light: a clearer warning with advice / keep it, mention light in the user guide.

## Decision

Agreed with the project owner:

- **Stricter pause:** the open palm must be held **still for 2 s** - the hold starts again when the
  palm moves more than 0.1 of the frame from where the hold started (with two palms, the one nearest
  to it is followed); a **sharp movement** (faster than 0.8 frame/s) of a hand that has been in the
  frame for at least 300 ms blocks the pause for 2 s, also when no swipe was recognized. A hand
  raised into the frame is not a sharp movement, so a pause takes 2 s from raising the hand.
- **Clearer low-light warning:** status bar - icon and text "Low light: swipes work poorly. Turn on a
  light in front of you"; indicator - the icon with the short text "Low light"; in ru / pl / en.

Values (0.1, 0.8, 300 ms) were checked on sessions 1-5: each open-palm phase of session 1 still
pauses once, no pause in the swipe phases. A threshold of 0.05 / 0.08 for the stillness broke the
pause in session 1 (the owner's palm drifts while held).

## Consequences

- A pause needs a little more time and a steady hand; two palms at once rarely pause (they drift).
- Help text: "Hold an open palm still for 2 s".
