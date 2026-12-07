# 0035. TikTok: swipe down = next video; sound on (settings toggle)

- **Status:** Accepted
- **Date:** 2026-12-07
- **Related:** 0026, 0034, REQ §4.2

## Context

Owner's requests after using the TikTok column:
1. Swipe down should move the feed the other way (until now up = next, down = previous, "following
   the feed's own direction" - ADR 0026).
2. TikTok starts with the sound off and it could be turned on only with the mouse. Browsers allow a
   page to play sound only after a click in it (autoplay policy).

## Options considered

- Sound: always on / a settings toggle (on by default).

## Decision

Agreed with the project owner:

- **In TikTok, swipe down (and the finger pointing down) = next video, swipe up = previous.**
  Left / right stay previous / next.
- **Settings toggle "Sound in TikTok", on by default.** The WebView2 is started with
  `--autoplay-policy=no-user-gesture-required`, and after the page loads the app installs a small
  script that keeps the visible videos unmuted while the toggle is on (`TikTokScripts.Sound`).
  Turning it off leaves TikTok's own mute state as it is. Pause with the open palm keeps working.

## Consequences

- The browser argument applies to the whole TikTok WebView (only TikTok is shown there).
- If TikTok changes its player, the script works on plain `<video>` elements and needs no selectors.
