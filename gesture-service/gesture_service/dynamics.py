"""Dynamic gestures: swipes and the two-hand zoom frame (REQ §1.2, ADR 0008, 0012, 0019).

Both detectors are fed once per frame with the hands of that frame and a timestamp in ms.
Coordinates are normalized 0..1 in the mirrored frame (x to the user's right, y down).
"""

from __future__ import annotations

import math
import statistics
from collections import deque
from dataclasses import dataclass, field

from gesture_service import rules
from gesture_service.recognizer import HandObservation

# --- swipes ---------------------------------------------------------------------------------

SWIPE_WINDOW_MS = 700  # the movement must happen within this time (REQ §1.2: 0.3-0.7 s)
# minimal travel, share of the frame width / height; at ~8 FPS a fast hand is often seen only at
# the start of the movement, an up swipe was seen over 0.11-0.18 (session 3, ADR 0028)
SWIPE_MIN_X = 0.15
SWIPE_MIN_Y = 0.12
SWIPE_AXIS_RATIO = 1.5  # the main axis must dominate the other one
# mean speed of the movement, frame units per second: slow moves are not swipes
SWIPE_MIN_SPEED = 0.7
SWIPE_SETTLED_MS = 100  # the hand must have been visible this long before the movement starts
# (2 frames at ~8 FPS: people raise the hand and swipe at once, session 3)
SWIPE_CONFIRM_TIMEOUT_MS = 500  # a detected swipe must slow down inside the frame within this
SWIPE_OPEN_MIN = 0.5  # open-palm score that counts as "open hand"
SWIPE_OPEN_BEFORE_MS = 250  # the hand must be open at the start or shortly before it
SWIPE_OPEN_SHARE = 0.5  # share of open-hand samples during the movement
EDGE_MARGIN = 0.03  # a swipe that ends this close to the frame edge is treated as leaving
MOVING_SPEED = 1.0  # frame units per second: faster hands do not count as static gestures
# (0.5 broke the hold of a pointing finger that drifts a little, session 8, ADR 0034)
# a swipe starts from a hand slower than this - not a hand entering the frame; people raise the hand
# and swipe in one motion, so it need not be at rest (session 6, ~30 FPS)
START_SPEED = 0.7
# a pending swipe whose hand is lost (blurred) at least this far from the frame edge in the swipe
# direction still counts (not for swipes down: a lowered hand is lost too; session 6)
LOST_EDGE_MARGIN = 0.15
# a swipe is confirmed once the hand slows down below this inside the frame; it need not stop
# (ADR 0028) - a hand lowered out of the frame keeps going and is not confirmed
CONFIRM_SPEED = 0.8
SPEED_BASE_MS = 100  # speed is measured against a sample at least this old ...
SPEED_MAX_MS = 400  # ... and at most this old
# Fast movement blurs the hand and MediaPipe often loses it for a few frames (live test, ADR 0019):
# a gap up to this long does not break the track.
TRACK_GAP_MS = 350
TRACK_MAX_JUMP = 0.6  # a hand further than this from the track is a different hand ...
TRACK_MAX_SIZE_RATIO = 1.8  # ... and so is a hand whose palm size changed this much ...
TRACK_SIZE_JUMP = 0.25  # ... and moved at least this far; a blurred or tilted hand right after a
# fast movement can look 2-3x smaller in place (session 2, ADR 0028) ...
TRACK_MAX_SIZE_RATIO_NEAR = 3.0  # ... but not more than this
SIMILAR_SIZE = 0.75  # hands at least this share of the biggest one count as the same size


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
    hand: str = "right"  # handedness label of the last sample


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
        self.speed = 0.0  # speed of the tracked hand in the current frame, frame units per second
        self.track_age = 0  # ms since the tracked hand appeared
        self.tracked: HandObservation | None = None  # the hand tracked in the current frame

    def reset(self) -> None:
        self._track = None
        self.moving = False
        self.tracked = None

    def update(self, hands: list[HandObservation], now: int) -> list[SwipeEvent]:
        self.moving = False
        self.speed = 0.0
        self.track_age = 0
        self.tracked = None
        track = self._track
        if track is not None and track.pending is not None and not hands:
            event = self._lost_while_pending(track)
            if event is not None:
                return [event]
        if track is not None and now - track.samples[-1].t > TRACK_GAP_MS:
            track = self._track = None  # hand gone: a pending swipe is discarded
        if not hands:
            return []
        h = self._pick(hands, track)
        self.tracked = h
        x, y = h.center
        if track is not None and not self._same_hand(track.samples[-1], h):
            track = None
        if track is None:
            track = self._track = _Track(started=now)
        open_hand = rules.open_palm(h.landmarks) >= SWIPE_OPEN_MIN
        track.samples.append(_Sample(now, x, y, open_hand, h.size))
        track.hand = h.hand
        while now - track.samples[0].t > SWIPE_WINDOW_MS + SWIPE_CONFIRM_TIMEOUT_MS + 300:
            track.samples.popleft()
        track.samples[-1].speed = self._speed(track)
        self.speed = track.samples[-1].speed
        self.track_age = now - track.started
        self.moving = self.speed > MOVING_SPEED
        event = self._check(h.hand, track, now)
        if event is not None:
            self._restart(track)  # the same movement must not fire twice
            return [event]
        return []

    @staticmethod
    def _direction(dx: float, dy: float, min_x: float, min_y: float) -> str | None:
        if abs(dx) >= min_x and abs(dx) >= SWIPE_AXIS_RATIO * abs(dy):
            return "swipe_right" if dx > 0 else "swipe_left"
        if abs(dy) >= min_y and abs(dy) >= SWIPE_AXIS_RATIO * abs(dx):
            return "swipe_down" if dy > 0 else "swipe_up"
        return None

    def _lost_while_pending(self, track: _Track) -> SwipeEvent | None:
        """The hand of a detected swipe disappeared (motion blur): fire if it was lost well inside
        the frame in the swipe direction, otherwise drop the swipe. Not swipes down: a hand
        lowered to rest blurs and is lost the same way (ADR 0033)."""
        direction, _, confidence = track.pending  # type: ignore[misc]
        track.pending = None
        if direction == "swipe_down":
            return None
        last = track.samples[-1]
        room = {
            "swipe_left": last.x,
            "swipe_right": 1 - last.x,
            "swipe_up": last.y,
            "swipe_down": 1 - last.y,
        }[direction]
        if room < LOST_EDGE_MARGIN:
            return None
        self._restart(track)
        return SwipeEvent(direction, track.hand, confidence, last.x, last.y)

    @staticmethod
    def _pick(hands: list[HandObservation], track: _Track | None) -> HandObservation:
        """The biggest hand; among hands of about the same size, the one nearest to the track, so
        that two similar hands do not make the track jump between them (session 2, ADR 0028)."""
        biggest = max(hands, key=lambda o: o.size)
        if track is None:
            return biggest
        last = track.samples[-1]
        similar = [o for o in hands if o.size >= SIMILAR_SIZE * biggest.size]
        return min(similar, key=lambda o: math.dist(o.center, (last.x, last.y)))

    @staticmethod
    def _same_hand(last: _Sample, h: HandObservation) -> bool:
        if math.dist(h.center, (last.x, last.y)) > TRACK_MAX_JUMP:
            return False
        bigger, smaller = max(last.size, h.size), min(last.size, h.size)
        if smaller <= 0:
            return False
        ratio = bigger / smaller
        if math.dist(h.center, (last.x, last.y)) < TRACK_SIZE_JUMP:
            return ratio <= TRACK_MAX_SIZE_RATIO_NEAR
        return ratio <= TRACK_MAX_SIZE_RATIO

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
            # confirm only when the hand slows down inside the frame; a hand that keeps going
            # (e.g. lowered out of the frame) or disappears does not swipe
            direction, detected_at, confidence = track.pending
            inside = (
                EDGE_MARGIN < last.x < 1 - EDGE_MARGIN and EDGE_MARGIN < last.y < 1 - EDGE_MARGIN
            )
            if inside and last.speed < CONFIRM_SPEED:
                track.pending = None
                return SwipeEvent(direction, hand, confidence, last.x, last.y)
            if now - detected_at > SWIPE_CONFIRM_TIMEOUT_MS or not inside:
                track.pending = None
            return None
        samples = list(track.samples)
        for i, start in enumerate(samples):
            if now - start.t > SWIPE_WINDOW_MS:
                continue
            dx, dy = last.x - start.x, last.y - start.y
            direction = self._direction(dx, dy, SWIPE_MIN_X, SWIPE_MIN_Y)
            if direction is None:
                continue
            # a hand entering the frame (just appeared or already fast) is being raised, not
            # swiping: a swipe up from below the frame looks the same as raising the hand, so
            # vertical swipes are made inside the frame (session 6, ADR 0033)
            if start.t - track.started < SWIPE_SETTLED_MS or start.speed > START_SPEED:
                continue
            if direction in ("swipe_left", "swipe_right"):
                travel, need = abs(dx), SWIPE_MIN_X
            else:
                travel, need = abs(dy), SWIPE_MIN_Y
            if travel / max((last.t - start.t) / 1000, 1e-3) < SWIPE_MIN_SPEED:
                continue
            # fingers look bent while the hand is blurred, so "open" is checked around the start
            if not any(
                s.open_hand for s in samples[: i + 1] if start.t - s.t <= SWIPE_OPEN_BEFORE_MS
            ):
                continue
            # ... but a hand that curls its fingers for most of the movement is going back to rest,
            # not swiping (session 2, ADR 0028)
            moving = samples[i:]
            if sum(s.open_hand for s in moving) < SWIPE_OPEN_SHARE * len(moving):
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
# Smoothing (ADR 0028): exponential smoothing of the frame size and center, and a dead zone so that
# hand jitter does not shake the picture.
# time constant of the smoothing, ms: the weight of a new frame depends on the time since the last
# one, so the lag is the same at 8 and at 30 FPS
ZOOM_SMOOTHING_MS = 120
ZOOM_DEAD_SCALE = 0.015  # scale changes smaller than this are ignored ...
ZOOM_DEAD_MOVE = 0.006  # ... and so are center moves smaller than this (share of the frame)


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
        self._hold_sizes: list[float] = []  # frame sizes while the frame is held before the start
        self._smooth_t = 0  # time of the last smoothed value
        self._smooth: tuple[float, float, float] | None = None  # size, x, y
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
                self._hold_sizes = []
            self._last_seen = now
            if not self._active:
                self._hold_sizes.append(size)
            if self._active:
                event = self._smoothed(size, cx, cy, now)
                events.append(event)
                self._last_event = event
            elif now - self._first_seen >= FRAME_HOLD_MS and now >= self._cooldown_until:
                self._active = True
                # the hands often start moving during the hold: the base is the median size of the
                # held frame, so a zoom out is not cut short (live check, ADR 0028)
                self._base = statistics.median([*self._hold_sizes, size])
                self._smooth = (self._base, cx, cy)
                self._smooth_t = now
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

    def _smoothed(self, size: float, cx: float, cy: float, now: int) -> ZoomEvent:
        s0, x0, y0 = self._smooth or (size, cx, cy)
        a = 1 - math.exp(-max(now - self._smooth_t, 0) / ZOOM_SMOOTHING_MS)
        self._smooth_t = now
        self._smooth = (s0 + a * (size - s0), x0 + a * (cx - x0), y0 + a * (cy - y0))
        s, x, y = self._smooth
        scale = s / self._base
        last = self._last_event
        if last is not None:
            if abs(scale - last.scale) < ZOOM_DEAD_SCALE:
                scale = last.scale
            if math.hypot(x - last.x, y - last.y) < ZOOM_DEAD_MOVE:
                x, y = last.x, last.y
        return ZoomEvent("update", scale, x, y)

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
