from gesture_service.fake import messages_for_key
from gesture_service.protocol import Config


def test_arrow_is_swipe():
    (msg,) = messages_for_key("left", Config(), timestamp=1)
    assert msg["gesture"] == "swipe_left"
    assert msg["hand"] == "right"


def test_heart_uses_both_hands():
    (msg,) = messages_for_key("h", Config(), timestamp=1)
    assert msg["gesture"] == "heart"
    assert msg["hand"] == "both"


def test_zoom_key_produces_session():
    msgs = messages_for_key("+", Config(), timestamp=1)
    assert [m["phase"] for m in msgs] == ["start", "update", "update", "end"]
    assert msgs[0]["scale"] == 1.0
    assert msgs[-1]["scale"] == 1.5


def test_disabled_gesture_and_zoom_are_silent():
    cfg = Config(enabled_gestures=frozenset(), zoom_enabled=False)
    assert messages_for_key("enter", cfg) == []
    assert messages_for_key("+", cfg) == []


def test_unknown_key_is_silent():
    assert messages_for_key("x", Config()) == []
