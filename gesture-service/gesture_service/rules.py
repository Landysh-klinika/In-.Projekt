"""Rule-based static gestures from hand landmarks (candidate replacement for MediaPipe's canned
classifier, being evaluated with ``tools/diagnose.py``).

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


def _folded_four(lm: Sequence[Point]) -> float:
    scores = [finger_folded(lm, f) for f in FINGERS]
    return min(sum(scores) / len(scores), min(scores) + 0.25)


def open_palm(lm: Sequence[Point]) -> float:
    # The thumb is ignored: people often keep it next to the index finger (live test, ADR 0018).
    return min(finger_extended(lm, f) for f in FINGERS)


def thumbs_up(lm: Sequence[Point]) -> float:
    return min(_folded_four(lm), thumb_extended(lm), _ramp(thumb_vertical(lm), 0.4, 0.7))


def thumbs_down(lm: Sequence[Point]) -> float:
    return min(_folded_four(lm), thumb_extended(lm), _ramp(-thumb_vertical(lm), 0.4, 0.7))


RULES = {"open_palm": open_palm, "thumbs_up": thumbs_up, "thumbs_down": thumbs_down}


def classify(lm: Sequence[Point]) -> tuple[str | None, float]:
    """Best static gesture by rules and its confidence (``None`` if all scores are 0)."""
    name, score = max(((n, rule(lm)) for n, rule in RULES.items()), key=lambda t: t[1])
    return (name, score) if score > 0 else (None, 0.0)
