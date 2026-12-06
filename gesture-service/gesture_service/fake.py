"""Fake recognition backend: gestures are typed on the keyboard (``--fake``, ADR 0005).

Lets the app be developed and debugged without a camera. Works like the real backend:
events are sent only while recognition is started by the app (``control: start``).
"""

from __future__ import annotations

import logging
import sys
import threading
import time
from collections.abc import Callable
from typing import Any

from gesture_service import protocol
from gesture_service.protocol import Config

log = logging.getLogger(__name__)

Emit = Callable[[dict[str, Any]], None]

# Key -> gesture name. Arrow keys are reported as "up", "down", "left", "right".
KEY_GESTURES: dict[str, str] = {
    "left": "swipe_left",
    "right": "swipe_right",
    "up": "swipe_up",
    "down": "swipe_down",
    "enter": "thumbs_up",
    "backspace": "thumbs_down",
    "space": "open_palm",
    "h": "heart",
    "t": "t_pose",
}
ZOOM_KEYS: dict[str, float] = {"+": 1.5, "=": 1.5, "-": 0.67}
QUIT_KEYS = frozenset({"q", "esc"})

# Line-mode words (non-Windows terminals): "left", "like", "zoom+", ...
WORD_ALIASES: dict[str, str] = {
    "like": "enter",
    "dislike": "backspace",
    "palm": "space",
    "heart": "h",
    "tpose": "t",
    "zoom+": "+",
    "zoom-": "-",
    "quit": "q",
}

HELP = (
    "Fake gestures: arrows = swipes, Enter = like, Backspace = dislike, Space = open palm, "
    "H = heart, T = secret T pose, +/- = zoom in/out, Q/Esc = quit"
)


def messages_for_key(
    key: str, config: Config, timestamp: int | None = None
) -> list[dict[str, Any]]:
    """Protocol messages produced by one key press (empty if the key does nothing)."""
    ts = protocol.now_ms() if timestamp is None else timestamp
    name = KEY_GESTURES.get(key)
    if name is not None:
        if name not in config.enabled_gestures:
            return []
        return [protocol.gesture(name, "right", 1.0, 0.5, 0.5, timestamp=ts)]
    target = ZOOM_KEYS.get(key)
    if target is not None and config.zoom_enabled:
        steps = (1.0, 1.0 + (target - 1.0) / 2, target)
        return [
            protocol.zoom("start", steps[0], 0.5, 0.5, timestamp=ts),
            protocol.zoom("update", steps[1], 0.5, 0.5, timestamp=ts + 33),
            protocol.zoom("update", steps[2], 0.5, 0.5, timestamp=ts + 66),
            protocol.zoom("end", steps[2], 0.5, 0.5, timestamp=ts + 99),
        ]
    return []


def _read_key_windows() -> str:
    import msvcrt

    ch = msvcrt.getwch()
    if ch in ("\x00", "\xe0"):
        return {"H": "up", "P": "down", "K": "left", "M": "right"}.get(msvcrt.getwch(), "")
    return {"\r": "enter", "\x08": "backspace", " ": "space", "\x1b": "esc"}.get(ch, ch.lower())


def _read_key_line() -> str:
    line = sys.stdin.readline()
    if not line:
        return "q"
    word = line.strip().lower()
    return WORD_ALIASES.get(word, word)


class FakeBackend:
    """Keyboard-driven stand-in for ``CameraWorker``."""

    def __init__(self, emit: Emit, on_quit: Callable[[], None]) -> None:
        self._emit = emit
        self._on_quit = on_quit
        self._config = Config()
        self._running = False
        self._thread = threading.Thread(target=self._loop, name="fake-keys", daemon=True)

    def begin(self) -> None:
        print(HELP, file=sys.stderr)
        self._thread.start()

    def apply_config(self, config: Config) -> None:
        self._config = config

    def start(self) -> None:
        self._running = True
        self._emit(self.status())

    def stop(self) -> None:
        self._running = False
        self._emit(self.status())

    def close(self) -> None:
        self._running = False

    def status(self) -> dict[str, Any]:
        return protocol.status("on" if self._running else "off", hand_present=self._running)

    def list_cameras(self) -> list[tuple[int, str]]:
        return [(0, "Fake camera")]

    def _loop(self) -> None:
        read = (
            _read_key_windows if sys.platform == "win32" and sys.stdin.isatty() else _read_key_line
        )
        while True:
            key = read()
            if key in QUIT_KEYS:
                self._on_quit()
                return
            if key in ("?", "help"):
                print(HELP, file=sys.stderr)
                continue
            messages = messages_for_key(key, self._config)
            if not messages:
                continue
            if not self._running:
                print("(recognition is stopped - waiting for control:start)", file=sys.stderr)
                continue
            for i, msg in enumerate(messages):
                if i:
                    time.sleep(0.033)
                self._emit(msg)
            log.info("fake: %s", ", ".join(m.get("gesture") or m["type"] for m in messages))
