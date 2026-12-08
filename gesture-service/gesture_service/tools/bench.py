"""Dev tool: measure the gesture service's processing time and CPU load (REQ §10, stage 7).

    uv run python -m gesture_service.tools.bench --seconds 40

Runs the same camera -> recognizer -> pipeline loop as the service (no WebSocket, no window) while
the user shows gestures, and prints:
- frame rate and the time between frames (the camera's share of the latency);
- per frame: recognition (MediaPipe) and gesture logic time, and the whole processing time from the
  moment the frame was read to the moment the protocol message would be sent;
- the events the pipeline produced;
- CPU load of this process (all cores = 100 %, and in "one core" units).
Nothing is saved: frames are processed in memory only (REQ §1.1).
"""

from __future__ import annotations

import argparse
import os
import statistics
import time

from gesture_service import protocol
from gesture_service.protocol import Config


def pct(values: list[float], q: float) -> float:
    s = sorted(values)
    return s[min(len(s) - 1, int(q * len(s)))] if s else 0.0


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--camera", type=int, default=0)
    parser.add_argument("--seconds", type=float, default=40)
    args = parser.parse_args()

    from gesture_service.camera import Camera
    from gesture_service.pipeline import GesturePipeline
    from gesture_service.recognizer import GestureRecognizer

    recognizer = GestureRecognizer()
    camera = Camera(args.camera)
    pipeline = GesturePipeline(Config())
    for _ in range(10):  # warm-up: camera exposure, model
        rgb = camera.read_mirrored_rgb()
        recognizer.recognize(rgb, protocol.now_ms())

    read_ms: list[float] = []
    recog_ms: list[float] = []
    logic_ms: list[float] = []
    total_ms: list[float] = []
    events: list[str] = []
    print(f"Show gestures for {args.seconds:.0f} s ...", flush=True)
    wall0 = time.perf_counter()
    cpu0 = time.process_time()
    last = wall0
    while time.perf_counter() - wall0 < args.seconds:
        rgb = camera.read_mirrored_rgb()
        t1 = time.perf_counter()
        hands = recognizer.recognize(rgb, int(t1 * 1000))
        t2 = time.perf_counter()
        for m in pipeline.update(hands, protocol.now_ms()):
            if m["type"] == "gesture":
                events.append(m["gesture"])
            elif m["phase"] != "update":
                events.append(f"zoom {m['phase']}")
        t3 = time.perf_counter()
        read_ms.append((t1 - last) * 1000)  # time between frames
        last = t1
        recog_ms.append((t2 - t1) * 1000)
        logic_ms.append((t3 - t2) * 1000)
        total_ms.append((t3 - t1) * 1000)

    wall = time.perf_counter() - wall0
    cpu = time.process_time() - cpu0
    camera.release()
    recognizer.close()

    cores = os.cpu_count() or 1
    n = len(total_ms)
    print(f"\nframes: {n} in {wall:.1f} s = {n / wall:.1f} FPS")
    for name, v in (
        ("between frames", read_ms),
        ("recognition", recog_ms),
        ("gesture logic", logic_ms),
        ("frame -> message", total_ms),
    ):
        print(
            f"{name:16s} mean {statistics.mean(v):6.1f} ms  p50 {pct(v, 0.5):6.1f}  "
            f"p95 {pct(v, 0.95):6.1f}  max {max(v):6.1f}"
        )
    print(
        f"CPU: {cpu / wall * 100 / cores:.1f} % of the whole CPU ({cores} logical cores), "
        f"{cpu / wall * 100:.0f} % of one core"
    )
    print("events:", ", ".join(events) or "-")


if __name__ == "__main__":
    main()
