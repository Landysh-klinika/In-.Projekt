import json

import pytest

from gesture_service import protocol
from gesture_service.protocol import Config, Control, ListCameras, ProtocolError, parse_incoming


def test_gesture_message_shape():
    msg = protocol.gesture("thumbs_up", "right", 0.923456, 0.5, 0.25, timestamp=1)
    assert msg == {
        "type": "gesture",
        "timestamp": 1,
        "gesture": "thumbs_up",
        "hand": "right",
        "confidence": 0.923,
        "position": {"x": 0.5, "y": 0.25},
    }


def test_gesture_rejects_unknown_names():
    with pytest.raises(ValueError):
        protocol.gesture("wave", "right", 1, 0, 0)
    with pytest.raises(ValueError):
        protocol.gesture("thumbs_up", "middle", 1, 0, 0)


def test_digit_needs_value():
    assert protocol.gesture("digit", "right", 1, 0, 0, value=7)["value"] == 7
    with pytest.raises(ValueError):
        protocol.gesture("digit", "right", 1, 0, 0)


def test_status_with_error():
    msg = protocol.status("unavailable", False, error_code="camera_busy", error_message="x")
    assert msg["error"] == {"code": "camera_busy", "message": "x"}
    assert protocol.status("on", True)["error"] is None


def test_parse_control_and_list_cameras():
    assert parse_incoming('{"type":"control","action":"start"}') == Control("start")
    assert parse_incoming('{"type":"list_cameras"}') == ListCameras()


def test_partial_config_keeps_current_values():
    current = Config(hold_ms=700)
    cfg = parse_incoming('{"type":"config","confidence_threshold":0.8}', current)
    assert cfg == Config(hold_ms=700, confidence_threshold=0.8)


def test_config_ignores_unknown_fields():
    assert parse_incoming('{"type":"config","future_field":1}') == Config()


@pytest.mark.parametrize(
    "raw",
    [
        "not json",
        "[]",
        '{"type":"nope"}',
        '{"type":"control","action":"pause"}',
        '{"type":"config","confidence_threshold":1.5}',
        '{"type":"config","hold_ms":"500"}',
        '{"type":"config","hold_ms":true}',
        '{"type":"config","enabled_gestures":["wave"]}',
        '{"type":"config","preview":1}',
    ],
)
def test_invalid_messages(raw):
    with pytest.raises(ProtocolError):
        parse_incoming(raw)


def test_dumps_is_compact_json():
    assert json.loads(protocol.dumps(protocol.hello(5)))["protocol_version"] == 3
