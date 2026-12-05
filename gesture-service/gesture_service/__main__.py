"""Entry point: ``python -m gesture_service --port 8765``."""

from __future__ import annotations

import argparse
import sys

from gesture_service import DEFAULT_PORT, PROTOCOL_VERSION, __version__


def parse_args(argv: list[str] | None = None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(prog="gesture-service", description=__doc__)
    parser.add_argument(
        "--port", type=int, default=DEFAULT_PORT, help="WebSocket port on 127.0.0.1"
    )
    parser.add_argument("--version", action="version", version=f"%(prog)s {__version__}")
    return parser.parse_args(argv)


def main(argv: list[str] | None = None) -> int:
    args = parse_args(argv)
    # Skeleton only: the WebSocket server and recognition pipeline come in Stage 1.
    print(f"gesture-service {__version__}, protocol v{PROTOCOL_VERSION}, port {args.port}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
