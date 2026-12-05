"""Regression tests on recorded live sessions (landmarks only, ADR 0005)."""

import json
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
