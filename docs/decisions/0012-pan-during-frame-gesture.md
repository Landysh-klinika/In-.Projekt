# 0012. Panning a zoomed image during the "frame" gesture

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** Q10, 0008, REQ §3.3

## Context

`REQ §3.3`: a zoomed image is panned "by moving the hand". A concrete gesture had to be chosen.

## Options considered

1. **During the frame gesture** — while the frame is held, moving its center pans the image
   (like two-finger pinch-and-pan on a phone). Uses the existing `zoom.center` field.
2. **Separate pan gesture** — e.g. hold palm/fist and move; needs a new stream, may conflict with swipes.
3. **Defer** — mouse/keyboard only in v0; would be a requirements change.

## Decision

Agreed with the project owner: option 1.

- In the image viewer, the app pans by the change of `zoom.center` between `zoom` messages, scaled to
  the view size, while also applying `scale`.
- Same behaviour may be used for zoomed documents and video if useful.

## Consequences

- No new protocol messages; `protocol.md` documents that `center` drives panning.
- To pan without changing zoom, the user keeps the frame size constant while moving it.
