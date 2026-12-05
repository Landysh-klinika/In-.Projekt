"""Recognition thread: camera -> MediaPipe -> gesture pipeline -> protocol messages.

Runs in its own thread (ADR 0016); messages go to ``emit``, which must be thread-safe
(``GestureServer.publish``). Also measures brightness / FPS for the low-light warning and draws
the optional preview window (ADR 0011, 0020).
"""

from __future__ import annotations

import logging
import threading
import time
from collections.abc import Callable
from pathlib import Path
from typing import Any

from gesture_service import protocol
from gesture_service.camera import Camera, CameraError, list_cameras
from gesture_service.light import FpsMeter, LowLightMonitor, brightness
from gesture_service.pipeline import GesturePipeline
from gesture_service.preview import PreviewWindow, draw
from gesture_service.protocol import Config
from gesture_service.recognizer import DEFAULT_MODEL, GestureRecognizer, ModelLoadError

log = logging.getLogger(__name__)

Emit = Callable[[dict[str, Any]], None]

CAMERA_RETRY_S = 2.0
BRIGHTNESS_EVERY = 5  # measure brightness every N frames


class CameraWorker:
    def __init__(self, emit: Emit, model_path: Path = DEFAULT_MODEL) -> None:
        self._emit = emit
        self._model_path = model_path
        self._config = Config()
        self._pipeline = GesturePipeline(self._config)
        self._wanted = threading.Event()  # recognition requested by the app
        self._closed = threading.Event()
        self._thread = threading.Thread(target=self._run, name="recognition", daemon=True)
        self._lock = threading.Lock()
        self._status = protocol.status("off", hand_present=False)
        self._fps = FpsMeter()
        self._light = LowLightMonitor()
        self._preview = PreviewWindow()
        self.fps = 0.0

    # --- control (any thread) ------------------------------------------------------------

    def begin(self) -> None:
        self._thread.start()

    def apply_config(self, config: Config) -> None:
        if config.preview and not self._config.preview:
            self._preview.allow_again()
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
        return list_cameras()

    # --- recognition thread --------------------------------------------------------------

    def _set_status(
        self,
        camera: str,
        hand_present: bool,
        low_light: bool = False,
        error_code: str | None = None,
        error_message: str | None = None,
    ) -> None:
        new = protocol.status(camera, hand_present, low_light, error_code, error_message)
        with self._lock:
            changed = {k: v for k, v in new.items() if k != "timestamp"} != {
                k: v for k, v in self._status.items() if k != "timestamp"
            }
            self._status = new
        if changed:
            self._emit(new)
            log.info(
                "status camera=%s hand=%s low_light=%s%s",
                camera,
                hand_present,
                low_light,
                f" error={error_code}" if error_code else "",
            )

    def _stop_camera(self, camera: Camera | None) -> None:
        if camera is not None:
            camera.release()  # REQ §1.4: release the camera when stopped
            log.info("camera released")
        self._preview.hide()
        self._pipeline.reset()
        self._fps.reset()
        self._light.reset()

    def _run(self) -> None:
        try:
            recognizer = GestureRecognizer(self._model_path)
        except ModelLoadError as e:
            log.error("model load failed: %s", e)
            self._set_status("unavailable", False, False, "model_load_failed", str(e))
            return
        camera: Camera | None = None
        next_retry = 0.0
        frames = 0
        mean_brightness = 128.0
        last_seen: tuple[tuple[str, str], ...] = ()  # for the debug log of hand changes
        last_fps_log = time.monotonic()
        try:
            while not self._closed.is_set():
                if not self._wanted.is_set():
                    if camera is not None or self._status["camera"] != "off":
                        self._stop_camera(camera)
                        camera = None
                    self._set_status("off", False)
                    self._wanted.wait(timeout=0.2)
                    continue

                config = self._config
                if self._pipeline.config is not config:
                    self._pipeline.update_config(config)
                if camera is not None and camera.index != config.camera_index:
                    self._stop_camera(camera)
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
                        self._set_status("unavailable", False, False, e.code, str(e))
                        next_retry = time.monotonic() + CAMERA_RETRY_S
                        continue

                try:
                    rgb = camera.read_mirrored_rgb()
                except CameraError as e:
                    log.warning("%s", e)
                    self._stop_camera(camera)
                    camera = None
                    self._set_status("unavailable", False, False, e.code, str(e))
                    next_retry = time.monotonic() + CAMERA_RETRY_S
                    continue

                now_s = time.monotonic()
                now = protocol.now_ms()
                hands = recognizer.recognize(rgb, int(now_s * 1000))

                frames += 1
                self.fps = self._fps.tick(now_s)
                if frames % BRIGHTNESS_EVERY == 1:
                    mean_brightness = brightness(rgb)
                low_light = self._light.update(mean_brightness, self.fps, now_s)
                self._set_status("on", bool(hands), low_light)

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
                    if now_s - last_fps_log >= 5:
                        log.debug("%.1f fps, brightness %.0f", self.fps, mean_brightness)
                        last_fps_log = now_s

                for message in self._pipeline.update(hands, now):
                    self._emit(message)
                    if message["type"] == "gesture":
                        log.info(
                            "gesture %s (%s, %.2f)",
                            message["gesture"],
                            message["hand"],
                            message["confidence"],
                        )
                    elif message["phase"] != "update":
                        log.info("zoom %s scale=%.2f", message["phase"], message["scale"])

                if config.preview:
                    lines = [f"{self.fps:.0f} fps  brightness {mean_brightness:.0f}"]
                    if low_light:
                        lines.append("LOW LIGHT")
                    self._preview.show(draw(rgb, hands, lines))
                else:
                    self._preview.hide()
        except Exception as e:
            log.exception("recognition thread crashed")
            self._set_status("unavailable", False, False, "internal", str(e))
        finally:
            self._stop_camera(camera)
            recognizer.close()
