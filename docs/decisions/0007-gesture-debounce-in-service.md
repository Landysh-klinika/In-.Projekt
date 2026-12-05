# 0007. Hold time, cooldown and threshold are enforced in the service

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** Q6, 0006, 0008, REQ §1.2, §9

## Context

`REQ §1.2` requires a confidence threshold (default 0.7), a hold time for static gestures (≥ 0.5 s)
and a 1 s cooldown per gesture. These can be applied in the Python service, in the C# app, or split.

## Options considered

1. **In the service** — the app receives only final, fired gestures.
2. **In the app** — the service streams per-frame classifications; the app decides.
3. **Split** — service: threshold + hold; app: cooldown and context rules.

## Decision

Agreed with the project owner: option 1.

- The service applies threshold, hold time, cooldown and the enabled-gesture list, and emits only
  fired gestures.
- These values come from the app's settings (`REQ §9`) and are sent to the service in a `config`
  message on connect and whenever they change (ADR 0008).
- The app still decides what a gesture *means* in the current context (explorer / viewer / TikTok).

## Consequences

- Less traffic and logic in the app; easier to stay within the 300 ms latency budget.
- The service must apply a new `config` without restarting.
