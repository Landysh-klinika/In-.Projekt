"""Webcam capture (REQ §1.1). Frames stay in memory only - never written or sent anywhere."""

from __future__ import annotations

import logging
import sys

import cv2
import numpy as np

log = logging.getLogger(__name__)

WIDTH, HEIGHT = 640, 480

# DirectShow on Windows (ADR 0017); the camera list uses the same backend,
# so indexes match (ADR 0013).
BACKEND = {
    "win32": cv2.CAP_DSHOW,
    "linux": cv2.CAP_V4L2,
    "darwin": cv2.CAP_AVFOUNDATION,
}.get(sys.platform, cv2.CAP_ANY)


class CameraError(RuntimeError):
    def __init__(self, code: str, message: str) -> None:
        super().__init__(message)
        self.code = code  # protocol error code: camera_not_found | camera_busy


class Camera:
    def __init__(self, index: int) -> None:
        self.index = index
        self._cap = cv2.VideoCapture(index, BACKEND)
        if not self._cap.isOpened():
            self._cap.release()
            raise CameraError("camera_not_found", f"camera {index} cannot be opened")
        self._cap.set(cv2.CAP_PROP_FRAME_WIDTH, WIDTH)
        self._cap.set(cv2.CAP_PROP_FRAME_HEIGHT, HEIGHT)
        ok, _ = self._cap.read()
        if not ok:
            self._cap.release()
            raise CameraError("camera_busy", f"camera {index} is opened but gives no frames")

    def read_mirrored_rgb(self) -> np.ndarray:
        """Next frame, flipped horizontally (as in a mirror) and converted to RGB."""
        ok, frame = self._cap.read()
        if not ok or frame is None:
            raise CameraError("camera_busy", f"camera {self.index} stopped giving frames")
        return cv2.cvtColor(cv2.flip(frame, 1), cv2.COLOR_BGR2RGB)

    def release(self) -> None:
        self._cap.release()


def list_cameras() -> list[tuple[int, str]]:
    """(index, name) of the cameras, with indexes as ``Camera(index)`` expects (ADR 0013, 0020)."""
    try:
        from cv2_enumerate_cameras import enumerate_cameras

        cams = enumerate_cameras(BACKEND)
    except Exception:  # missing native support etc.: the app falls back to the saved index
        log.exception("camera enumeration failed")
        return []
    seen: set[int] = set()
    out: list[tuple[int, str]] = []
    for cam in cams:
        if cam.index not in seen:
            seen.add(cam.index)
            out.append((cam.index, cam.name or f"Camera {cam.index}"))
    return out
