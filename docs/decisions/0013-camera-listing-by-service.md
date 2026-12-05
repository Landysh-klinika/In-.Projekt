# 0013. Camera list is provided by the service

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** Q11, 0008, REQ §9

## Context

The settings screen lets the user choose a camera (`REQ §9`). OpenCV opens cameras by index but cannot
list their names; the index order must match what the service opens.

## Options considered

1. **Service** — the service enumerates cameras (index + name; on Windows via DirectShow, matching
   OpenCV's DirectShow backend) and returns the list on request.
2. **App** — C# enumerates cameras via OS APIs and passes an index; order may not match OpenCV.

## Decision

Agreed with the project owner: option 1. New protocol messages `list_cameras` (app → service) and
`cameras` (service → app), see `protocol.md`.

## Consequences

- The settings screen needs a running service to show camera names; if the service is down, the
  screen shows the saved index only.
