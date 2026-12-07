# 0034. Pointing up / down as the vertical "swipe"; faster left / right alternation

- **Status:** Accepted
- **Date:** 2026-12-07
- **Related:** 0019, 0033, REQ gesture table #3

## Context

Owner's live check after ADR 0033: short ("weak") swipes are missed, and left / right and left /
down were sometimes confused. Recording `session7_short.jsonl` (lamp on): the hand rests low in the
frame (75-80 % of the height) and is partly out of it; while swiping it is lost for 0.4-0.55 s; in
swipes up / down inside the frame the hand blurs and disappears for up to ~1 s and the fingers curl -
no complete vertical swipe is visible at all. Alternating left / right every ~1.2 s lost the left
swipes to the 1.5 s block of the opposite direction.

## Options considered

- Vertical: a static pose (index finger up / down) / keep swipes and ask to hold the hand in the
  middle of the frame / leave as is.
- Opposite-direction block: 1 s / keep 1.5 s.

## Decision

Agreed with the project owner:

- **Index finger pointing up / down** (other fingers curled, held ~0.5 s) moves one row up / down.
  It is sent as `swipe_up` / `swipe_down` (the protocol and the app do not change); swipes up / down
  inside the frame keep working as a second way. Requirements table #3 updated in both the `.docx`
  and `docs/requirements.md`; help texts updated.
- **Opposite-direction block 1 s** (was 1.5 s, ADR 0019).

Implementation (checked on sessions 1-8): rule `rules.point_up` / `point_down` - index finger
"straight" with a softer threshold (a finger pointing down is foreshortened), middle / ring / pinky
curled, direction within 20-35 degrees of vertical, thumb near the curled middle finger (not the
spread thumb of the zoom L), and not a heart. Static gestures ignore a hand only above 1.0 frame/s
(was 0.5: the pointing hand drifts a little and lost its hold). Session 8: up 5 fires for 4 shows,
down 3 of 4, no dislike while pointing down; one false "up" when pointing at the screen in natural
movements.

## Consequences

- The zoom L of one hand is not a pointing finger (thumb spread); two L hands start the zoom first.
- Short left / right swipes with the hand at the bottom edge stay unreliable: the hand is lost.
