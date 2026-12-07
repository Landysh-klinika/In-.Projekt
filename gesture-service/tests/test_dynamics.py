"""Swipes, heart and zoom frame on synthetic poses and trajectories."""

from handpose import FIST, LIKE, OPEN, finger_heart, hand, l_shape, place

from gesture_service import rules
from gesture_service.dynamics import FrameZoomTracker, SwipeDetector
from gesture_service.pipeline import GesturePipeline
from gesture_service.protocol import Config

STEP = 33  # ms per frame (~30 FPS)


def path(points: list[tuple[float, float]], ms: int) -> list[tuple[float, float]]:
    """Linear movement through ``points`` over ``ms`` milliseconds, one entry per frame."""
    frames = max(ms // STEP, 1)
    out = []
    for i in range(frames):
        t = i / frames * (len(points) - 1)
        k = min(int(t), len(points) - 2)
        f = t - k
        (x0, y0), (x1, y1) = points[k], points[k + 1]
        out.append((x0 + (x1 - x0) * f, y0 + (y1 - y0) * f))
    return out


def still(x: float, y: float, ms: int) -> list[tuple[float, float]]:
    return [(x, y)] * max(ms // STEP, 1)


def run_swipes(positions, pose=OPEN, label="right"):
    det = SwipeDetector()
    events, t = [], 0
    for x, y in positions:
        events += det.update([] if x is None else [hand(label, place(pose, x, y, 0.5))], t)
        t += STEP
    return [e.gesture for e in events]


def run_pipeline(frames, config=None):
    """frames: list of lists of HandObservation; returns protocol messages."""
    pipe = GesturePipeline(config or Config())
    out, t = [], 0
    for hands in frames:
        out += pipe.update(hands, t)
        t += STEP
    return out


# --- poses ---------------------------------------------------------------------------------


def test_heart_pose():
    lm = finger_heart()
    assert rules.heart(lm) > 0.9
    assert rules.classify(lm)[0] == "heart"
    assert rules.heart(LIKE) == 0
    assert rules.heart(FIST) < 0.3


def test_heart_with_bent_index_is_not_a_like():
    """The owner bends the index finger in a heart; four curled fingers + thumb up must still be a
    heart, not a like (ADR 0028)."""
    lm = list(finger_heart())
    lm[6], lm[7], lm[8] = (0.44, 0.5, 0.0), (0.47, 0.44, 0.0), (0.49, 0.45, 0.0)
    assert rules.heart(lm) > 0.8
    assert rules.thumbs_up(lm) < 0.2
    assert rules.classify(lm)[0] == "heart"


def t_hands() -> tuple[list, list]:
    """Top hand flat pointing left, bottom hand pointing up into the middle of it."""
    top = place(OPEN, 0.45, 0.4, 0.8, -90)  # fingers to the left
    bottom = place(OPEN, 0.5, 0.62, 0.8)  # fingers up, the tip just under the top hand
    return top, bottom


def test_t_pose():
    top, bottom = t_hands()
    assert rules.t_pose(top, bottom) > 0.9
    assert rules.t_pose(bottom, top) == 0  # the roles matter
    assert rules.find_t_pose([bottom, top])[0] > 0.9
    assert rules.find_t_pose([top])[0] == 0
    # two open palms side by side are no T
    assert rules.find_t_pose([place(OPEN, 0.3, 0.5), place(OPEN, 0.7, 0.5)])[0] == 0


def test_t_pose_fires_as_both_and_not_as_open_palm():
    top, bottom = t_hands()
    frames = [[hand("right", top), hand("left", bottom)]] * 60  # ~2 s
    msgs = [m for m in run_pipeline(frames) if m["type"] == "gesture"]
    assert [(m["gesture"], m["hand"]) for m in msgs] == [("t_pose", "both")]


def pointing(up: bool) -> list:
    """Index finger straight, other fingers curled, the thumb over the curled middle finger."""
    lm = list(make_pointing())
    return lm if up else [(x, 1.6 - y, z) for x, y, z in lm]


def make_pointing() -> list:
    lm = list(FIST)
    lm[6], lm[7], lm[8] = (0.44, 0.5, 0.0), (0.44, 0.45, 0.0), (0.44, 0.4, 0.0)
    lm[1], lm[2], lm[3], lm[4] = (
        (0.45, 0.72, 0.0),
        (0.47, 0.66, 0.0),
        (0.49, 0.6, 0.0),
        (0.5, 0.56, 0.0),
    )
    return lm


def test_pointing_up_and_down():
    assert rules.point_up(pointing(True)) > 0.9
    assert rules.point_down(pointing(True)) == 0
    assert rules.point_down(pointing(False)) > 0.9
    assert rules.classify(pointing(True))[0] == "point_up"
    assert rules.classify(pointing(False))[0] == "point_down"
    for other in (OPEN, LIKE, FIST, l_shape(), finger_heart()):
        assert rules.point_up(other) < 0.3 and rules.point_down(other) < 0.3


def test_pointing_is_sent_as_a_swipe_once_per_hold():
    frames = [[hand("right", place(pointing(False), 0.5, 0.5, 0.5))]] * 40
    gestures = [m["gesture"] for m in run_pipeline(frames) if m["type"] == "gesture"]
    assert gestures == ["swipe_down"]


def test_l_shape_pose():
    assert rules.l_shape(l_shape()) > 0.9
    assert rules.l_shape(place(l_shape(), 0.6, 0.3, 0.7, 180)) > 0.9  # rotation does not matter
    for other in (OPEN, LIKE, FIST, finger_heart()):
        assert rules.l_shape(other) < 0.3


# --- swipes --------------------------------------------------------------------------------


def test_swipe_right():
    moves = still(0.3, 0.5, 400) + path([(0.3, 0.5), (0.65, 0.5)], 330) + still(0.65, 0.5, 400)
    assert run_swipes(moves) == ["swipe_right"]


def test_swipe_left_up_down():
    assert run_swipes(
        still(0.7, 0.5, 400) + path([(0.7, 0.5), (0.35, 0.5)], 330) + still(0.35, 0.5, 400)
    ) == ["swipe_left"]
    assert run_swipes(
        still(0.5, 0.7, 400) + path([(0.5, 0.7), (0.5, 0.35)], 330) + still(0.5, 0.35, 400)
    ) == ["swipe_up"]
    assert run_swipes(
        still(0.5, 0.3, 400) + path([(0.5, 0.3), (0.5, 0.65)], 330) + still(0.5, 0.65, 400)
    ) == ["swipe_down"]


def test_swipe_without_a_full_stop():
    """The hand need not stop after a swipe, slowing down inside the frame is enough (ADR 0028)."""
    moves = (
        still(0.7, 0.5, 400)
        + path([(0.7, 0.5), (0.35, 0.5)], 330)
        + path([(0.35, 0.5), (0.3, 0.5)], 600)  # keeps drifting slowly
    )
    assert run_swipes(moves) == ["swipe_left"]


def test_swipe_at_low_fps_with_lost_frames():
    """~8 FPS and the blurred hand lost in the middle of the movement (session 3, ADR 0028)."""
    det = SwipeDetector()
    frames = [(0, 0.7), (125, 0.7), (250, 0.7), (375, None), (500, 0.25), (625, 0.25), (750, 0.26)]
    events = []
    for t, x in frames:
        events += det.update([] if x is None else [hand("right", place(OPEN, x, 0.6, 0.5))], t)
    assert [e.gesture for e in events] == ["swipe_left"]


def test_swipe_counts_when_the_hand_is_lost_at_the_end():
    """The blurred hand disappears right after a fast swipe, well inside the frame (ADR 0033)."""
    moves = still(0.3, 0.5, 400) + path([(0.3, 0.5), (0.65, 0.5)], 230) + [(None, None)] * 15
    assert run_swipes(moves) == ["swipe_right"]


def test_swipe_down_does_not_count_when_the_hand_is_lost():
    """A hand lowered to rest blurs and is lost too: no swipe down on loss (ADR 0033)."""
    moves = still(0.5, 0.3, 400) + path([(0.5, 0.3), (0.5, 0.62)], 230) + [(None, None)] * 15
    assert run_swipes(moves) == []


def test_swipe_may_start_from_a_slowly_moving_hand():
    """People raise the hand and swipe in one motion (session 6, ADR 0033)."""
    drift = path([(0.3, 0.55), (0.33, 0.5)], 200)  # ~0.3 frame/s, still settling
    moves = still(0.3, 0.55, 150) + drift + path([(0.33, 0.5), (0.68, 0.5)], 260)
    moves += still(0.68, 0.5, 400)
    assert run_swipes(moves) == ["swipe_right"]


def test_slow_movement_is_not_a_swipe():
    moves = still(0.3, 0.5, 400) + path([(0.3, 0.5), (0.65, 0.5)], 1500) + still(0.65, 0.5, 400)
    assert run_swipes(moves) == []


def test_short_movement_is_not_a_swipe():
    moves = still(0.4, 0.5, 400) + path([(0.4, 0.5), (0.5, 0.5)], 200) + still(0.5, 0.5, 400)
    assert run_swipes(moves) == []


def test_diagonal_movement_is_not_a_swipe():
    moves = still(0.3, 0.3, 400) + path([(0.3, 0.3), (0.6, 0.6)], 330) + still(0.6, 0.6, 400)
    assert run_swipes(moves) == []


def test_fist_does_not_swipe():
    moves = still(0.3, 0.5, 400) + path([(0.3, 0.5), (0.65, 0.5)], 330) + still(0.65, 0.5, 400)
    assert run_swipes(moves, pose=FIST) == []


def test_hand_entering_the_frame_is_not_a_swipe():
    # appears at the bottom already moving up, then stops
    moves = path([(0.5, 0.95), (0.5, 0.5)], 400) + still(0.5, 0.5, 400)
    assert run_swipes(moves) == []


def test_hand_lowered_out_of_the_frame_is_not_a_swipe():
    moves = still(0.5, 0.4, 400) + path([(0.5, 0.4), (0.5, 0.99)], 400) + [(None, None)] * 10
    assert run_swipes(moves) == []


# --- pipeline: swipes + static -----------------------------------------------------------


def test_swipe_does_not_also_fire_open_palm_or_swipe_back():
    moves = (
        still(0.3, 0.5, 400)
        + path([(0.3, 0.5), (0.65, 0.5)], 330)
        + still(0.65, 0.5, 300)
        + path([(0.65, 0.5), (0.3, 0.5)], 330)  # hand returns
        + still(0.3, 0.5, 300)
    )
    frames = [[hand("right", place(OPEN, x, y, 0.5))] for x, y in moves]
    gestures = [m["gesture"] for m in run_pipeline(frames) if m["type"] == "gesture"]
    assert gestures == ["swipe_right"]


def test_open_palm_held_still_fires_once():
    frames = [[hand("right", place(OPEN, 0.5, 0.5, 0.5))]] * 80
    gestures = [m["gesture"] for m in run_pipeline(frames) if m["type"] == "gesture"]
    assert gestures == ["open_palm"]


def palm_times(frames) -> list[int]:
    """Times (ms) at which a pause fires."""
    return [m["timestamp"] for m in run_pipeline(frames) if m.get("gesture") == "open_palm"]


def test_pause_needs_two_seconds():
    """ADR 0032: the open palm must be held 2 s."""
    times = palm_times([[hand("right", place(OPEN, 0.5, 0.5, 0.5))]] * 80)
    assert len(times) == 1
    assert 2000 <= times[0] <= 2200


def test_pause_hold_restarts_when_the_palm_moves():
    """A palm that drifts more than 0.1 of the frame starts the 2 s again (ADR 0032)."""
    drift = [(0.5 + 0.004 * i, 0.5) for i in range(40)]  # 0.16 in ~1.3 s, slower than a swipe
    still = [(0.66, 0.5)] * 70
    frames = [[hand("right", place(OPEN, x, y, 0.5))] for x, y in drift + still]
    times = palm_times(frames)
    assert len(times) == 1
    assert times[0] >= 40 * STEP + 1500  # counted again from the drift, not from the start


def test_no_pause_after_a_sharp_unrecognized_movement():
    """A fast diagonal movement (no swipe) blocks the pause for 2 s (ADR 0032)."""
    before = [(0.3, 0.3)] * 15
    sharp = [(0.3 + 0.03 * i, 0.3 + 0.03 * i) for i in range(1, 11)]  # diagonal, ~0.9 frame/s+
    after = [(0.6, 0.6)] * 130
    frames = [[hand("right", place(OPEN, x, y, 0.5))] for x, y in before + sharp + after]
    gestures = [m["gesture"] for m in run_pipeline(frames) if m["type"] == "gesture"]
    assert gestures == ["open_palm"]
    times = palm_times(frames)
    assert times[0] >= (15 + 10) * STEP + 2000 + 1500  # block 2 s, then the 2 s hold


def test_heart_held_fires_once():
    frames = [[hand("right", place(finger_heart(), 0.5, 0.5, 0.5))]] * 40
    gestures = [m["gesture"] for m in run_pipeline(frames) if m["type"] == "gesture"]
    assert gestures == ["heart"]


# --- zoom frame ----------------------------------------------------------------------------


def frame_hands(gap: float, cy: float = 0.5):
    """Two L-shaped hands, corners ``gap`` apart horizontally around x = 0.5."""
    left = place(l_shape(), 0.5 - gap / 2, cy, 0.4)
    right = place(l_shape(), 0.5 + gap / 2, cy, 0.4, 180)
    return [hand("left", left), hand("right", right)]


def test_zoom_session_start_update_end():
    frames = (
        [frame_hands(0.3)] * 12  # hold ~400 ms -> start
        + [frame_hands(0.3 + 0.01 * i) for i in range(1, 16)]  # spread to 0.45
        + [[]] * 10  # hands gone -> end
    )
    msgs = [m for m in run_pipeline(frames) if m["type"] == "zoom"]
    assert msgs[0]["phase"] == "start"
    assert msgs[0]["scale"] == 1.0
    assert msgs[-1]["phase"] == "end"
    assert 1.4 < msgs[-1]["scale"] < 1.6
    assert all(m["phase"] == "update" for m in msgs[1:-1])


def test_zoom_needs_both_hands_in_l_shape():
    tracker = FrameZoomTracker()
    one = frame_hands(0.3)[:1]
    events = []
    for i in range(30):
        events += tracker.update(one, i * STEP)
    assert events == []


def test_zoom_disabled_by_config():
    frames = [frame_hands(0.3)] * 30
    msgs = run_pipeline(frames, Config(zoom_enabled=False))
    assert [m for m in msgs if m["type"] == "zoom"] == []


def test_zoom_center_moves_with_hands():
    frames = [frame_hands(0.3, 0.5)] * 12 + [frame_hands(0.3, 0.5 - 0.01 * i) for i in range(10)]
    msgs = [m for m in run_pipeline(frames) if m["type"] == "zoom"]
    assert msgs[-1]["center"]["y"] < msgs[0]["center"]["y"] - 0.05


def test_zoom_jitter_is_ignored():
    frames = [frame_hands(0.3)] * 12 + [
        frame_hands(0.3 + (0.002 if i % 2 else -0.002)) for i in range(20)
    ]
    msgs = [m for m in run_pipeline(frames) if m["type"] == "zoom"]
    assert {m["scale"] for m in msgs} == {1.0}


def test_zoom_is_smoothed():
    """A sudden jump of the frame size is followed gradually, not in one step (ADR 0028)."""
    frames = [frame_hands(0.3)] * 12 + [frame_hands(0.45)] * 15
    scales = [m["scale"] for m in run_pipeline(frames) if m["type"] == "zoom"]
    updates = [s for s in scales[1:] if s != 1.0]  # after the frames held still
    assert 1.0 < updates[0] < 1.3
    assert updates == sorted(updates)
    assert updates[-1] > 1.45
