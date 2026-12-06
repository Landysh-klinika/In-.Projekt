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


@pytest.fixture(scope="module")
def session4() -> dict[str, list[str]]:
    return fired_per_phase(load("session4_vertical.jsonl"))


@pytest.fixture(scope="module")
def session3() -> dict[str, list[str]]:
    return fired_per_phase(load("session3_tune.jsonl"))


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


# --- session 2: swipes, heart, zoom frame (current behaviour, ADR 0019, 0028) ----------------


def zooms(events: list[str]) -> list[float]:
    return [float(m.group(1)) for e in events if (m := re.fullmatch(r"zoom x([\d.]+)", e))]


@pytest.mark.parametrize(
    ("phase", "direction", "opposite", "at_least"),
    [
        ("swipe_left", "swipe_left", "swipe_right", 3),
        # known weak: these right swipes are slow (~0.5 frame/s) and are missed; two hand
        # movements fire as left (one at the phase start, one return movement)
        ("swipe_right", "swipe_right", None, 0),
        ("swipe_up", "swipe_up", "swipe_down", 1),  # known weak: 1 of 3, small movements
        ("swipe_down", "swipe_down", "swipe_up", 3),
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
    # known: one false zoom session (ADR 0019) and one false swipe remain in this phase - the track
    # jumps between two similar hands that are seen one at a time (ADR 0028)
    assert [e for e in session2.get("natural", []) if not e.startswith("zoom")] == ["swipe_right"]
    assert session2.get("rest", []) == []


# --- session 3: the owner's heart vs like / dislike, swipes at ~8 FPS (ADR 0028) -------------


def test_session3_heart_is_not_a_like(session3):
    assert session3["heart"] == ["heart"]


def test_session3_like_and_dislike(session3):
    assert session3["like"] == ["thumbs_up"] * 3
    assert session3["dislike"] == ["thumbs_down"]


def test_session3_swipes_left(session3):
    # the other directions: the hand is lost while moving at ~8 FPS, nothing fires (and nothing
    # wrong fires)
    assert session3["swipe_left"].count("swipe_left") >= 5
    assert "swipe_right" not in session3["swipe_left"]
    for phase in ("swipe_right", "swipe_up", "swipe_down", "natural", "rest"):
        assert session3.get(phase, []) == [], phase


# --- session 4: up / down swipes and zoom at ~8 FPS (ADR 0028) -------------------------------


def test_session4_vertical_swipes(session4):
    # most up swipes are not seen at all (the blurred hand is lost), so only a few fire
    assert session4["swipe_up"] == ["swipe_up"]
    assert session4["swipe_down"] == ["swipe_down", "swipe_down"]


def test_session4_zoom_in_and_out(session4):
    zoom_in = zooms(session4["zoom_in"])
    assert len(zoom_in) == 4
    assert all(s > 1.3 for s in zoom_in), zoom_in
    # the first zoom out session ends at once (the L-shapes are lost); the base is the median of the
    # held frame, so the zoom out is not cut short
    zoom_out = zooms(session4["zoom_out"])
    assert zoom_out[1:] == sorted(zoom_out[1:], reverse=True)
    assert zoom_out[-1] < 0.5
    assert zoom_out[1] < 0.85


# --- session 5: the secret two-hand "T" at ~30 FPS, lamp on (ADR 0030) -------------------------


@pytest.fixture(scope="module")
def session5() -> dict[str, list[str]]:
    return fired_per_phase(load("session5_t.jsonl"))


def test_session5_t_pose_fires_once_per_hold(session5):
    assert session5["t_pose"].count("t_pose") == 3
    assert [e for e in session5["t_pose"] if e != "t_pose"] == []  # no swipe while forming the T


def test_session5_two_palms_are_a_pause_not_a_t(session5):
    assert "t_pose" not in session5["two_palms"]


@pytest.mark.parametrize(
    "name",
    ["session1_static", "session2_dynamic", "session3_tune", "session4_vertical", "session5_t"],
)
def test_no_t_pose_outside_its_phase(name):
    fired = fired_per_phase(load(f"{name}.jsonl"))
    for phase, events in fired.items():
        if phase != "t_pose":
            assert "t_pose" not in events, (name, phase)
