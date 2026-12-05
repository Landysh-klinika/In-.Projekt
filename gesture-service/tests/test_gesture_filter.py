from gesture_service.gesture_filter import GRACE_MS, Candidate, GestureFilter
from gesture_service.protocol import Config

LIKE = Candidate("thumbs_up", "right", 0.9, 0.5, 0.5)


def run(f: GestureFilter, start: int, end: int, step: int = 33, candidate=LIKE):
    fired = []
    for t in range(start, end, step):
        fired += f.update([candidate] if candidate else [], t)
    return fired


def test_fires_after_hold_time():
    f = GestureFilter(Config(hold_ms=500))
    assert run(f, 0, 495) == []
    assert [x.gesture for x in run(f, 495, 600)] == ["thumbs_up"]


def test_fires_once_per_hold():
    f = GestureFilter(Config(hold_ms=500, cooldown_ms=1000))
    assert len(run(f, 0, 5000)) == 1


def test_release_and_hold_again_after_cooldown():
    f = GestureFilter(Config(hold_ms=500, cooldown_ms=1000))
    assert len(run(f, 0, 600)) == 1
    run(f, 600, 900, candidate=None)  # released
    assert len(run(f, 900, 2000)) == 1


def test_cooldown_blocks_quick_repeat():
    f = GestureFilter(Config(hold_ms=100, cooldown_ms=1000))
    first = run(f, 0, 200)
    assert len(first) == 1
    run(f, 200, 400, candidate=None)
    # held again from 400: hold is satisfied at ~500 ms, but the cooldown lasts 1000 ms
    fired = run(f, 400, 1400)
    assert len(fired) == 1
    assert fired[0].timestamp_ms - first[0].timestamp_ms >= 1000


def test_short_dropout_does_not_break_hold():
    f = GestureFilter(Config(hold_ms=500))
    run(f, 0, 300)
    f.update([], 300 + GRACE_MS - 20)
    assert len(run(f, 300 + GRACE_MS - 10, 560)) == 1


def test_long_dropout_restarts_hold():
    f = GestureFilter(Config(hold_ms=500))
    run(f, 0, 400)
    f.update([], 400 + GRACE_MS + 50)
    assert run(f, 600, 900) == []


def test_below_threshold_is_ignored():
    f = GestureFilter(Config(confidence_threshold=0.95))
    assert run(f, 0, 2000) == []


def test_disabled_gesture_is_ignored():
    f = GestureFilter(Config(enabled_gestures=frozenset({"open_palm"})))
    assert run(f, 0, 2000) == []


def test_best_confidence_wins_between_hands():
    f = GestureFilter(Config(hold_ms=0))
    left = Candidate("thumbs_up", "left", 0.8, 0.2, 0.5)
    right = Candidate("thumbs_up", "right", 0.95, 0.8, 0.5)
    (fired,) = f.update([left, right], 0)
    assert fired.hand == "right"


def test_fire_instant_respects_cooldown():
    f = GestureFilter(Config(cooldown_ms=1000))
    swipe = Candidate("swipe_left", "right", 0.9, 0.5, 0.5)
    assert f.fire_instant(swipe, 0) is not None
    assert f.fire_instant(swipe, 500) is None
    assert f.fire_instant(swipe, 1000) is not None
