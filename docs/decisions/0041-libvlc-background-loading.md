# 0041. LibVLC loads in the background: warm-up at start, "Loading" in the player

- **Status:** Accepted
- **Date:** 2026-12-08
- **Related:** 0025 (viewers, LibVLC), 0040 (player volume), REQ §3.4, §10

## Context

The owner noticed that the app did not respond for a couple of seconds when the first audio or video
file was opened; later files opened at once. LibVLC was created lazily on the UI thread on first use,
and creating it scans all its plugins.

## Options considered

- Warm up LibVLC in the background after start, and load it off the UI thread with a "Loading" notice
  if a file is opened before it is ready.
- Only load off the UI thread when the first file is opened ("Loading" for a few seconds every time).
- Only the warm-up (the window can still freeze if a file is opened right after start).

## Decision

Agreed with the project owner: **warm-up plus background loading**.

- `Vlc.LoadAsync()` creates LibVLC once on a thread pool thread; the main window starts it when it
  opens. `Vlc.LibVlc` (blocking) stays for background threads only (video thumbnails).
- `MediaContentViewModel` awaits the load: while LibVLC is not ready it shows "Loading…" (ru / pl /
  en) and ignores pause / seek; the window stays responsive. If libvlc is missing the player shows
  "Could not open the file" in place (before: back to the explorer with the same message).

## Consequences

- A few seconds of CPU and some memory for LibVLC at every start, even if no media is opened.
- No freeze on the first media file.
