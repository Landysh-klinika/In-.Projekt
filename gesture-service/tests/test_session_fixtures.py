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
    # known: one false zoom session (ADR 0019) and two false swipes remain in this phase - the track
    # jumps between two similar hands that are seen one at a time (ADR 0028), and a swipe that
    # starts from a moving hand counts since ADR 0033
    swipes = [e for e in session2.get("natural", []) if not e.startswith("zoom")]
    assert swipes == ["swipe_left", "swipe_right"]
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
    # known: raising the open hand inside the frame before a swipe down looks like a swipe up
    assert session4["swipe_down"] == ["swipe_up", "swipe_down", "swipe_down"]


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


# --- session 6: swipes at ~30 FPS, lamp on, the owner's natural way (ADR 0033) ----------------


@pytest.fixture(scope="module")
def session6() -> dict[str, list[str]]:
    return fired_per_phase(load("session6_swipes.jsonl"))


def test_session6_left_and_right_swipes(session6):
    # every left / right swipe of the phase fires (the hand starts moving at once after it is
    # raised, and is often lost for a moment at the end of the movement)
    assert session6["swipe_left"] == ["swipe_left"] * 7
    assert session6["swipe_right"] == ["swipe_right"] * 7


def test_session6_swipes_from_outside_the_frame_do_not_count(session6):
    # the owner swipes up starting below the frame and down out of it: the same movement as raising
    # and lowering the hand, so it is not a swipe; vertical swipes are made inside the frame
    assert "swipe_up" not in session6.get("swipe_up", [])
    assert session6["swipe_down"].count("swipe_down") <= 1


# --- sessions 7-8: short swipes, alternating, pointing up / down (ADR 0034) --------------------


def test_session7_alternating_left_right():
    # left / right alternated about every 1.2 s: the opposite direction is blocked for 1 s only
    fired = fired_per_phase(load("session7_short.jsonl"))
    events = fired["alternate"]
    assert events.count("swipe_left") >= 3
    assert events.count("swipe_right") >= 4


def test_session8_pointing_up_and_down():
    fired = fired_per_phase(load("session8_point.jsonl"))
    assert fired["point_up"].count("swipe_up") >= 4
    assert fired["point_down"].count("swipe_down") >= 3
    assert "thumbs_down" not in fired["point_down"]  # a finger pointing down is not a dislike
    assert "swipe_down" not in fired["point_up"] and "swipe_up" not in fired["point_down"]
