from gesture_service import DEFAULT_PORT, PROTOCOL_VERSION
from gesture_service.__main__ import main, parse_args


def test_protocol_version_matches_protocol_document():
    assert PROTOCOL_VERSION == 1


def test_default_port():
    assert parse_args([]).port == DEFAULT_PORT == 8765


def test_port_argument():
    assert parse_args(["--port", "9000"]).port == 9000


def test_main_runs(capsys):
    assert main(["--port", "9001"]) == 0
    assert "port 9001" in capsys.readouterr().out
