"""Glue between the WebSocket server and a recognition backend (camera or fake)."""

from __future__ import annotations

import logging
from typing import Any, Protocol

from gesture_service import protocol
from gesture_service.protocol import Config, Control, ListCameras

log = logging.getLogger(__name__)


class Backend(Protocol):
    def begin(self) -> None: ...
    def apply_config(self, config: Config) -> None: ...
    def start(self) -> None: ...
    def stop(self) -> None: ...
    def close(self) -> None: ...
    def status(self) -> dict[str, Any]: ...
    def list_cameras(self) -> list[tuple[int, str]]: ...


class Service:
    """Handles app messages and connection events.

    - On connect the server sends ``hello``; the service follows with the current ``status``.
    - ``config`` is applied to the backend without restarting (ADR 0007).
    - ``control`` starts / stops recognition; stop releases the camera (REQ §1.4).
    - When the app disconnects, recognition stops so the camera is released.
    """

    def __init__(self, backend: Backend, publish: Any) -> None:
        self.backend = backend
        self.publish = publish
        self.config = Config()

    def on_connect(self) -> None:
        self.publish(self.backend.status())

    def on_disconnect(self) -> None:
        self.backend.stop()

    def on_text(self, raw: str) -> None:
        msg = protocol.parse_incoming(raw, self.config)
        if isinstance(msg, Config):
            self.config = msg
            self.backend.apply_config(msg)
            log.info("config applied: %s", msg)
        elif isinstance(msg, Control):
            log.info("control: %s", msg.action)
            if msg.action == "start":
                self.backend.start()
            else:
                self.backend.stop()
        elif isinstance(msg, ListCameras):
            self.publish(protocol.cameras(self.backend.list_cameras()))
