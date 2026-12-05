"""Dynamic gestures: swipes and the two-hand zoom frame (REQ §1.2, ADR 0008, 0012, 0019).

Both detectors are fed once per frame with the hands of that frame and a timestamp in ms.
Coordinates are normalized 0..1 in the mirrored frame (x to the user's right, y down).
"""

from __future__ import annotations

import math
from collections import deque
from dataclasses import dataclass, field

from gesture_service import rules
from gesture_service.recognizer import HandObservation

# --- swipes ---------------------------------------------------------------------------------

SWIPE_WINDOW_MS = 700  # the movement must happen within this time (REQ §1.2: 0.3-0.7 s)
SWIPE_MIN_X = 0.18  # minimal travel, share of the frame width / height
SWIPE_MIN_Y = 0.18
SWIPE_AXIS_RATIO = 2.0  # the main axis must dominate the other one
SWIPE_SETTLED_MS = 150  # the hand must have been visible this long before the movement starts
SWIPE_CONFIRM_TIMEOUT_MS = 400  # a detected swipe must come to rest inside the frame within this
SWIPE_OPEN_MIN = 0.5  # open-palm score that counts as "open hand"
SWIPE_OPEN_BEFORE_MS = 250  # the hand must be open at the start or shortly before it
EDGE_MARGIN = 0.03  # a swipe that ends this close to the frame edge is treated as leaving
MOVING_SPEED = 0.5  # frame units per second: faster hands do not count as static gestures
REST_SPEED = 0.35  # slower than this = hand at rest (start and end of a swipe)
SPEED_BASE_MS = 100  # speed is measured against a sample at least this old ...
SPEED_MAX_MS = 400  # ... and at most this old
# Fast movement blurs the hand and MediaPipe often loses it for a few frames (live test, ADR 0019):
# a gap up to this long does not break the track.
TRACK_GAP_MS = 350
TRACK_MAX_JUMP = 0.6  # a hand further than this from the track is a different hand ...
TRACK_MAX_SIZE_RATIO = 1.8  # ... and so is a hand whose palm size changed this much


@dataclass
class _Sample:
    t: int
    x: float
    y: float
    open_hand: bool
    size: float = 0.0  # palm size
    speed: float = 0.0  # frame units per second


@dataclass
class _Track:
    started: int
    samples: deque[_Sample] = field(default_factory=deque)
    pending: tuple[str, int, float] | None = None  # (direction, detected at, confidence)


@dataclass(frozen=True)
class SwipeEvent:
    gesture: str  # swipe_left | swipe_right | swipe_up | swipe_down
    hand: str
    confidence: float
    x: float
    y: float


class SwipeDetector:
    """Detects fast open-hand movements along one axis.

    Only the biggest (closest) hand is tracked (REQ §1.5). When it is clearly a different hand than
    before (big jump or palm size change), a new track starts, so switching hands is not a movement.
    Handedness labels are not used for tracking: they sometimes flip during fast movement.
    """

    def __init__(self) -> None:
        self._track: _Track | None = None
        self.moving = False  # the tracked hand is moving fast in the current frame
        self.tracked: HandObservation | None = None  # the hand tracked in the current frame

    def reset(self) -> None:
        self._track = None
        self.moving = False
        self.tracked = None

    def update(self, hands: list[HandObservation], now: int) -> list[SwipeEvent]:
        self.moving = False
        self.tracked = None
        track = self._track
        if track is not None and now - track.samples[-1].t > TRACK_GAP_MS:
            track = self._track = None  # hand gone: a pending swipe is discarded
        if not hands:
            return []
        h = max(hands, key=lambda o: o.size)
        self.tracked = h
        x, y = h.center
        if track is not None and not self._same_hand(track.samples[-1], h):
            track = None
        if track is None:
            track = self._track = _Track(started=now)
        open_hand = rules.open_palm(h.landmarks) >= SWIPE_OPEN_MIN
        track.samples.append(_Sample(now, x, y, open_hand, h.size))
        while now - track.samples[0].t > SWIPE_WINDOW_MS + SWIPE_CONFIRM_TIMEOUT_MS + 300:
            track.samples.popleft()
        track.samples[-1].speed = self._speed(track)
        self.moving = track.samples[-1].speed > MOVING_SPEED
        event = self._check(h.hand, track, now)
        if event is not None:
            self._restart(track)  # the same movement must not fire twice
            return [event]
        return []

    @staticmethod
    def _same_hand(last: _Sample, h: HandObservation) -> bool:
        if math.dist(h.center, (last.x, last.y)) > TRACK_MAX_JUMP:
            return False
        bigger, smaller = max(last.size, h.size), min(last.size, h.size)
        return smaller > 0 and bigger / smaller <= TRACK_MAX_SIZE_RATIO

    def clear_history(self) -> None:
        """Forget past movement (after a swipe fired), keep the track alive."""
        if self._track is not None:
            self._restart(self._track)

    @staticmethod
    def _restart(track: _Track) -> None:
        last = track.samples[-1]
        track.samples.clear()
        track.samples.append(last)
        track.pending = None

    @staticmethod
    def _speed(track: _Track) -> float:
        last = track.samples[-1]
        base = None
        for s in reversed(track.samples):
            if last.t - s.t >= SPEED_BASE_MS:
                base = s
                break
        if base is None or last.t - base.t > SPEED_MAX_MS:
            return 0.0
        return math.hypot(last.x - base.x, last.y - base.y) / ((last.t - base.t) / 1000)

    def _check(self, hand: str, track: _Track, now: int) -> SwipeEvent | None:
        last = track.samples[-1]
        if track.pending is not None:
            # confirm only when the hand comes to rest inside the frame; a hand that keeps going
            # (e.g. lowered out of the frame) or disappears does not swipe
            direction, detected_at, confidence = track.pending
            inside = (
                EDGE_MARGIN < last.x < 1 - EDGE_MARGIN and EDGE_MARGIN < last.y < 1 - EDGE_MARGIN
            )
            if inside and last.speed < REST_SPEED:
                track.pending = None
                return SwipeEvent(direction, hand, confidence, last.x, last.y)
            if now - detected_at > SWIPE_CONFIRM_TIMEOUT_MS or not inside:
                track.pending = None
            return None
        samples = list(track.samples)
        for i, start in enumerate(samples):
            if now - start.t > SWIPE_WINDOW_MS or start.t - track.started < SWIPE_SETTLED_MS:
                continue
            if start.speed > REST_SPEED:  # the movement must start from rest (not entering)
                continue
            dx, dy = last.x - start.x, last.y - start.y
            if abs(dx) >= SWIPE_MIN_X and abs(dx) >= SWIPE_AXIS_RATIO * abs(dy):
                direction = "swipe_right" if dx > 0 else "swipe_left"
                travel, need = abs(dx), SWIPE_MIN_X
            elif abs(dy) >= SWIPE_MIN_Y and abs(dy) >= SWIPE_AXIS_RATIO * abs(dx):
                direction = "swipe_down" if dy > 0 else "swipe_up"
                travel, need = abs(dy), SWIPE_MIN_Y
            else:
                continue
            # fingers look bent while the hand is blurred, so "open" is checked around the start
            if not any(
                s.open_hand for s in samples[: i + 1] if start.t - s.t <= SWIPE_OPEN_BEFORE_MS
            ):
                continue
            confidence = min(1.0, 0.7 + 0.3 * (travel - need) / need)
            track.pending = (direction, now, confidence)
            return None
        return None


# --- zoom frame -----------------------------------------------------------------------------

FRAME_MIN_SCORE = 0.7  # L-shape score of each hand
FRAME_HOLD_MS = 300  # both L-shapes held this long -> zoom starts (500 ms started too late)
FRAME_GAP_MS = 250  # frame lost longer than this -> zoom ends
FRAME_COOLDOWN_MS = 1000  # pause before the next zoom session can start


@dataclass(frozen=True)
class ZoomEvent:
    phase: str  # start | update | end
    scale: float
    x: float
    y: float


class FrameZoomTracker:
    """Two hands in L-shapes form a frame; its size drives a continuous zoom session."""

    def __init__(self) -> None:
        self.reset()

    def reset(self) -> None:
        self._first_seen: int | None = None
        self._last_seen: int | None = None
        self._active = False
        self._base = 1.0
        self._last_event: ZoomEvent | None = None
        self._cooldown_until = 0

    @property
    def engaged(self) -> bool:
        """A frame is being formed or a zoom session is active: other gestures are paused."""
        return self._active or self._first_seen is not None

    def update(self, hands: list[HandObservation], now: int) -> list[ZoomEvent]:
        frame = self._frame(hands)
        events: list[ZoomEvent] = []
        if frame is not None:
            size, cx, cy = frame
            if self._first_seen is None or now - (self._last_seen or now) > FRAME_GAP_MS:
                self._first_seen = now
            self._last_seen = now
            if self._active:
                event = ZoomEvent("update", size / self._base, cx, cy)
                events.append(event)
                self._last_event = event
            elif now - self._first_seen >= FRAME_HOLD_MS and now >= self._cooldown_until:
                self._active = True
                self._base = size
                event = ZoomEvent("start", 1.0, cx, cy)
                events.append(event)
                self._last_event = event
        elif self._last_seen is not None and now - self._last_seen > FRAME_GAP_MS:
            if self._active and self._last_event is not None:
                last = self._last_event
                events.append(ZoomEvent("end", last.scale, last.x, last.y))
                self._cooldown_until = now + FRAME_COOLDOWN_MS
            self._active = False
            self._first_seen = None
            self._last_seen = None
            self._last_event = None
        return events

    @staticmethod
    def _frame(hands: list[HandObservation]) -> tuple[float, float, float] | None:
        """(size, center x, center y) when one left and one right hand make L-shapes."""
        corners = {}
        for h in hands:
            if h.hand not in corners and rules.l_shape(h.landmarks) >= FRAME_MIN_SCORE:
                corners[h.hand] = rules.frame_corner(h.landmarks)
        if set(corners) != {"left", "right"}:
            return None
        (lx, ly), (rx, ry) = corners["left"], corners["right"]
        size = math.hypot(rx - lx, ry - ly)
        if size < 1e-3:
            return None
        return size, (lx + rx) / 2, (ly + ry) / 2
