"""Camera preview window with the hand skeleton (REQ §8, ADR 0011).

Shown by the service itself in an OpenCV window, so frames never leave the service process.
Enabled with ``config.preview``. Nothing is saved.
"""

from __future__ import annotations

import cv2
import numpy as np

from gesture_service.recognizer import HandObservation

WINDOW = "HandMouse - camera preview"

# MediaPipe hand skeleton (pairs of landmark indices).
CONNECTIONS = (
    (0, 1), (1, 2), (2, 3), (3, 4),
    (0, 5), (5, 6), (6, 7), (7, 8),
    (5, 9), (9, 10), (10, 11), (11, 12),
    (9, 13), (13, 14), (14, 15), (15, 16),
    (13, 17), (0, 17), (17, 18), (18, 19), (19, 20),
)  # fmt: skip

COLORS = {"left": (255, 160, 0), "right": (0, 200, 255)}  # BGR


def draw(rgb: np.ndarray, hands: list[HandObservation], lines: list[str]) -> np.ndarray:
    """BGR image for the preview: mirrored frame, skeletons, hand labels and status lines."""
    img = cv2.cvtColor(rgb, cv2.COLOR_RGB2BGR)
    h, w = img.shape[:2]
    for hand in hands:
        color = COLORS.get(hand.hand, (200, 200, 200))
        pts = [(int(x * w), int(y * h)) for x, y, _ in hand.landmarks]
        for a, b in CONNECTIONS:
            cv2.line(img, pts[a], pts[b], color, 2, cv2.LINE_AA)
        for p in pts:
            cv2.circle(img, p, 3, (255, 255, 255), -1, cv2.LINE_AA)
        label = hand.hand + (f" {hand.gesture} {hand.gesture_score:.2f}" if hand.gesture else "")
        cv2.putText(img, label, (pts[0][0] - 40, pts[0][1] + 20), cv2.FONT_HERSHEY_SIMPLEX, 0.5,
                    color, 1, cv2.LINE_AA)  # fmt: skip
    for i, text in enumerate(lines):
        cv2.putText(img, text, (10, 22 + 20 * i), cv2.FONT_HERSHEY_SIMPLEX, 0.55, (0, 255, 0), 1,
                    cv2.LINE_AA)  # fmt: skip
    return img


class PreviewWindow:
    """Shows / hides the window; must be used from one thread (the recognition thread)."""

    def __init__(self) -> None:
        self._open = False
        self._closed_by_user = False

    def show(self, image: np.ndarray) -> None:
        if self._closed_by_user:
            return
        cv2.imshow(WINDOW, image)
        cv2.waitKey(1)
        self._open = True
        if cv2.getWindowProperty(WINDOW, cv2.WND_PROP_VISIBLE) < 1:  # closed with the X button
            self._closed_by_user = True
            self.hide()

    def hide(self) -> None:
        if self._open:
            cv2.destroyWindow(WINDOW)
            cv2.waitKey(1)
            self._open = False

    def allow_again(self) -> None:
        """Called when the app turns the preview setting on again."""
        self._closed_by_user = False
