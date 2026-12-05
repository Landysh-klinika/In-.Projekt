"""Contract tests against the shared examples in docs/protocol-examples (ADR 0005)."""

import json
from pathlib import Path

import pytest

from gesture_service import protocol
from gesture_service.protocol import Config, Control, ListCameras, parse_incoming

EXAMPLES = Path(__file__).resolve().parents[2] / "docs" / "protocol-examples"


def load(name: str) -> dict:
    return json.loads((EXAMPLES / f"{name}.json").read_text(encoding="utf-8"))


def test_examples_exist():
    names = {p.stem for p in EXAMPLES.glob("*.json")}
    assert names == {
        "hello",
        "gesture",
        "zoom",
        "cursor",
        "status",
        "cameras",
        "config",
        "control",
        "list_cameras",
    }


def test_hello_matches_builder():
    ex = load("hello")
    assert protocol.hello(ex["timestamp"]) == ex


def test_gesture_matches_builder():
    ex = load("gesture")
    p = ex["position"]
    built = protocol.gesture(
        ex["gesture"], ex["hand"], ex["confidence"], p["x"], p["y"], timestamp=ex["timestamp"]
    )
    assert built == ex


def test_zoom_matches_builder():
    ex = load("zoom")
    c = ex["center"]
    assert protocol.zoom(ex["phase"], ex["scale"], c["x"], c["y"], ex["timestamp"]) == ex


def test_cursor_matches_builder():
    ex = load("cursor")
    assert protocol.cursor(ex["x"], ex["y"], ex["hand"], ex["timestamp"]) == ex


def test_status_matches_builder():
    ex = load("status")
    e = ex["error"]
    built = protocol.status(
        ex["camera"], ex["hand_present"], ex["low_light"], e["code"], e["message"], ex["timestamp"]
    )
    assert built == ex


def test_cameras_matches_builder():
    ex = load("cameras")
    items = [(c["index"], c["name"]) for c in ex["cameras"]]
    assert protocol.cameras(items, ex["timestamp"]) == ex


@pytest.mark.parametrize(
    ("name", "kind"),
    [("config", Config), ("control", Control), ("list_cameras", ListCameras)],
)
def test_app_messages_parse(name, kind):
    raw = (EXAMPLES / f"{name}.json").read_text(encoding="utf-8")
    assert isinstance(parse_incoming(raw), kind)


def test_config_example_equals_defaults():
    assert parse_incoming(json.dumps(load("config"))) == Config()
