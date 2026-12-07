"""Hand poses from landmarks (ADR 0018, 0019): static gestures (open palm, like, dislike,
one-hand heart) and the L-shape used by the two-hand zoom frame.

All checks use 2D normalized image coordinates and are scale-invariant: distances are divided by
the palm size (wrist -> middle finger MCP). Each rule returns a confidence in 0..1.

Landmark indices (MediaPipe hand model):
0 wrist; thumb 1 CMC, 2 MCP, 3 IP, 4 tip; index 5 MCP, 6 PIP, 7 DIP, 8 tip; middle 9-12;
ring 13-16; pinky 17-20.
"""

from __future__ import annotations

import math
from collections.abc import Sequence

Point = Sequence[float]  # (x, y[, z])

WRIST = 0
THUMB_MCP, THUMB_IP, THUMB_TIP = 2, 3, 4
INDEX_MCP = 5
INDEX_PIP, INDEX_DIP, INDEX_TIP = 6, 7, 8
FINGERS = {  # name -> (PIP, TIP)
    "index": (6, 8),
    "middle": (10, 12),
    "ring": (14, 16),
    "pinky": (18, 20),
}
MIDDLE_MCP = 9


def _dist(a: Point, b: Point) -> float:
    return math.hypot(a[0] - b[0], a[1] - b[1])


def _ramp(value: float, zero_at: float, one_at: float) -> float:
    """Linear 0..1 ramp: 0 at ``zero_at``, 1 at ``one_at`` (works in both directions)."""
    t = (value - zero_at) / (one_at - zero_at)
    return max(0.0, min(1.0, t))


def finger_extension_ratio(lm: Sequence[Point], finger: str) -> float:
    """dist(wrist, tip) / dist(wrist, PIP): ~1.3+ when straight, < 1 when curled."""
    pip, tip = FINGERS[finger]
    d_pip = _dist(lm[WRIST], lm[pip])
    return _dist(lm[WRIST], lm[tip]) / d_pip if d_pip > 1e-6 else 1.0


def finger_extended(lm: Sequence[Point], finger: str) -> float:
    return _ramp(finger_extension_ratio(lm, finger), 1.1, 1.25)


def finger_folded(lm: Sequence[Point], finger: str) -> float:
    return _ramp(finger_extension_ratio(lm, finger), 1.1, 0.95)


def palm_size(lm: Sequence[Point]) -> float:
    return max(_dist(lm[WRIST], lm[MIDDLE_MCP]), 1e-6)


def thumb_extended(lm: Sequence[Point]) -> float:
    """Thumb tip far from the index MCP (not tucked against the hand)."""
    return _ramp(_dist(lm[THUMB_TIP], lm[INDEX_MCP]) / palm_size(lm), 0.4, 0.65)


def thumb_vertical(lm: Sequence[Point]) -> float:
    """-1..1: +1 thumb points straight up in the image, -1 straight down."""
    dx = lm[THUMB_TIP][0] - lm[THUMB_MCP][0]
    dy = lm[THUMB_TIP][1] - lm[THUMB_MCP][1]
    length = math.hypot(dx, dy)
    return -dy / length if length > 1e-6 else 0.0


def _folded(lm: Sequence[Point], fingers: Sequence[str]) -> float:
    """Mean "curled" score of the fingers, but a single straight finger caps it."""
    scores = [finger_folded(lm, f) for f in fingers]
    return min(sum(scores) / len(scores), min(scores) + 0.25)


def _folded_four(lm: Sequence[Point]) -> float:
    return _folded(lm, tuple(FINGERS))


def open_palm(lm: Sequence[Point]) -> float:
    # The thumb is ignored: people often keep it next to the index finger (live test, ADR 0018).
    return min(finger_extended(lm, f) for f in FINGERS)


def _segment_distance(p: Point, a: Point, b: Point) -> float:
    dx, dy = b[0] - a[0], b[1] - a[1]
    length2 = dx * dx + dy * dy
    t = 0.0
    if length2 > 0:
        t = max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / length2))
    return math.hypot(p[0] - (a[0] + t * dx), p[1] - (a[1] + t * dy))


def thumb_index_distance(lm: Sequence[Point]) -> float:
    """Distance from the thumb tip to the upper part of the index finger (PIP -> tip), in palm
    sizes: < ~0.6 in a finger heart, > ~0.95 in a like / dislike (ADR 0028, session 3)."""
    d = min(
        _segment_distance(lm[THUMB_TIP], lm[INDEX_PIP], lm[INDEX_DIP]),
        _segment_distance(lm[THUMB_TIP], lm[INDEX_DIP], lm[INDEX_TIP]),
    )
    return d / palm_size(lm)


# the thumb tip counts as "on the index finger" below ON, "off" above OFF (ADR 0028)
THUMB_ON_INDEX = 0.6
THUMB_OFF_INDEX = 0.8


def heart(lm: Sequence[Point]) -> float:
    """One-hand "finger heart": the thumb tip lies on the upper part of the index finger and is not
    below its middle joint, middle / ring / pinky curled. The index finger may be bent - people
    often bend it (ADR 0028, replaces the straight-index rule of ADR 0019)."""
    size = palm_size(lm)
    thumb_on_index = _ramp(thumb_index_distance(lm), THUMB_OFF_INDEX, THUMB_ON_INDEX)
    thumb_high = _ramp((lm[INDEX_PIP][1] - lm[THUMB_TIP][1]) / size, -0.15, 0.05)
    # a fist also has the thumb on the index finger: in a heart the index tip is raised well above
    # its knuckle and the thumb tip is far from the knuckle (sessions 1-3)
    index_raised = _ramp((lm[INDEX_MCP][1] - lm[INDEX_TIP][1]) / size, 0.3, 0.8)
    thumb_raised = _ramp(_dist(lm[THUMB_TIP], lm[INDEX_MCP]) / size, 0.8, 1.1)
    return min(
        _folded(lm, ("middle", "ring", "pinky")),
        thumb_on_index,
        thumb_high,
        index_raised,
        thumb_raised,
    )


def thumbs_up(lm: Sequence[Point]) -> float:
    # a heart with a bent index finger also has four fingers curled and the thumb up (ADR 0028)
    return min(
        _folded_four(lm),
        thumb_extended(lm),
        _ramp(thumb_vertical(lm), 0.4, 0.7),
        1.0 - heart(lm),
    )


def thumbs_down(lm: Sequence[Point]) -> float:
    return min(_folded_four(lm), thumb_extended(lm), _ramp(-thumb_vertical(lm), 0.4, 0.7))


def l_shape(lm: Sequence[Point]) -> float:
    """Index finger straight, thumb spread at roughly a right angle, other fingers curled -
    one corner of the two-hand zoom frame (ADR 0019)."""
    ix = lm[INDEX_TIP][0] - lm[INDEX_MCP][0], lm[INDEX_TIP][1] - lm[INDEX_MCP][1]
    tx = lm[THUMB_TIP][0] - lm[THUMB_MCP][0], lm[THUMB_TIP][1] - lm[THUMB_MCP][1]
    norm = math.hypot(*ix) * math.hypot(*tx)
    cos = (ix[0] * tx[0] + ix[1] * tx[1]) / norm if norm > 1e-9 else 1.0
    right_angle = _ramp(abs(cos), 0.8, 0.6)  # about 45..135 degrees (live test, ADR 0019)
    return min(
        finger_extended(lm, "index"),
        thumb_extended(lm),
        _folded(lm, ("middle", "ring", "pinky")),
        right_angle,
    )


def frame_corner(lm: Sequence[Point]) -> tuple[float, float]:
    """Corner of an L-shaped hand: between the thumb MCP and the index MCP."""
    return (
        (lm[THUMB_MCP][0] + lm[INDEX_MCP][0]) / 2,
        (lm[THUMB_MCP][1] + lm[INDEX_MCP][1]) / 2,
    )


def _finger_angle(lm: Sequence[Point]) -> float:
    """Direction of the hand (middle finger MCP -> tip) in degrees: 0 = right, 90 = up."""
    dx = lm[12][0] - lm[MIDDLE_MCP][0]
    dy = lm[12][1] - lm[MIDDLE_MCP][1]
    return math.degrees(math.atan2(-dy, dx))


def t_pose(top: Sequence[Point], bottom: Sequence[Point]) -> float:
    """Two-hand "T" (time-out, Q14 / ADR 0030): ``top`` is an open hand held flat (horizontal),
    ``bottom`` an open hand pointing up whose middle fingertip touches ``top`` and whose wrist is
    well below it. Tuned on the owner's recorded session 5."""
    size = palm_size(top)
    a = abs(_finger_angle(top))
    horizontal = _ramp(min(a, 180 - a), 35, 20)
    vertical = _ramp(abs(_finger_angle(bottom) - 90), 35, 20)
    opened = min(open_palm(top), open_palm(bottom))
    touch = _ramp(_segment_distance(bottom[12], top[WRIST], top[12]) / size, 1.1, 0.75)
    below = _ramp((bottom[WRIST][1] - max(top[WRIST][1], top[12][1])) / size, 0.3, 0.8)
    return min(horizontal, vertical, opened, touch, below)


def find_t_pose(hands: Sequence[Sequence[Point]]) -> tuple[float, int, int]:
    """Best "T" among the hands: (score, index of the top hand, index of the bottom hand);
    score 0 when fewer than two hands are seen. Handedness labels are not used: they are often
    wrong when the hands touch."""
    best = (0.0, -1, -1)
    for i, top in enumerate(hands):
        for j, bottom in enumerate(hands):
            if i != j and (score := t_pose(top, bottom)) > best[0]:
                best = (score, i, j)
    return best


def _index_angle(lm: Sequence[Point]) -> float:
    """Direction of the index finger (MCP -> tip) in degrees: 0 = right, 90 = up, -90 = down."""
    dx = lm[INDEX_TIP][0] - lm[INDEX_MCP][0]
    dy = lm[INDEX_TIP][1] - lm[INDEX_MCP][1]
    return math.degrees(math.atan2(-dy, dx))


def _pointing(lm: Sequence[Point], target_angle: float) -> float:
    """Index finger straight and pointing at ``target_angle``, middle / ring / pinky curled, the
    thumb kept at the curled fingers (not spread as in the zoom L), and not a heart. ADR 0034."""
    size = palm_size(lm)
    off = abs((_index_angle(lm) - target_angle + 180) % 360 - 180)
    thumb_in = _ramp(_dist(lm[THUMB_TIP], lm[FINGERS["middle"][0]]) / size, 0.9, 0.6)
    # a finger pointing down is often foreshortened (towards the camera): a softer "straight"
    # than finger_extended (session 8)
    straight = _ramp(finger_extension_ratio(lm, "index"), 0.95, 1.05)
    return min(
        straight,
        _folded(lm, ("middle", "ring", "pinky")),
        _ramp(off, 35, 20),
        thumb_in,
        1.0 - heart(lm),  # the thumb often lies along the index finger, a heart is different
    )


def point_up(lm: Sequence[Point]) -> float:
    return _pointing(lm, 90)


def point_down(lm: Sequence[Point]) -> float:
    return _pointing(lm, -90)


RULES = {
    "open_palm": open_palm,
    "thumbs_up": thumbs_up,
    "thumbs_down": thumbs_down,
    "heart": heart,
    "point_up": point_up,
    "point_down": point_down,
}


def classify(lm: Sequence[Point]) -> tuple[str | None, float]:
    """Best static gesture by rules and its confidence (``None`` if all scores are 0)."""
    name, score = max(((n, rule(lm)) for n, rule in RULES.items()), key=lambda t: t[1])
    return (name, score) if score > 0 else (None, 0.0)
