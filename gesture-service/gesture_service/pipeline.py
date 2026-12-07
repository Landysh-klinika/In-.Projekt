"""Per-frame gesture logic: hands -> protocol messages (ADR 0007, 0018, 0019).

Used by the recognition thread and by replays of recorded sessions, so both run the same code.

Order of precedence in a frame:
1. Zoom frame (two L-shaped hands). While a frame is being formed or zoom is active, no other
   gestures are produced.
2. Swipes (open hand, fast movement). After a swipe (ADR 0019):
   - all swipes are blocked for ``ANY_SWIPE_BLOCK_MS``, the same direction for the cooldown (1 s,
     REQ §1.2), the opposite direction for
     ``OPPOSITE_BLOCK_MS`` - moving the hand back is not a swipe;
   - other static gestures are blocked for the cooldown, open palm (pause) for
     ``PALM_BLOCK_MS`` - the open hand resting between swipes is not a pause.
3. Static gestures (open palm, like, dislike, heart) and the two-hand "T" (ADR 0030) through the
   hold / cooldown filter; hands that are moving fast are ignored. The two hands of a "T" give no
   one-hand gestures (two open palms are not a pause).
"""

from __future__ import annotations

import math
from typing import Any

from gesture_service import protocol, rules
from gesture_service.dynamics import FrameZoomTracker, SwipeDetector
from gesture_service.gesture_filter import Candidate, GestureFilter
from gesture_service.protocol import Config
from gesture_service.recognizer import HandObservation

ANY_SWIPE_BLOCK_MS = 500  # any swipe; the same direction also waits for the 1 s cooldown
OPPOSITE_BLOCK_MS = 1000  # 1.5 s blocked swipes alternated every ~1.2 s (session 7, ADR 0034)
PALM_BLOCK_MS = 2000
# Pause needs a still open palm (ADR 0032): a hand that moved sharply (a swipe, also one that was
# not recognized) cannot pause for PALM_BLOCK_MS, and the 2 s hold starts again when the palm moves
# more than PALM_STILL_MOVE (share of the frame) from where the hold started.
SHARP_MOVE_SPEED = 0.8
# a hand that has just appeared (raised into the frame) is not a sharp movement
SHARP_MOVE_MIN_AGE_MS = 300
PALM_STILL_MOVE = 0.1
OPPOSITE = {
    "swipe_left": "swipe_right",
    "swipe_right": "swipe_left",
    "swipe_up": "swipe_down",
    "swipe_down": "swipe_up",
}


# Pointing up / down is a second way to make the swipe up / down (ADR 0034): it is sent under the
# swipe's name, so the app and the enabled-gesture list need no change.
STATIC_ALIASES = {"point_up": "swipe_up", "point_down": "swipe_down"}


def static_candidates(hands: list[HandObservation]) -> list[Candidate]:
    """Static gestures of the frame as filter candidates."""
    out: list[Candidate] = []
    for h in hands:
        if h.gesture is not None:
            x, y = h.center
            name = STATIC_ALIASES.get(h.gesture, h.gesture)
            out.append(Candidate(name, h.hand, h.gesture_score, x, y))
    return out


class GesturePipeline:
    def __init__(self, config: Config | None = None) -> None:
        self.config = config or Config()
        self.filter = GestureFilter(self.config)
        self.swipes = SwipeDetector()
        self.zoom = FrameZoomTracker()
        self._static_blocked_until = 0
        self._palm_blocked_until = 0
        self._palm_anchor: tuple[float, float] | None = None
        self._swipes_blocked_until = 0
        self._blocked_direction: str | None = None
        self._direction_blocked_until = 0

    def update_config(self, config: Config) -> None:
        self.config = config
        self.filter.update_config(config)

    def reset(self) -> None:
        self.filter.reset()
        self.swipes.reset()
        self.zoom.reset()
        self._static_blocked_until = 0
        self._palm_blocked_until = 0
        self._palm_anchor: tuple[float, float] | None = None
        self._swipes_blocked_until = 0
        self._blocked_direction = None
        self._direction_blocked_until = 0

    def update(self, hands: list[HandObservation], now: int) -> list[dict[str, Any]]:
        messages: list[dict[str, Any]] = []

        if self.config.zoom_enabled:
            for z in self.zoom.update(hands, now):
                messages.append(protocol.zoom(z.phase, z.scale, z.x, z.y, timestamp=now))
            if self.zoom.engaged:
                self.filter.update([], now)  # holds are broken while zooming
                self.swipes.reset()
                return messages

        swipe_events = self.swipes.update(hands, now)
        if self.swipes.speed > SHARP_MOVE_SPEED and self.swipes.track_age > SHARP_MOVE_MIN_AGE_MS:
            self._palm_blocked_until = max(self._palm_blocked_until, now + PALM_BLOCK_MS)
        t_score = rules.find_t_pose([h.landmarks for h in hands])[0]
        if t_score >= self.config.confidence_threshold:
            # the hands moving into a "T" are not a swipe (session 5, ADR 0030)
            self.swipes.clear_history()
            swipe_events = []
        if now < self._swipes_blocked_until:
            # after a swipe, any swipe (also the return movement) is blocked for the cooldown
            self.swipes.clear_history()
            swipe_events = []
        for s in swipe_events:
            if s.gesture == self._blocked_direction and now < self._direction_blocked_until:
                self.swipes.clear_history()
                continue
            fired = self.filter.fire_instant(
                Candidate(s.gesture, s.hand, s.confidence, s.x, s.y), now
            )
            if fired is not None:
                messages.append(
                    protocol.gesture(
                        fired.gesture, fired.hand, fired.confidence, fired.x, fired.y, timestamp=now
                    )
                )
                self.swipes.clear_history()  # the return movement must not swipe back
                self._static_blocked_until = now + self.config.cooldown_ms
                self._swipes_blocked_until = now + ANY_SWIPE_BLOCK_MS
                self._palm_blocked_until = now + PALM_BLOCK_MS
                self._blocked_direction = OPPOSITE[fired.gesture]
                self._direction_blocked_until = now + OPPOSITE_BLOCK_MS

        if now < self._static_blocked_until:
            self.filter.update([], now)
            return messages
        still = [h for h in hands if not (self.swipes.moving and h is self.swipes.tracked)]
        candidates = []
        score, top, bottom = rules.find_t_pose([h.landmarks for h in still])
        if score > 0:
            t_hands = (still[top], still[bottom])
            x = (t_hands[0].center[0] + t_hands[1].center[0]) / 2
            y = (t_hands[0].center[1] + t_hands[1].center[1]) / 2
            candidates.append(Candidate("t_pose", "both", score, x, y))
            still = [h for h in still if h is not t_hands[0] and h is not t_hands[1]]
        candidates += static_candidates(still)
        if now < self._palm_blocked_until:
            candidates = [c for c in candidates if c.gesture != "open_palm"]
        self._check_palm_still(candidates, now)
        for fired in self.filter.update(candidates, now):
            messages.append(
                protocol.gesture(
                    fired.gesture,
                    fired.hand,
                    fired.confidence,
                    fired.x,
                    fired.y,
                    timestamp=fired.timestamp_ms,
                )
            )
        return messages

    def _check_palm_still(self, candidates: list[Candidate], now: int) -> None:
        """The pause hold starts again when the palm moves (ADR 0032)."""
        palms = [c for c in candidates if c.gesture == "open_palm"]
        if not palms:
            self._palm_anchor = None
            return
        anchor = self._palm_anchor
        # with two open palms, follow the one nearest to where the hold started
        palm = min(palms, key=lambda c: math.dist((c.x, c.y), anchor)) if anchor else palms[0]
        if self._palm_anchor is None:
            self._palm_anchor = (palm.x, palm.y)
        elif math.dist((palm.x, palm.y), self._palm_anchor) > PALM_STILL_MOVE:
            self._palm_anchor = (palm.x, palm.y)
            self.filter.restart("open_palm", now)
