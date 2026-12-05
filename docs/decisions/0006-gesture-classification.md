# 0006. Gesture classification method

- **Status:** Accepted; the built-in classifier part is superseded by 0018
- **Date:** 2026-12-05
- **Related:** Q3, 0007, REQ Gesture mapping, §1.2

## Context

The service must recognize the mandatory gestures 1–7 and later the optional ones. MediaPipe's
Gesture Recognizer has built-in classes (`Open_Palm`, `Thumb_Up`, `Thumb_Down`, `Closed_Fist`,
`Pointing_Up`, `Victory`, `ILoveYou`) with confidence scores, and also returns hand landmarks.
Two-hand gestures ("heart", "frame") and dynamic gestures (swipes) are not covered by any built-in
model.

## Options considered

1. **Hybrid** — Gesture Recognizer for palm / like / dislike, own landmark rules for the rest.
2. **Rule-based only** — Hand Landmarker + own rules for all gestures; confidence must be computed by us.
3. **Custom-trained classifier** on landmarks — flexible, but requires collecting and labelling data.

## Decision

Agreed with the project owner: option 1 (hybrid).

- MediaPipe **Gesture Recognizer** (one model pass gives both landmarks and built-in classes):
  open palm → `Open_Palm`, like → `Thumb_Up`, dislike → `Thumb_Down`; their scores are the confidence.
- **Own rules on landmarks**: swipes (wrist/palm trajectory over 0.3–0.7 s), frame/zoom (two hands,
  distance between thumb–index corners), heart (two hands, fingertips touching), and all optional
  gestures (crossing, Fixiki click, middle finger, digit counting).
- Each rule-based detector produces a confidence in 0..1 so the common threshold (`REQ §1.2`) applies.

## Consequences

- Rule-based detectors are tested on recorded landmark fixtures (ADR 0005).
- If a rule turns out unreliable in testing, switching that gesture to a trained classifier is a new ADR.
