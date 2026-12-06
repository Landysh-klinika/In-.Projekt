# 0030. Secret two-hand "T" gesture opens TikTok

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0008, 0019, 0026, Q14, REQ §4

## Context

TikTok must be usable without mouse and keyboard (`REQ §4`), but the section could only be opened
with a secret button or Ctrl+Shift+T (ADR 0026); the launch gesture was left open as Q14. The owner
proposed the "T" (time-out) sign: one palm held flat, the fingertips of the other hand pointing up
into its middle.

Risk: the top hand is seen edge-on and the hands touch, which can make MediaPipe lose them. The
owner chose to record first. Recording `session5_t.jsonl` (lamp on, ~30 FPS): both hands are found
in the T, the rule matched the T in every frame with both hands and never in the other phases (two
open palms, L-frame, touching / clapping / rubbing hands) or in sessions 1-4.

## Options considered

- Gesture: the "T" (recorded first / implemented at once) / a different, simpler pose.
- Action: only opens TikTok / opens and closes it.
- Help screen: hidden (secret) / listed.

## Decision

Agreed with the project owner:

- **The "T" opens TikTok** from any page; it does nothing while TikTok is open. Leaving TikTok stays
  the dislike.
- **Secret:** not in the help screen (F1), not a settings toggle; the app always adds it to
  `enabled_gestures`.
- Requirements §4.1 updated in both the `.docx` and `docs/requirements.md`. Resolves Q14.

Implementation (reported to the owner):
- Protocol v3: gesture `t_pose`, `hand: "both"`, `position` = midpoint of the two hands.
- Rule `rules.t_pose`: top hand open and horizontal (within ~20-35 degrees), bottom hand open and
  pointing up, the bottom middle fingertip within ~0.75-1.1 palm sizes of the top hand (wrist ->
  middle tip), the bottom wrist well below the top hand. Handedness labels are not used.
- Hold 800 ms (`MIN_HOLD_MS`); the two hands of a T give no one-hand gestures (no pause from two
  open palms); swipes are dropped while a T is seen (the top hand coming down is not a swipe down).

## Consequences

- Session 5 fires 3 T of 3; no T in any other phase of sessions 1-5.
- Recorded at ~30 FPS with a lamp; at ~8 FPS the T is to be checked live.
