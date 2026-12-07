"""Threshold, hold time and cooldown for detected gestures (REQ §1.2, ADR 0007).

Rules:
- A candidate counts only if its gesture is enabled and its confidence >= threshold.
- A static gesture fires once it has been held for ``hold_ms``. It fires **once per hold**:
  to fire again, the hand must release the gesture (not seen for longer than ``GRACE_MS``).
- After a gesture fires, the same gesture does not fire again for ``cooldown_ms``.
- Short detection drop-outs (<= ``GRACE_MS``) do not break a hold.
- Dynamic gestures (swipes) are fired directly with ``fire_instant``; only threshold,
  enabled list and cooldown apply.
- Open palm (pause) needs a longer hold, ``MIN_HOLD_MS``: an open hand also makes swipes and
  rests between them (ADR 0019, 0032).
"""

from __future__ import annotations

from dataclasses import dataclass

from gesture_service.protocol import Config

GRACE_MS = 150
# per-gesture minimum hold, overrides a shorter hold_ms; the secret "T" must be held a moment so it
# does not fire while the hands are only passing through it (ADR 0030)
MIN_HOLD_MS = {"open_palm": 2000, "t_pose": 800}  # palm: 2 s, ADR 0032


@dataclass(frozen=True)
class Candidate:
    """A gesture seen in the current frame."""

    gesture: str
    hand: str
    confidence: float
    x: float
    y: float


@dataclass(frozen=True)
class Fired:
    """A gesture that passed the filter and should be sent to the app."""

    gesture: str
    hand: str
    confidence: float
    x: float
    y: float
    timestamp_ms: int


@dataclass
class _Hold:
    first_seen: int
    last_seen: int
    fired: bool = False


class GestureFilter:
    def __init__(self, config: Config | None = None) -> None:
        self.config = config or Config()
        self._holds: dict[str, _Hold] = {}
        self._last_fired: dict[str, int] = {}

    def update_config(self, config: Config) -> None:
        self.config = config

    def reset(self) -> None:
        self._holds.clear()
        self._last_fired.clear()

    def hold_ms(self, gesture: str) -> int:
        return max(self.config.hold_ms, MIN_HOLD_MS.get(gesture, 0))

    def _accepts(self, c: Candidate) -> bool:
        cfg = self.config
        return c.gesture in cfg.enabled_gestures and c.confidence >= cfg.confidence_threshold

    def _cooled_down(self, gesture: str, now_ms: int) -> bool:
        last = self._last_fired.get(gesture)
        return last is None or now_ms - last >= self.config.cooldown_ms

    def update(self, candidates: list[Candidate], now_ms: int) -> list[Fired]:
        """Feed the static-gesture candidates of one frame; returns gestures that fire now."""
        best: dict[str, Candidate] = {}
        for c in candidates:
            if self._accepts(c) and (
                c.gesture not in best or c.confidence > best[c.gesture].confidence
            ):
                best[c.gesture] = c

        fired: list[Fired] = []
        for name, c in best.items():
            hold = self._holds.get(name)
            if hold is None or now_ms - hold.last_seen > GRACE_MS:
                hold = _Hold(first_seen=now_ms, last_seen=now_ms)
                self._holds[name] = hold
            hold.last_seen = now_ms
            if (
                not hold.fired
                and now_ms - hold.first_seen >= self.hold_ms(name)
                and self._cooled_down(name, now_ms)
            ):
                hold.fired = True
                self._last_fired[name] = now_ms
                fired.append(Fired(c.gesture, c.hand, c.confidence, c.x, c.y, now_ms))

        for name in [n for n, h in self._holds.items() if now_ms - h.last_seen > GRACE_MS]:
            del self._holds[name]
        return fired

    def restart(self, gesture: str, now_ms: int) -> None:
        """Start the hold of a gesture again (e.g. the hand moved while holding it)."""
        hold = self._holds.get(gesture)
        if hold is not None and not hold.fired:
            hold.first_seen = now_ms

    def fire_instant(self, c: Candidate, now_ms: int) -> Fired | None:
        """For dynamic gestures: fire immediately if enabled, confident and cooled down."""
        if not self._accepts(c) or not self._cooled_down(c.gesture, now_ms):
            return None
        self._last_fired[c.gesture] = now_ms
        return Fired(c.gesture, c.hand, c.confidence, c.x, c.y, now_ms)
