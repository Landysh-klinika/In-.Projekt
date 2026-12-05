"""Hand landmarks from MediaPipe Hand Landmarker + static gestures from our rules (ADR 0018).

MediaPipe finds up to two hands and their 21 landmarks; ``rules.classify`` turns landmarks into
open palm / like / dislike with a confidence. Dynamic gestures (swipes, frame) are built on the
same landmarks in later steps.
"""

from __future__ import annotations

import os
from dataclasses import dataclass
from pathlib import Path

import numpy as np

os.environ.setdefault("GLOG_minloglevel", "2")  # quieter MediaPipe native logging

import mediapipe as mp  # noqa: E402
from mediapipe.tasks.python import BaseOptions, vision  # noqa: E402

from gesture_service import rules  # noqa: E402

DEFAULT_MODEL = Path(__file__).parent / "models" / "hand_landmarker.task"

PALM_CENTER = 9  # middle finger MCP landmark: stable point for the hand position

# MediaPipe labels handedness of the mirrored frames we feed it the opposite way round
# (measured in the live test, ADR 0018), so labels are swapped to get the user's real hand.
_REAL_HAND = {"Left": "right", "Right": "left"}


@dataclass(frozen=True)
class HandObservation:
    """One hand in one frame. Coordinates are normalized 0..1 in the mirrored frame."""

    hand: str  # "left" | "right" - the user's actual hand
    landmarks: tuple[tuple[float, float, float], ...]  # 21 points (x, y, z)
    gesture: str | None  # best static gesture by rules, if any
    gesture_score: float

    @property
    def center(self) -> tuple[float, float]:
        x, y, _ = self.landmarks[PALM_CENTER]
        return x, y

    @property
    def size(self) -> float:
        """Palm size (wrist -> middle MCP), normalized; bigger means closer to the camera."""
        return rules.palm_size(self.landmarks)


class ModelLoadError(RuntimeError):
    pass


class GestureRecognizer:
    """Runs MediaPipe in VIDEO mode: call ``recognize`` with increasing timestamps."""

    def __init__(self, model_path: Path = DEFAULT_MODEL, num_hands: int = 2) -> None:
        if not model_path.is_file():
            raise ModelLoadError(f"model file not found: {model_path}")
        options = vision.HandLandmarkerOptions(
            base_options=BaseOptions(model_asset_path=str(model_path)),
            running_mode=vision.RunningMode.VIDEO,
            num_hands=num_hands,
        )
        try:
            self._landmarker = vision.HandLandmarker.create_from_options(options)
        except Exception as e:  # MediaPipe raises plain RuntimeError/ValueError
            raise ModelLoadError(str(e)) from e
        self._last_ts = -1

    def recognize(self, rgb: np.ndarray, timestamp_ms: int) -> list[HandObservation]:
        """``rgb`` must already be mirrored (flipped horizontally), as the user sees themself."""
        ts = max(timestamp_ms, self._last_ts + 1)  # VIDEO mode needs strictly increasing time
        self._last_ts = ts
        image = mp.Image(image_format=mp.ImageFormat.SRGB, data=np.ascontiguousarray(rgb))
        return to_observations(self._landmarker.detect_for_video(image, ts))

    def close(self) -> None:
        self._landmarker.close()


def real_hand(mediapipe_label: str) -> str:
    return _REAL_HAND.get(mediapipe_label, "right")


def observation(hand: str, landmarks) -> HandObservation:
    """Build an observation from a real-hand label and 21 landmarks (also used for replays)."""
    points = tuple(tuple(float(v) for v in p) for p in landmarks)
    gesture, score = rules.classify(points)
    return HandObservation(hand=hand, landmarks=points, gesture=gesture, gesture_score=score)


def to_observations(result: vision.HandLandmarkerResult) -> list[HandObservation]:
    hands: list[HandObservation] = []
    for i, landmarks in enumerate(result.hand_landmarks):
        label = result.handedness[i][0].category_name if result.handedness[i] else "Left"
        hands.append(observation(real_hand(label or ""), [(p.x, p.y, p.z) for p in landmarks]))
    # Bigger (closer) hands first: REQ §1.5 - the hand closest to the camera wins ties.
    hands.sort(key=lambda h: h.size, reverse=True)
    return hands
