from gesture_service import DEFAULT_PORT, PROTOCOL_VERSION
from gesture_service.__main__ import parse_args


def test_protocol_version_matches_protocol_document():
    assert PROTOCOL_VERSION == 1


def test_defaults():
    args = parse_args([])
    assert args.port == DEFAULT_PORT == 8765
    assert not args.fake
    assert not args.autostart
    assert args.model is None


def test_flags():
    args = parse_args(["--port", "9000", "--fake", "--autostart"])
    assert (args.port, args.fake, args.autostart) == (9000, True, True)
