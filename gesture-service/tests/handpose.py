"""Synthetic, idealized hand poses for tests (image coordinates, y grows downwards).

Base poses are built around a wrist at (0.5, 0.8) with a palm size of 0.2; ``place`` moves and
scales them so the palm center (landmark 9) ends up at a given point.
"""

from __future__ import annotations

import math

from gesture_service.recognizer import HandObservation, observation

Landmarks = list[tuple[float, float, float]]

FINGER_X = {"index": 0.44, "middle": 0.5, "ring": 0.56, "pinky": 0.62}
FINGER_IDS = {
    "index": (5, 6, 7, 8),
    "middle": (9, 10, 11, 12),
    "ring": (13, 14, 15, 16),
    "pinky": (17, 18, 19, 20),
}


def make_hand(extended: set[str] | bool, thumb: str) -> Landmarks:
    """extended: fingers that are straight (True = all, False = none);
    thumb: "spread" | "up" | "tucked" | "side" (pointing right, for the L-shape)."""
    if extended is True:
        extended = set(FINGER_IDS)
    elif extended is False:
        extended = set()
    lm: Landmarks = [(0.0, 0.0, 0.0)] * 21
    lm[0] = (0.5, 0.8, 0.0)
    for name, (mcp, pip, dip, tip) in FINGER_IDS.items():
        x = FINGER_X[name]
        lm[mcp] = (x, 0.6, 0.0)
        if name in extended:
            lm[pip], lm[dip], lm[tip] = (x, 0.5, 0.0), (x, 0.45, 0.0), (x, 0.4, 0.0)
        else:
            lm[pip], lm[dip], lm[tip] = (x, 0.53, 0.0), (x, 0.6, 0.0), (x, 0.66, 0.0)
    thumb_points = {
        "spread": [(0.44, 0.75), (0.38, 0.7), (0.32, 0.64), (0.28, 0.58)],
        "up": [(0.44, 0.7), (0.45, 0.58), (0.45, 0.5), (0.45, 0.42)],
        "tucked": [(0.45, 0.72), (0.46, 0.66), (0.47, 0.62), (0.48, 0.6)],
        "side": [(0.55, 0.75), (0.58, 0.68), (0.65, 0.66), (0.72, 0.65)],
    }[thumb]
    for i, (x, y) in enumerate(thumb_points, start=1):
        lm[i] = (x, y, 0.0)
    return lm


def finger_heart() -> Landmarks:
    """One-hand heart as the owner shows it: index finger straight up, the thumb tip crossing it
    near the DIP joint, other fingers curled."""
    lm = make_hand({"index"}, "tucked")
    thumb = [(0.47, 0.72), (0.49, 0.64), (0.47, 0.55), (0.445, 0.47)]
    for i, (x, y) in enumerate(thumb, start=1):
        lm[i] = (x, y, 0.0)
    return lm


def l_shape() -> Landmarks:
    """Index straight up, thumb pointing sideways, other fingers curled."""
    return make_hand({"index"}, "side")


def place(lm: Landmarks, cx: float, cy: float, scale: float = 1.0, angle: float = 0.0) -> Landmarks:
    """Rotate (degrees) and scale around the palm center, then move it to (cx, cy)."""
    ox, oy, _ = lm[9]
    a = math.radians(angle)
    out = []
    for x, y, z in lm:
        dx, dy = (x - ox) * scale, (y - oy) * scale
        out.append(
            (cx + dx * math.cos(a) - dy * math.sin(a), cy + dx * math.sin(a) + dy * math.cos(a), z)
        )
    return out


def hand(label: str, lm: Landmarks) -> HandObservation:
    return observation(label, lm)


OPEN = make_hand(True, "tucked")
LIKE = make_hand(False, "up")
FIST = make_hand(False, "tucked")
