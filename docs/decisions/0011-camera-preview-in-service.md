# 0011. Camera preview window is shown by the service

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** Q9, 0008, REQ §8, §1.1, §10

## Context

`REQ §8` asks for an optional camera preview window with the hand skeleton, for debugging and learning.
Frames must never leave the computer (`REQ §1.1`, `§10`).

## Options considered

1. **Service window** — the Python service opens its own OpenCV window with the frame and the skeleton.
2. **Skeleton in the app** — the service streams landmarks only; no camera image.
3. **Frames to the app** — the service streams compressed frames + landmarks over localhost.

## Decision

Agreed with the project owner: option 1.

- Enabled by `config.preview = true` (settings toggle, `REQ §8`); the service opens/closes the window
  without restarting.
- Frames never leave the service process.

## Consequences

- The window looks like a plain OpenCV window, not styled like the app — acceptable for a debug tool.
- No protocol change beyond the existing `config.preview` field.
