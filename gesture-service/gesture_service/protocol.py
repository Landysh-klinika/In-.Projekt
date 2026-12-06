"""Messages of the app <-> service protocol (docs/protocol.md, ADR 0008).

Builders return plain dicts ready for ``json.dumps``; parsers validate incoming app messages.
"""

from __future__ import annotations

import json
import time
from dataclasses import dataclass, field, fields, replace
from typing import Any

from gesture_service import PROTOCOL_VERSION, __version__

# Gesture names (docs/protocol.md, "Gesture names").
MANDATORY_GESTURES: tuple[str, ...] = (
    "open_palm",
    "swipe_left",
    "swipe_right",
    "swipe_up",
    "swipe_down",
    "thumbs_up",
    "thumbs_down",
    "heart",
)
OPTIONAL_GESTURES: tuple[str, ...] = ("cross", "fixiki_click", "middle_finger", "digit")
# not in the requirements' gesture table: the secret two-hand "T" that opens TikTok (Q14, ADR 0030)
SECRET_GESTURES: tuple[str, ...] = ("t_pose",)
ALL_GESTURES: frozenset[str] = frozenset(MANDATORY_GESTURES + OPTIONAL_GESTURES + SECRET_GESTURES)

HANDS = frozenset({"left", "right", "both"})
CAMERA_STATES = frozenset({"on", "off", "unavailable"})
ERROR_CODES = frozenset({"camera_busy", "camera_not_found", "model_load_failed", "internal"})
CONTROL_ACTIONS = frozenset({"start", "stop"})


class ProtocolError(ValueError):
    """An incoming message is malformed or not part of the protocol."""


def now_ms() -> int:
    """Unix time in milliseconds (the protocol's ``timestamp``)."""
    return time.time_ns() // 1_000_000


# --- Service -> app -------------------------------------------------------------------------


def hello(timestamp: int | None = None) -> dict[str, Any]:
    return {
        "type": "hello",
        "timestamp": _ts(timestamp),
        "protocol_version": PROTOCOL_VERSION,
        "service_version": __version__,
    }


def gesture(
    name: str,
    hand: str,
    confidence: float,
    x: float,
    y: float,
    timestamp: int | None = None,
    value: int | None = None,
) -> dict[str, Any]:
    if name not in ALL_GESTURES:
        raise ValueError(f"unknown gesture: {name}")
    if hand not in HANDS:
        raise ValueError(f"unknown hand: {hand}")
    msg: dict[str, Any] = {
        "type": "gesture",
        "timestamp": _ts(timestamp),
        "gesture": name,
        "hand": hand,
        "confidence": round(float(confidence), 3),
        "position": {"x": round(float(x), 4), "y": round(float(y), 4)},
    }
    if name == "digit":
        if value is None or not 0 <= value <= 10:
            raise ValueError("digit gesture needs value 0..10")
        msg["value"] = value
    return msg


def zoom(
    phase: str, scale: float, x: float, y: float, timestamp: int | None = None
) -> dict[str, Any]:
    if phase not in ("start", "update", "end"):
        raise ValueError(f"unknown zoom phase: {phase}")
    return {
        "type": "zoom",
        "timestamp": _ts(timestamp),
        "phase": phase,
        "scale": round(float(scale), 4),
        "center": {"x": round(float(x), 4), "y": round(float(y), 4)},
    }


def cursor(x: float, y: float, hand: str, timestamp: int | None = None) -> dict[str, Any]:
    return {
        "type": "cursor",
        "timestamp": _ts(timestamp),
        "x": round(float(x), 4),
        "y": round(float(y), 4),
        "hand": hand,
    }


def status(
    camera: str,
    hand_present: bool,
    low_light: bool = False,
    error_code: str | None = None,
    error_message: str | None = None,
    timestamp: int | None = None,
) -> dict[str, Any]:
    if camera not in CAMERA_STATES:
        raise ValueError(f"unknown camera state: {camera}")
    error = None
    if error_code is not None:
        if error_code not in ERROR_CODES:
            raise ValueError(f"unknown error code: {error_code}")
        error = {"code": error_code, "message": error_message or ""}
    return {
        "type": "status",
        "timestamp": _ts(timestamp),
        "camera": camera,
        "hand_present": bool(hand_present),
        "low_light": bool(low_light),
        "error": error,
    }


def cameras(items: list[tuple[int, str]], timestamp: int | None = None) -> dict[str, Any]:
    return {
        "type": "cameras",
        "timestamp": _ts(timestamp),
        "cameras": [{"index": i, "name": n} for i, n in items],
    }


# --- App -> service -------------------------------------------------------------------------


@dataclass(frozen=True)
class Config:
    """Recognition settings sent by the app (``config`` message, ADR 0007)."""

    camera_index: int = 0
    confidence_threshold: float = 0.7
    hold_ms: int = 500
    cooldown_ms: int = 1000
    enabled_gestures: frozenset[str] = field(
        default_factory=lambda: frozenset(MANDATORY_GESTURES + SECRET_GESTURES)
    )
    zoom_enabled: bool = True
    cursor_stream: bool = False
    preview: bool = False


@dataclass(frozen=True)
class Control:
    action: str


@dataclass(frozen=True)
class ListCameras:
    pass


IncomingMessage = Config | Control | ListCameras


def parse_incoming(raw: str | bytes, current: Config | None = None) -> IncomingMessage:
    """Parse one app -> service message.

    A ``config`` message may omit fields; omitted fields keep their values from ``current``
    (or the defaults).
    """
    try:
        data = json.loads(raw)
    except (json.JSONDecodeError, UnicodeDecodeError) as e:
        raise ProtocolError(f"invalid JSON: {e}") from e
    if not isinstance(data, dict):
        raise ProtocolError("message must be a JSON object")
    kind = data.get("type")
    if kind == "config":
        return _parse_config(data, current or Config())
    if kind == "control":
        action = data.get("action")
        if action not in CONTROL_ACTIONS:
            raise ProtocolError(f"unknown control action: {action!r}")
        return Control(action)
    if kind == "list_cameras":
        return ListCameras()
    raise ProtocolError(f"unknown message type: {kind!r}")


def _parse_config(data: dict[str, Any], base: Config) -> Config:
    known = {f.name for f in fields(Config)}
    changes: dict[str, Any] = {}
    for key, value in data.items():
        if key in ("type", "timestamp") or key not in known:
            continue  # unknown fields are ignored for forward compatibility
        changes[key] = value
    try:
        if "camera_index" in changes:
            changes["camera_index"] = _int(changes["camera_index"], 0, 63)
        if "confidence_threshold" in changes:
            changes["confidence_threshold"] = _float(changes["confidence_threshold"], 0.0, 1.0)
        if "hold_ms" in changes:
            changes["hold_ms"] = _int(changes["hold_ms"], 0, 10_000)
        if "cooldown_ms" in changes:
            changes["cooldown_ms"] = _int(changes["cooldown_ms"], 0, 60_000)
        if "enabled_gestures" in changes:
            names = changes["enabled_gestures"]
            if not isinstance(names, list) or not all(isinstance(n, str) for n in names):
                raise ProtocolError("enabled_gestures must be a list of strings")
            unknown = set(names) - ALL_GESTURES
            if unknown:
                raise ProtocolError(f"unknown gestures: {sorted(unknown)}")
            changes["enabled_gestures"] = frozenset(names)
        for flag in ("zoom_enabled", "cursor_stream", "preview"):
            if flag in changes and not isinstance(changes[flag], bool):
                raise ProtocolError(f"{flag} must be a boolean")
    except (TypeError, ValueError) as e:
        if isinstance(e, ProtocolError):
            raise
        raise ProtocolError(str(e)) from e
    return replace(base, **changes)


def _int(value: Any, lo: int, hi: int) -> int:
    if isinstance(value, bool) or not isinstance(value, int) or not lo <= value <= hi:
        raise ProtocolError(f"expected integer {lo}..{hi}, got {value!r}")
    return value


def _float(value: Any, lo: float, hi: float) -> float:
    if isinstance(value, bool) or not isinstance(value, int | float) or not lo <= value <= hi:
        raise ProtocolError(f"expected number {lo}..{hi}, got {value!r}")
    return float(value)


def _ts(timestamp: int | None) -> int:
    return now_ms() if timestamp is None else timestamp


def dumps(message: dict[str, Any]) -> str:
    return json.dumps(message, ensure_ascii=False, separators=(",", ":"))
