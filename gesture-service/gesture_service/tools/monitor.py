"""Dev tool: connect to the service like the app does and print every message.

    uv run python -m gesture_service.tools.monitor --port 8765

Sends ``config`` (``--preview``), optionally ``list_cameras``, and ``control: start`` after
``hello``; Ctrl+C sends ``control: stop`` and exits.
"""

from __future__ import annotations

import argparse
import asyncio
import json
from datetime import datetime

from websockets.asyncio.client import connect
from websockets.exceptions import ConnectionClosed

from gesture_service import DEFAULT_PORT, protocol


async def monitor(port: int, raw: bool, preview: bool, cameras: bool) -> None:
    async with connect(f"ws://127.0.0.1:{port}") as ws:
        try:
            async for text in ws:
                msg = json.loads(text)
                stamp = datetime.now().strftime("%H:%M:%S.%f")[:-3]
                print(text if raw else f"{stamp} {_pretty(msg)}", flush=True)
                if msg.get("type") == "hello":
                    config = {"type": "config", "timestamp": protocol.now_ms(), "preview": preview}
                    await ws.send(protocol.dumps(config))
                    if cameras:
                        await ws.send(
                            protocol.dumps({"type": "list_cameras", "timestamp": protocol.now_ms()})
                        )
                    await ws.send(
                        protocol.dumps(
                            {"type": "control", "timestamp": protocol.now_ms(), "action": "start"}
                        )
                    )
        finally:
            stop = {"type": "control", "timestamp": protocol.now_ms(), "action": "stop"}
            try:
                await ws.send(protocol.dumps(stop))
            except ConnectionClosed:
                pass
    print(f"connection closed ({ws.close_code})", flush=True)


def _pretty(msg: dict) -> str:
    kind = msg.get("type")
    if kind == "gesture":
        p = msg["position"]
        return (
            f"GESTURE {msg['gesture']:<12} {msg['hand']:<5} conf={msg['confidence']:.2f}"
            f" at ({p['x']:.2f}, {p['y']:.2f})"
        )
    if kind == "status":
        err = msg.get("error")
        text = f"status  camera={msg['camera']} hand={msg['hand_present']}"
        text += f" low_light={msg['low_light']}"
        return text + (f" error={err['code']}: {err['message']}" if err else "")
    if kind == "zoom":
        return f"zoom    {msg['phase']:<6} scale={msg['scale']:.2f}"
    return json.dumps(msg, ensure_ascii=False)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=DEFAULT_PORT)
    parser.add_argument("--raw", action="store_true", help="print raw JSON")
    parser.add_argument("--preview", action="store_true", help="turn on the preview window")
    parser.add_argument("--list-cameras", action="store_true", help="request the camera list")
    args = parser.parse_args()
    try:
        asyncio.run(monitor(args.port, args.raw, args.preview, args.list_cameras))
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
