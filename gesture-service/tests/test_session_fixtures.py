"""Regression tests on recorded live sessions (landmarks only, ADR 0005, 0018, 0019)."""

import json
import re
from pathlib import Path

import pytest

from gesture_service.tools.diagnose import fired_per_phase, frame_stats

FIXTURES = Path(__file__).parent / "fixtures"


def load(name: str) -> list[dict]:
    with (FIXTURES / name).open(encoding="utf-8") as f:
        return [json.loads(line) for line in f]


@pytest.fixture(scope="module")
def session1() -> list[dict]:
    return load("session1_static.jsonl")


@pytest.fixture(scope="module")
def session2() -> dict[str, list[str]]:
    return fired_per_phase(load("session2_dynamic.jsonl"))


# --- session 1: open palm / like / dislike ----------------------------------------------------


def test_each_gesture_fires_exactly_once(session1):
    fired = fired_per_phase(session1)
    expected = {r["phase"]: r["expected"] for r in session1}
    for phase, gesture in expected.items():
        if gesture is None:
            assert fired.get(phase, []) == [], f"false gesture in {phase}: {fired.get(phase)}"
        else:
            assert fired.get(phase, []) == [gesture], f"{phase}: {fired.get(phase)}"


def test_no_wrong_gestures_in_most_frames(session1):
    for phase, s in frame_stats(session1).items():
        assert s["wrong"] / max(s["frames"], 1) <= 0.1, phase


# --- session 2: swipes, heart, zoom frame (current behaviour, ADR 0019) ----------------------


def zooms(events: list[str]) -> list[float]:
    return [float(m.group(1)) for e in events if (m := re.fullmatch(r"zoom x([\d.]+)", e))]


@pytest.mark.parametrize(
    ("phase", "direction", "opposite", "at_least"),
    [
        ("swipe_left", "swipe_left", "swipe_right", 3),
        ("swipe_right", "swipe_right", None, 1),  # known weak: 1 of 3 (+1 left at phase start)
        ("swipe_up", "swipe_up", "swipe_down", 1),  # known weak: 1 of 3
        ("swipe_down", "swipe_down", "swipe_up", 2),
    ],
)
def test_swipes(session2, phase, direction, opposite, at_least):
    events = session2.get(phase, [])
    assert events.count(direction) >= at_least, events
    if opposite:
        assert opposite not in events, events


def test_no_pause_between_swipes(session2):
    for phase in ("swipe_left", "swipe_right", "swipe_up", "swipe_down"):
        assert "open_palm" not in session2.get(phase, []), phase


def test_heart(session2):
    assert session2["heart"].count("heart") == 2


def test_zoom_in_by_spreading_hands(session2):
    scales = zooms(session2["zoom_in"])
    assert len(scales) == 1
    assert scales[0] > 1.1


def test_no_gestures_in_natural_movements(session2):
    # known: one false zoom session remains in this phase (ADR 0019)
    assert [e for e in session2.get("natural", []) if not e.startswith("zoom")] == []
    assert session2.get("rest", []) == []
