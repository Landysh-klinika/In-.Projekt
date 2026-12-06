# 0031. "T" gesture: the top hand faces the camera

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0030, REQ §4.1

## Context

Owner's live check of ADR 0030: when the top hand of the "T" is held perfectly flat (palm down), the
camera sees it edge-on and MediaPipe does not find the hand at all, so no "T" is recognized. In the
recorded session 5 the top hand was tilted by ~15 degrees and was found.

## Options considered

- Top hand turned with the palm (or the back) to the camera, still horizontal in the picture.
- Top hand tilted towards the camera by ~30-45 degrees (easy to lose the angle).
- A different secret gesture.

## Decision

Agreed with the project owner: **the top hand of the "T" is held horizontally with the palm turned
to the camera**; the bottom hand points up into its middle from below. The rule of ADR 0030 already
accepts this (it checks the direction of the hand in the picture), so no code change. Requirements
§4.1 wording updated in both the `.docx` and `docs/requirements.md`.

## Consequences

- A flat palm-down top hand is a known limitation of the hand detector, not of the rule.
