# 0005. Testing approach

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** Q8, 0004, REQ §1.1, §10

## Context

Gesture recognition depends on a camera and a live person, and camera frames must never be stored
(privacy, `REQ §1.1`, `§10`). A testing approach was needed that works without a camera and without
storing video.

## Options considered

1. **Minimal** — unit tests of C# and Python logic only; gestures checked manually in front of a camera.
2. **Standard** — unit tests of C# logic; gesture classifier tests on recorded hand landmarks;
   protocol contract tests on both sides; a fake gesture service for manual debugging.
3. **Full** — standard + Avalonia.Headless UI tests + CI on every push.

C# frameworks: xUnit, NUnit, MSTest. Python: pytest.

## Decision

Agreed with the project owner: option 2 (standard), **xUnit** for C#, **pytest** for Python.

- **C# unit tests** (`app/tests/HandMouse.Core.Tests`) — gesture dispatch, explorer navigation and
  edge cases (`REQ §2.3`), settings, IPC message parsing.
- **Gesture fixtures** — recorded sequences of hand landmarks (21 points per hand, per frame) saved as
  JSON in `gesture-service/tests/fixtures/`. **No images or video** are stored, only coordinates.
- **Protocol contract tests** — shared example messages; both the Python serializer and the C# parser
  are tested against the same examples.
- **Fake gesture service** — a small script that sends scripted or keyboard-triggered gesture events
  over WebSocket, to run the app without a camera.

## Consequences

- A tool to record landmark fixtures from the camera is needed in the gesture service (dev-only).
- UI tests and CI can be added later with a new ADR.
