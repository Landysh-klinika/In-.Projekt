# 0040. Player volume: slider, mute, Up / Down / M, kept in settings

- **Status:** Accepted
- **Date:** 2026-12-08
- **Related:** 0025 (viewers, LibVLC), 0022 (settings apply at once), REQ §3.4

## Context

The owner asked for audio support. MP3 / WAV were already played since stage 4 (ADR 0025), but the
player had no volume control: only pause, progress bar and time.

## Options considered

- Controls: slider + mute button + keys (Up / Down, M) / slider + arrow keys only.
- Keeping the volume: in the settings (between files and starts) / only while the app runs.
- No new gesture: the volume is not in the gesture table.

## Decision

Agreed with the project owner:

- **Slider (0–100 %), mute button with a speaker icon, keys Up / Down (±5 %) and M (mute)** in the
  video / audio player. Moving the volume up while muted turns the sound back on.
- **One volume for video and audio, kept in the settings** (`MediaVolume`, default 100;
  `MediaMuted`, default false): the next file and the next start play at the same volume.
- Requirements §3.4 got the volume item (docx and `requirements.md`).

Implementation: `HandMouse.Core/Viewers/MediaVolume.cs` (step and clamp, tested);
`MediaContentViewModel` applies the volume to LibVLC at start and again on `Playing` (libvlc may
reset it when the audio output opens). Speaker icons are Material Design Icons paths (Apache 2.0).

## Consequences

- Up / Down in the player now change the volume (they were unused there).
- The slider saves the settings file on every 1 % step while dragged; the file is small.
