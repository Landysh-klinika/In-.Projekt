"""Dev tool: scripted live test of static gestures + landmark recorder.

    uv run python -m gesture_service.tools.diagnose --record session.jsonl

The tool prompts the user through phases (``--scenario static``: open palm, like, dislike with each
hand; ``--scenario dynamic``: swipes, heart, zoom frame, natural movements; ``--scenario tune``:
heart vs like / dislike and many swipes; ``--scenario vertical``: up / down swipes and zoom,
ADR 0028; ``--scenario t``: the "T" pose for TikTok, Q14), classifies every frame
with the service's recognizer and rules, and prints per phase:
the share of frames with a hand, the share of frames where the rules see the expected gesture,
and the events the service's ``GesturePipeline`` produces.

``--record`` saves hand landmarks per frame as JSON lines (numbers only - never images); such
recordings are used as fixtures (``tests/fixtures``) and for offline tuning of the rules.
"""

from __future__ import annotations

import argparse
import json
import time
from collections import defaultdict
from collections.abc import Iterable
from pathlib import Path
from typing import Any

from gesture_service import rules
from gesture_service.protocol import Config

STATIC_PHASES: list[tuple[str, str | None, str, float]] = [
    # (phase id, expected gesture, prompt, seconds)
    ("prepare", None, "Get ready: sit ~50 cm from the camera", 4),
    ("right_palm", "open_palm", "RIGHT hand: OPEN PALM", 6),
    ("right_like", "thumbs_up", "RIGHT hand: LIKE (thumb up)", 6),
    ("right_dislike", "thumbs_down", "RIGHT hand: DISLIKE (thumb down)", 6),
    ("rest1", None, "Hand DOWN, out of the frame", 3),
    ("left_palm", "open_palm", "LEFT hand: OPEN PALM", 6),
    ("left_like", "thumbs_up", "LEFT hand: LIKE (thumb up)", 6),
    ("left_dislike", "thumbs_down", "LEFT hand: DISLIKE (thumb down)", 6),
    ("rest2", None, "Hand DOWN, out of the frame", 3),
]

# Dynamic gestures (ADR 0019). "expected" here is the event the phase is about; several
# repetitions per phase are intended.
DYNAMIC_PHASES: list[tuple[str, str | None, str, float]] = [
    ("prepare", None, "Get ready: sit ~50 cm from the camera, RIGHT hand", 4),
    ("swipe_left", "swipe_left", "OPEN hand: swipe LEFT 3 times (stop after each, pause 1 s)", 10),
    ("swipe_right", "swipe_right", "OPEN hand: swipe RIGHT 3 times (stop, pause 1 s)", 10),
    ("swipe_up", "swipe_up", "OPEN hand: swipe UP 3 times (stop, pause 1 s)", 10),
    ("swipe_down", "swipe_down", "OPEN hand: swipe DOWN 3 times (stop, pause 1 s)", 10),
    ("heart", "heart", "Finger HEART (thumb + index), hold 1 s, drop, repeat 2 times", 8),
    ("zoom_in", "zoom", "BOTH hands L-frame, hold, then SPREAD hands apart", 8),
    ("zoom_out", "zoom", "BOTH hands L-frame wide, hold, then bring hands TOGETHER", 8),
    ("natural", None, "Move naturally: raise / lower hands, scratch head, NO gestures", 10),
    ("rest", None, "Hands DOWN, out of the frame", 3),
]
# Tuning session for ADR 0028: the heart against like / dislike, many swipes per direction.
TUNE_PHASES: list[tuple[str, str | None, str, float]] = [
    ("prepare", None, "Get ready: sit ~50 cm from the camera, RIGHT hand", 4),
    ("heart", "heart", "Finger HEART your usual way, hold 1-2 s, drop, repeat 4 times", 14),
    ("like", "thumbs_up", "LIKE (thumb up), hold 1-2 s, drop, repeat 3 times", 10),
    ("dislike", "thumbs_down", "DISLIKE (thumb down), hold 1-2 s, drop, repeat 3 times", 10),
    ("swipe_left", "swipe_left", "OPEN hand: swipe LEFT 5 times, your natural way", 14),
    ("swipe_right", "swipe_right", "OPEN hand: swipe RIGHT 5 times, your natural way", 14),
    ("swipe_up", "swipe_up", "OPEN hand: swipe UP 5 times, your natural way", 14),
    ("swipe_down", "swipe_down", "OPEN hand: swipe DOWN 5 times, your natural way", 14),
    ("natural", None, "Move naturally: raise / lower hands, scratch head, NO gestures", 10),
    ("rest", None, "Hands DOWN, out of the frame", 3),
]
# Vertical swipes and zoom out (ADR 0028, after the live check).
VERTICAL_PHASES: list[tuple[str, str | None, str, float]] = [
    ("prepare", None, "Get ready: sit ~50 cm from the camera, RIGHT hand", 4),
    ("swipe_up", "swipe_up", "OPEN hand: swipe UP 5 times, your natural way", 14),
    ("swipe_down", "swipe_down", "OPEN hand: swipe DOWN 5 times, your natural way", 14),
    ("zoom_in", "zoom", "BOTH hands L-frame, hold, then SPREAD hands apart; repeat 2 times", 12),
    (
        "zoom_out",
        "zoom",
        "BOTH hands L-frame wide, hold, then bring hands TOGETHER; repeat 2 times",
        12,
    ),
    ("natural", None, "Move naturally: raise / lower hands, NO gestures", 10),
    ("rest", None, "Hands DOWN, out of the frame", 3),
]
# "T" (time-out) pose for opening TikTok - feasibility check (Q14).
T_PHASES: list[tuple[str, str | None, str, float]] = [
    ("prepare", None, "Get ready: sit ~50 cm from the camera, both hands free", 4),
    (
        "t_pose",
        "t_pose",
        "T: one palm flat on top, fingertips of the other hand up into it; hold 2 s, drop, x3",
        16,
    ),
    ("two_palms", None, "Both OPEN palms side by side (not touching), hold, x2", 8),
    ("zoom_frame", None, "BOTH hands L-frame, hold", 6),
    ("natural", None, "Move naturally: touch hands, clap, rub hands, NO gestures", 10),
    ("rest", None, "Hands DOWN, out of the frame", 3),
]
# Swipes in good light (~30 FPS), the owner's natural way (ADR 0032 follow-up).
SWIPES_PHASES: list[tuple[str, str | None, str, float]] = [
    ("prepare", None, "Get ready: sit ~50 cm from the camera, lamp on, RIGHT hand", 4),
    ("swipe_left", "swipe_left", "OPEN hand: swipe LEFT 5 times, your natural way", 14),
    ("swipe_right", "swipe_right", "OPEN hand: swipe RIGHT 5 times, your natural way", 14),
    ("swipe_up", "swipe_up", "OPEN hand: swipe UP 5 times, your natural way", 14),
    ("swipe_down", "swipe_down", "OPEN hand: swipe DOWN 5 times, your natural way", 14),
    ("palm", "open_palm", "OPEN PALM: hold still for 3 s, drop, repeat 2 times", 10),
    ("natural", None, "Move naturally: raise / lower hands, scratch head, NO gestures", 10),
    ("rest", None, "Hands DOWN, out of the frame", 3),
]
# Short swipes and direction changes, good light (ADR 0033 follow-up).
SHORT_PHASES: list[tuple[str, str | None, str, float]] = [
    ("prepare", None, "Get ready: sit ~50 cm from the camera, lamp on, RIGHT hand", 4),
    (
        "short_left",
        "swipe_left",
        "SHORT swipes LEFT x5 (small movement, the way you'd like it)",
        14,
    ),
    ("short_right", "swipe_right", "SHORT swipes RIGHT x5 (small movement)", 14),
    ("alternate", None, "Alternate: LEFT, RIGHT, LEFT, RIGHT ... (pause 1 s between)", 14),
    ("in_frame_up", "swipe_up", "Hand IN the frame, then swipe UP and stop in the frame, x5", 14),
    (
        "in_frame_down",
        "swipe_down",
        "Hand IN the frame, then swipe DOWN and stop in the frame, x5",
        14,
    ),
    ("rest", None, "Hands DOWN, out of the frame", 3),
]
# Pointing up / down as the vertical "swipe" (ADR 0034) and poses it must not be confused with.
POINT_PHASES: list[tuple[str, str | None, str, float]] = [
    ("prepare", None, "Get ready: sit ~50 cm from the camera, lamp on, RIGHT hand", 4),
    ("point_up", "point_up", "Index finger UP (others curled), hold 1 s, drop, x4", 12),
    ("point_down", "point_down", "Index finger DOWN (others curled), hold 1 s, drop, x4", 12),
    ("heart", "heart", "Finger HEART, hold 1 s, drop, x2", 8),
    ("like", "thumbs_up", "LIKE, hold 1 s, drop, x2", 8),
    ("one_l", None, "ONE hand L-shape (index up, thumb to the side), hold, x2", 8),
    ("natural", None, "Move naturally, point at things on the screen, NO gestures", 10),
    ("rest", None, "Hands DOWN, out of the frame", 3),
]
SCENARIOS = {
    "static": STATIC_PHASES,
    "dynamic": DYNAMIC_PHASES,
    "tune": TUNE_PHASES,
    "vertical": VERTICAL_PHASES,
    "t": T_PHASES,
    "swipes": SWIPES_PHASES,
    "short": SHORT_PHASES,
    "point": POINT_PHASES,
}
SETTLE_MS = 1000  # the first second of a phase is ignored in frame statistics


def fired_per_phase(rows: Iterable[dict[str, Any]], config: Config | None = None) -> dict:
    """Replay a recorded session through the service's GesturePipeline.

    Returns, per phase, the produced events: gesture names, and ``zoom xN.NN`` for each finished
    zoom session (N.NN = final scale).
    """
    from gesture_service.pipeline import GesturePipeline
    from gesture_service.recognizer import observation

    pipeline = GesturePipeline(config or Config())
    fired: dict[str, list[str]] = defaultdict(list)
    for row in rows:
        hands = [observation(h["hand"], h["landmarks"]) for h in row["hands"]]
        hands.sort(key=lambda h: h.size, reverse=True)
        for msg in pipeline.update(hands, row["t"]):
            if msg["type"] == "gesture":
                fired[row["phase"]].append(msg["gesture"])
            elif msg["phase"] == "end":
                fired[row["phase"]].append(f"zoom x{msg['scale']:.2f}")
    return fired


def frame_stats(rows: Iterable[dict[str, Any]], threshold: float = 0.7) -> dict:
    """Per phase: frames, frames with a hand, frames where rules see the expected gesture."""
    stats: dict[str, dict[str, int]] = defaultdict(lambda: defaultdict(int))
    phase_start: dict[str, int] = {}
    for row in rows:
        phase = row["phase"]
        phase_start.setdefault(phase, row["t"])
        if row["t"] - phase_start[phase] < SETTLE_MS:
            continue
        s = stats[phase]
        s["frames"] += 1
        s["hand"] += bool(row["hands"])
        results = (rules.classify(h["landmarks"]) for h in row["hands"])
        seen = {g for g, score in results if g and score >= threshold}
        if row["expected"] in seen:
            s["hit"] += 1
        if seen - {row["expected"]}:
            s["wrong"] += 1
    return stats


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--camera", type=int, default=0)
    parser.add_argument("--record", type=Path, default=None, help="JSON lines file for landmarks")
    parser.add_argument("--time-scale", type=float, default=1.0, help="scale phase durations")
    parser.add_argument("--scenario", choices=sorted(SCENARIOS), default="static")
    args = parser.parse_args()

    from gesture_service.camera import Camera
    from gesture_service.recognizer import GestureRecognizer

    recognizer = GestureRecognizer()
    camera = Camera(args.camera)
    rows: list[dict[str, Any]] = []
    t_start = time.monotonic()
    try:
        phases = SCENARIOS[args.scenario]
        for phase, expected, prompt, seconds in phases:
            seconds *= args.time_scale
            print(f"\n>>> {prompt}  ({seconds:.0f} s)", flush=True)
            t_phase = time.monotonic()
            last_tick = None
            while (elapsed := time.monotonic() - t_phase) < seconds:
                tick = int(seconds - elapsed) + 1  # seconds left, rounded up
                if tick != last_tick:
                    print(f"    {tick}...", end="", flush=True)
                    last_tick = tick
                rgb = camera.read_mirrored_rgb()
                ts = int(time.monotonic() * 1000)
                hands = recognizer.recognize(rgb, ts)
                rows.append(
                    {
                        "t": ts,
                        "phase": phase,
                        "expected": expected,
                        "hands": [
                            {
                                "hand": h.hand,
                                "landmarks": [[round(v, 4) for v in p] for p in h.landmarks],
                            }
                            for h in hands
                        ],
                    }
                )
            print(flush=True)
    finally:
        camera.release()
        recognizer.close()

    elapsed = time.monotonic() - t_start
    print(f"\nDone: {len(rows)} frames, {len(rows) / elapsed:.1f} fps")
    stats = frame_stats(rows)
    fired = fired_per_phase(rows)
    print(f"{'phase':<14}{'expected':<13}{'hand%':>6}{'hit%':>6}{'wrong%':>8}   fired by filter")
    for phase, expected, _, _ in phases[1:]:
        s = stats[phase]
        n = max(s["frames"], 1)
        hit = f"{100 * s['hit'] / n:.0f}" if expected in rules.RULES else "-"
        print(
            f"{phase:<14}{expected or '-':<13}{100 * s['hand'] / n:>5.0f}%{hit:>5}%"
            f"{100 * s['wrong'] / n:>7.0f}%   {', '.join(fired[phase]) or '-'}"
        )
    if args.record:
        with args.record.open("w", encoding="utf-8") as f:
            for row in rows:
                f.write(json.dumps(row) + "\n")
        print(f"\nLandmarks recorded to {args.record}")


if __name__ == "__main__":
    main()
