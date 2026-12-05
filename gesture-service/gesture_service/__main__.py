"""Entry point: ``python -m gesture_service --port 8765 [--fake] [--autostart]``."""

from __future__ import annotations

import argparse
import asyncio
import logging
import signal
import sys
import threading
from pathlib import Path

from gesture_service import DEFAULT_PORT, PROTOCOL_VERSION, __version__


def parse_args(argv: list[str] | None = None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        prog="gesture-service", description="HandMouse gesture recognition service"
    )
    parser.add_argument(
        "--port", type=int, default=DEFAULT_PORT, help="WebSocket port on 127.0.0.1"
    )
    parser.add_argument(
        "--fake", action="store_true", help="type gestures on the keyboard instead of a camera"
    )
    parser.add_argument(
        "--autostart",
        action="store_true",
        help="start recognition when a client connects, without waiting for control:start",
    )
    parser.add_argument(
        "--exit-on-stdin-eof",
        action="store_true",
        help="exit when stdin is closed - the app keeps it open, so the service ends with the app "
        "even if the app crashes (ADR 0020)",
    )
    parser.add_argument("--model", type=Path, default=None, help="path to hand_landmarker.task")
    parser.add_argument(
        "--log-level", default="INFO", choices=["DEBUG", "INFO", "WARNING", "ERROR"]
    )
    parser.add_argument("--version", action="version", version=f"%(prog)s {__version__}")
    args = parser.parse_args(argv)
    if args.fake and args.exit_on_stdin_eof:
        parser.error(
            "--fake reads the keyboard from stdin and cannot be used with --exit-on-stdin-eof"
        )
    return args


def watch_stdin(on_eof) -> None:
    """Call ``on_eof`` when stdin reaches end of file (the parent closed it or exited)."""

    def loop() -> None:
        try:
            while sys.stdin.buffer.read(1024):
                pass
        except (OSError, ValueError):
            pass
        logging.getLogger(__name__).info("stdin closed - exiting")
        on_eof()

    threading.Thread(target=loop, name="stdin-watch", daemon=True).start()


async def run(args: argparse.Namespace) -> None:
    from gesture_service.server import GestureServer
    from gesture_service.service import Service

    loop = asyncio.get_running_loop()
    stop = asyncio.Event()

    def request_stop() -> None:
        loop.call_soon_threadsafe(stop.set)

    server = GestureServer(port=args.port)
    if args.fake:
        from gesture_service.fake import FakeBackend

        backend = FakeBackend(server.publish, on_quit=request_stop)
    else:
        from gesture_service.recognizer import DEFAULT_MODEL
        from gesture_service.worker import CameraWorker

        backend = CameraWorker(server.publish, args.model or DEFAULT_MODEL)

    service = Service(backend, server.publish)
    server.on_text = service.on_text
    server.on_disconnect = service.on_disconnect

    def on_connect() -> None:
        service.on_connect()
        if args.autostart:
            backend.start()

    server.on_connect = on_connect

    for sig in (signal.SIGINT, signal.SIGTERM):
        try:
            loop.add_signal_handler(sig, request_stop)
        except NotImplementedError:  # Windows: Ctrl+C raises KeyboardInterrupt instead
            pass

    await server.start()
    backend.begin()
    if args.exit_on_stdin_eof:
        watch_stdin(request_stop)
    logging.getLogger(__name__).info(
        "gesture-service %s, protocol v%d, %s mode",
        __version__,
        PROTOCOL_VERSION,
        "fake" if args.fake else "camera",
    )
    try:
        await stop.wait()
    finally:
        backend.close()
        await server.close()


def main(argv: list[str] | None = None) -> int:
    args = parse_args(argv)
    logging.basicConfig(
        level=args.log_level,
        format="%(asctime)s %(levelname)s %(name)s: %(message)s",
        stream=sys.stderr,
    )
    try:
        asyncio.run(run(args))
    except KeyboardInterrupt:
        pass
    return 0


if __name__ == "__main__":
    sys.exit(main())
