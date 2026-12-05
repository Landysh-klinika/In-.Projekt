"""Runs the real MediaPipe model on synthetic frames (no camera, no stored images)."""

import numpy as np
import pytest

from gesture_service.pipeline import static_candidates
from gesture_service.recognizer import (
    DEFAULT_MODEL,
    GestureRecognizer,
    HandObservation,
    ModelLoadError,
)


def test_model_file_is_present():
    assert DEFAULT_MODEL.is_file()


def test_blank_frame_has_no_hands():
    rec = GestureRecognizer()
    try:
        frame = np.zeros((480, 640, 3), dtype=np.uint8)
        assert rec.recognize(frame, 0) == []
        assert rec.recognize(frame, 0) == []  # equal timestamps are made increasing
    finally:
        rec.close()


def test_missing_model_raises(tmp_path):
    with pytest.raises(ModelLoadError):
        GestureRecognizer(tmp_path / "missing.task")


def test_static_candidates_skip_hands_without_gesture():
    pts = tuple((0.1 * (i % 10), 0.05 * i, 0.0) for i in range(21))
    hands = [
        HandObservation("right", pts, "thumbs_up", 0.9),
        HandObservation("left", pts, None, 0.0),
    ]
    (c,) = static_candidates(hands)
    assert (c.gesture, c.hand, c.confidence) == ("thumbs_up", "right", 0.9)
    assert (c.x, c.y) == pts[9][:2]


def test_handedness_labels_are_swapped_to_the_real_hand():
    from gesture_service.recognizer import real_hand

    assert real_hand("Left") == "right"
    assert real_hand("Right") == "left"
