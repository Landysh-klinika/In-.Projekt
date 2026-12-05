"""Low light, preview drawing, camera list, exit on stdin EOF (ADR 0020)."""

import subprocess
import sys
import time
import types

import numpy as np
import pytest
from handpose import OPEN, hand, place

from gesture_service import camera, light
from gesture_service.__main__ import parse_args
from gesture_service.light import FpsMeter, LowLightMonitor, brightness
from gesture_service.preview import draw

# --- low light -------------------------------------------------------------------------------


def run_monitor(m: LowLightMonitor, value: float, fps: float, start: float, seconds: float) -> bool:
    t = start
    while t < start + seconds:
        state = m.update(value, fps, t)
        t += 0.1
    return state


def test_dark_turns_on_after_hold_and_off_with_hysteresis():
    m = LowLightMonitor()
    assert run_monitor(m, 17, 30, 0, 2.5) is False  # not yet: needs 3 s
    assert run_monitor(m, 17, 30, 2.5, 1.0) is True
    assert run_monitor(m, 48, 30, 3.5, 5) is True  # between thresholds: stays on
    assert run_monitor(m, 90, 30, 8.5, 2.5) is True
    assert run_monitor(m, 90, 30, 11.0, 1.0) is False


def test_low_fps_alone_means_low_light():
    m = LowLightMonitor()
    assert run_monitor(m, 90, 7.5, 0, 3.5) is True
    assert run_monitor(m, 90, 13, 3.5, 5) is True  # needs fps > 14 to clear
    assert run_monitor(m, 90, 25, 8.5, 3.5) is False


def test_short_dark_moment_is_ignored():
    m = LowLightMonitor()
    run_monitor(m, 17, 30, 0, 2.0)
    assert run_monitor(m, 90, 30, 2.0, 0.5) is False
    assert run_monitor(m, 17, 30, 2.5, 2.0) is False  # timer restarted


def test_brightness_and_fps_meter():
    assert brightness(np.zeros((480, 640, 3), np.uint8)) == 0
    assert abs(brightness(np.full((480, 640, 3), 100, np.uint8)) - 100) < 1
    meter = FpsMeter()
    fps = 0.0
    for i in range(90):  # 3 s at 30 FPS
        fps = meter.tick(i / 30)
    assert 29 < fps < 31
    assert FpsMeter().tick(0.0) > light.OK_FPS  # no history yet: not "low"


# --- preview -----------------------------------------------------------------------------------


def test_preview_draw_does_not_touch_the_frame():
    rgb = np.zeros((480, 640, 3), np.uint8)
    img = draw(rgb, [hand("right", place(OPEN, 0.5, 0.5, 0.5))], ["30 fps"])
    assert img.shape == rgb.shape
    assert img.any()  # skeleton and text drawn
    assert not rgb.any()  # input frame unchanged


# --- camera list -------------------------------------------------------------------------------


def test_list_cameras_uses_the_capture_backend(monkeypatch):
    calls = []

    def fake_enumerate(backend):
        calls.append(backend)
        cam = types.SimpleNamespace
        return [cam(index=0, name="Cam A"), cam(index=0, name="Cam A"), cam(index=1, name="")]

    monkeypatch.setitem(
        sys.modules,
        "cv2_enumerate_cameras",
        types.SimpleNamespace(enumerate_cameras=fake_enumerate),
    )
    assert camera.list_cameras() == [(0, "Cam A"), (1, "Camera 1")]
    assert calls == [camera.BACKEND]


def test_list_cameras_failure_returns_empty(monkeypatch):
    def broken(_backend):
        raise RuntimeError("no devices api")

    monkeypatch.setitem(
        sys.modules, "cv2_enumerate_cameras", types.SimpleNamespace(enumerate_cameras=broken)
    )
    assert camera.list_cameras() == []


# --- exit with the parent ----------------------------------------------------------------------


def test_exit_on_stdin_eof_flag():
    assert parse_args(["--exit-on-stdin-eof"]).exit_on_stdin_eof
    with pytest.raises(SystemExit):
        parse_args(["--fake", "--exit-on-stdin-eof"])


def test_service_exits_when_stdin_is_closed():
    proc = subprocess.Popen(
        [sys.executable, "-m", "gesture_service", "--port", "0", "--exit-on-stdin-eof"],
        stdin=subprocess.PIPE,
        stdout=subprocess.DEVNULL,
        stderr=subprocess.PIPE,
        text=True,
    )
    try:
        deadline = time.monotonic() + 30
        for line in proc.stderr:
            if "listening on" in line:
                break
            assert time.monotonic() < deadline, "service did not start"
        proc.stdin.close()  # like the app process dying
        assert proc.wait(timeout=15) == 0
    finally:
        if proc.poll() is None:
            proc.kill()
