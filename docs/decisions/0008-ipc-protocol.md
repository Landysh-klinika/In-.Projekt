# 0008. IPC protocol between the app and the gesture service

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** Q5, 0007, REQ §1.3, §1.4, §3, §6

## Context

`REQ §1.3` fixes only the transport (WebSocket on localhost, configurable port) and the basic gesture
message `{ gesture, hand, confidence, timestamp, position: {x, y} }`. Message types, names, coordinates,
control and status messages had to be defined. The zoom behaviour of the "frame" gesture also had to
be chosen: discrete steps or continuous.

## Options considered

Zoom:
1. **Continuous** — while the frame is shown, the service streams the scale relative to the gesture
   start (like pinch-zoom on a phone).
2. **Steps** — pinch = one zoom-out step, spread = one zoom-in step.

Protocol: accept the proposed draft as a baseline, or discuss each part separately.

## Decision

Agreed with the project owner:
- **Continuous zoom** (a clarification of `REQ` gesture #6, not a change of the requirement).
- The draft protocol is accepted as a baseline. The full specification is in
  [../protocol.md](../protocol.md); details may be refined during implementation with new ADRs.

Key points:
- The service is the WebSocket server on `127.0.0.1`; the app passes the port via `--port`
  (setting, default 8765) and connects as a client.
- Every message has `type` and `timestamp` (Unix ms). Coordinates are normalized 0..1 and mirrored
  (as the user sees themself).
- Service → app: `hello`, `gesture`, `zoom`, `cursor`, `status`.
  App → service: `config`, `control`.

## Consequences

- C# and Python both implement `protocol.md`; contract tests use shared example messages (ADR 0005).
- Protocol changes update `protocol.md` and its `protocol_version`.
