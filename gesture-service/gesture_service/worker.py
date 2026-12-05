"""Recognition thread: camera -> MediaPipe -> gesture filter -> protocol messages.

Runs in its own thread (ADR 0016); messages go to ``emit``, which must be thread-safe
(``GestureServer.publish``).
"""

from __future__ import annotations

import logging
import threading
import time
from collections.abc import Callable
from pathlib import Path
from typing import Any

from gesture_service import protocol
from gesture_service.camera import Camera, CameraError
from gesture_service.gesture_filter import Candidate, GestureFilter
from gesture_service.protocol import Config
from gesture_service.recognizer import (
    DEFAULT_MODEL,
    GestureRecognizer,
    HandObservation,
    ModelLoadError,
)

log = logging.getLogger(__name__)

Emit = Callable[[dict[str, Any]], None]

CAMERA_RETRY_S = 2.0


def static_candidates(hands: list[HandObservation]) -> list[Candidate]:
    """Built-in (static) gestures of the frame as filter candidates."""
    out: list[Candidate] = []
    for h in hands:
        if h.gesture is not None:
            x, y = h.center
            out.append(Candidate(h.gesture, h.hand, h.gesture_score, x, y))
    return out


class CameraWorker:
    def __init__(self, emit: Emit, model_path: Path = DEFAULT_MODEL) -> None:
        self._emit = emit
        self._model_path = model_path
        self._config = Config()
        self._filter = GestureFilter(self._config)
        self._wanted = threading.Event()  # recognition requested by the app
        self._closed = threading.Event()
        self._thread = threading.Thread(target=self._run, name="recognition", daemon=True)
        self._lock = threading.Lock()
        self._status = protocol.status("off", hand_present=False)
        self.fps = 0.0

    # --- control (any thread) ------------------------------------------------------------

    def begin(self) -> None:
        self._thread.start()

    def apply_config(self, config: Config) -> None:
        self._config = config

    def start(self) -> None:
        self._wanted.set()

    def stop(self) -> None:
        self._wanted.clear()

    def close(self) -> None:
        self._wanted.clear()
        self._closed.set()
        self._thread.join(timeout=3)

    def status(self) -> dict[str, Any]:
        with self._lock:
            return dict(self._status, timestamp=protocol.now_ms())

    def list_cameras(self) -> list[tuple[int, str]]:
        return []  # Stage 1 step 4 (ADR 0013)

    # --- recognition thread --------------------------------------------------------------

    def _set_status(
        self,
        camera: str,
        hand_present: bool,
        error_code: str | None = None,
        error_message: str | None = None,
    ) -> None:
        new = protocol.status(camera, hand_present, False, error_code, error_message)
        with self._lock:
            changed = {k: v for k, v in new.items() if k != "timestamp"} != {
                k: v for k, v in self._status.items() if k != "timestamp"
            }
            self._status = new
        if changed:
            self._emit(new)

    def _run(self) -> None:
        try:
            recognizer = GestureRecognizer(self._model_path)
        except ModelLoadError as e:
            log.error("model load failed: %s", e)
            self._set_status("unavailable", False, "model_load_failed", str(e))
            return
        camera: Camera | None = None
        next_retry = 0.0
        frames, fps_since = 0, time.monotonic()
        last_seen: tuple[tuple[str, str], ...] = ()  # for the debug log of hand changes
        try:
            while not self._closed.is_set():
                if not self._wanted.is_set():
                    if camera is not None:
                        camera.release()  # REQ §1.4: release the camera when stopped
                        camera = None
                        log.info("camera released")
                    self._filter.reset()
                    self._set_status("off", False)
                    self._wanted.wait(timeout=0.2)
                    continue

                config = self._config
                if self._filter.config is not config:
                    self._filter.update_config(config)
                if camera is not None and camera.index != config.camera_index:
                    camera.release()
                    camera = None

                if camera is None:
                    if time.monotonic() < next_retry:
                        time.sleep(0.1)
                        continue
                    try:
                        camera = Camera(config.camera_index)
                        log.info("camera %d opened", config.camera_index)
                        self._set_status("on", False)
                    except CameraError as e:
                        log.warning("%s", e)
                        self._set_status("unavailable", False, e.code, str(e))
                        next_retry = time.monotonic() + CAMERA_RETRY_S
                        continue

                try:
                    rgb = camera.read_mirrored_rgb()
                except CameraError as e:
                    log.warning("%s", e)
                    camera.release()
                    camera = None
                    self._set_status("unavailable", False, e.code, str(e))
                    next_retry = time.monotonic() + CAMERA_RETRY_S
                    continue

                now = protocol.now_ms()
                hands = recognizer.recognize(rgb, int(time.monotonic() * 1000))
                self._set_status("on", bool(hands))
                if log.isEnabledFor(logging.DEBUG):
                    seen = tuple(sorted((h.hand, h.gesture or "-") for h in hands))
                    if seen != last_seen:
                        last_seen = seen
                        log.debug(
                            "hands: %s",
                            ", ".join(
                                f"{h.hand} {h.gesture or '-'} {h.gesture_score:.2f} "
                                f"size={h.size:.2f}"
                                for h in hands
                            )
                            or "none",
                        )
                for fired in self._filter.update(static_candidates(hands), now):
                    self._emit(
                        protocol.gesture(
                            fired.gesture,
                            fired.hand,
                            fired.confidence,
                            fired.x,
                            fired.y,
                            timestamp=fired.timestamp_ms,
                        )
                    )
                    log.info("gesture %s (%s, %.2f)", fired.gesture, fired.hand, fired.confidence)

                frames += 1
                elapsed = time.monotonic() - fps_since
                if elapsed >= 5.0:
                    self.fps = frames / elapsed
                    log.debug("%.1f fps", self.fps)
                    frames, fps_since = 0, time.monotonic()
        except Exception as e:
            log.exception("recognition thread crashed")
            self._set_status("unavailable", False, "internal", str(e))
        finally:
            if camera is not None:
                camera.release()
            recognizer.close()
