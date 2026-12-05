"""Low-light detection for ``status.low_light`` (REQ §1.5, ADR 0017, 0020).

Low light is reported when, for ``HOLD_S`` seconds in a row, the mean frame brightness is below
``DARK_BRIGHTNESS`` **or** the processing rate is below ``LOW_FPS`` (in the dark the webcam's
exposure gets long and the frame rate drops, ADR 0017). It is cleared when, for ``HOLD_S`` seconds,
the brightness is above ``BRIGHT_BRIGHTNESS`` **and** the rate above ``OK_FPS``. The gap between the
thresholds (hysteresis) keeps the warning from blinking.

Measured on the laptop webcam: dark / shutter closed ~17, normal light 84-98 (0-255).
"""

from __future__ import annotations

from collections import deque

import cv2
import numpy as np

DARK_BRIGHTNESS = 40.0
BRIGHT_BRIGHTNESS = 55.0
LOW_FPS = 12.0
OK_FPS = 14.0
HOLD_S = 3.0
FPS_WINDOW_S = 2.0


def brightness(rgb: np.ndarray) -> float:
    """Mean brightness 0..255 of a frame, computed on a small copy (cheap)."""
    small = cv2.resize(rgb, (80, 60), interpolation=cv2.INTER_AREA)
    return float(cv2.cvtColor(small, cv2.COLOR_RGB2GRAY).mean())


class FpsMeter:
    """Processed frames per second over the last ``FPS_WINDOW_S`` seconds."""

    def __init__(self) -> None:
        self._times: deque[float] = deque()

    def reset(self) -> None:
        self._times.clear()

    def tick(self, now_s: float) -> float:
        self._times.append(now_s)
        while now_s - self._times[0] > FPS_WINDOW_S:
            self._times.popleft()
        span = now_s - self._times[0]
        if span < FPS_WINDOW_S / 2:  # not enough history yet: assume fine
            return OK_FPS + 1
        return (len(self._times) - 1) / span


class LowLightMonitor:
    def __init__(self) -> None:
        self.low_light = False
        self._since: float | None = None  # when the opposite condition started

    def reset(self) -> None:
        self.low_light = False
        self._since = None

    def update(self, mean_brightness: float, fps: float, now_s: float) -> bool:
        if self.low_light:
            switching = mean_brightness > BRIGHT_BRIGHTNESS and fps > OK_FPS
        else:
            switching = mean_brightness < DARK_BRIGHTNESS or fps < LOW_FPS
        if not switching:
            self._since = None
        elif self._since is None:
            self._since = now_s
        elif now_s - self._since >= HOLD_S:
            self.low_light = not self.low_light
            self._since = None
        return self.low_light
