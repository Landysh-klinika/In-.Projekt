# 0042. No visible TikTok mentions outside the TikTok section

- **Status:** Accepted
- **Date:** 2026-12-08
- **Related:** 0026 (TikTok column), 0030 (secret "T" gesture), 0035 (TikTok sound setting)

## Context

TikTok is a secret feature: it opens with the two-hand "T" gesture or an inconspicuous button. The
owner noticed that the settings checkbox "Sound in TikTok" (ADR 0035) gives it away. The help window
("in TikTok — like", "leave TikTok") and the tooltip "TikTok" on the inconspicuous button did too.

## Options considered

- Settings checkbox: move it into the TikTok panel / give it a neutral name / show it only after
  TikTok was opened once.
- Help and tooltip: remove the TikTok mentions / leave them.

## Decision

Agreed with the project owner:

- The checkbox stays in the settings with a neutral name: **"Autoplay with sound"** (ru «Автовоспроизведение
  со звуком», pl «Autoodtwarzanie z dźwiękiem»). It still controls only the TikTok sound
  (`AppSettings.TikTokSound`, unchanged).
- The help texts for thumbs up / down no longer mention TikTok; the inconspicuous button has no
  tooltip.
- Texts inside the TikTok panel itself (title, offline notice) stay: they are seen only after the
  secret is found.

## Consequences

- The checkbox does not affect the file video / audio player, although the name may suggest it.
- The help window no longer describes like / leave in TikTok.
