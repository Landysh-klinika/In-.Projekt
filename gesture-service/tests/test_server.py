"""Server + Service integration over a real localhost WebSocket (no camera)."""

import asyncio
import json
from typing import Any

from websockets.asyncio.client import connect
from websockets.exceptions import ConnectionClosed

from gesture_service import protocol
from gesture_service.protocol import Config
from gesture_service.server import CLOSE_BUSY, GestureServer
from gesture_service.service import Service


class StubBackend:
    def __init__(self) -> None:
        self.running = False
        self.config: Config | None = None

    def begin(self) -> None: ...

    def close(self) -> None: ...

    def apply_config(self, config: Config) -> None:
        self.config = config

    def start(self) -> None:
        self.running = True

    def stop(self) -> None:
        self.running = False

    def status(self) -> dict[str, Any]:
        return protocol.status("on" if self.running else "off", False, timestamp=1)

    def list_cameras(self) -> list[tuple[int, str]]:
        return [(0, "Stub cam")]


async def recv(ws) -> dict:
    return json.loads(await asyncio.wait_for(ws.recv(), timeout=2))


async def wait_for(predicate, timeout: float = 2.0) -> None:
    loop = asyncio.get_running_loop()
    deadline = loop.time() + timeout
    while not predicate():
        assert loop.time() < deadline, "condition not met"
        await asyncio.sleep(0.01)


def make() -> tuple[GestureServer, StubBackend]:
    server = GestureServer(port=0)
    backend = StubBackend()
    service = Service(backend, server.publish)
    server.on_text = service.on_text
    server.on_connect = service.on_connect
    server.on_disconnect = service.on_disconnect
    return server, backend


def test_session_flow():
    async def scenario():
        server, backend = make()
        port = await server.start()
        try:
            async with connect(f"ws://127.0.0.1:{port}") as ws:
                hello = await recv(ws)
                assert hello["type"] == "hello"
                assert hello["protocol_version"] == 2
                assert (await recv(ws))["type"] == "status"

                await ws.send('{"type":"config","hold_ms":300}')
                await ws.send('{"type":"control","action":"start"}')
                await wait_for(lambda: backend.running)
                assert backend.config == Config(hold_ms=300)

                await ws.send('{"type":"list_cameras"}')
                assert (await recv(ws))["cameras"] == [{"index": 0, "name": "Stub cam"}]

                # an invalid message is ignored and the connection stays open
                await ws.send("garbage")
                server.publish(protocol.gesture("heart", "both", 1, 0.5, 0.5, timestamp=7))
                assert (await recv(ws))["gesture"] == "heart"

            await wait_for(lambda: not backend.running)  # disconnect stops recognition
        finally:
            await server.close()

    asyncio.run(scenario())


def test_second_client_is_rejected():
    async def scenario():
        server, _ = make()
        port = await server.start()
        try:
            async with connect(f"ws://127.0.0.1:{port}") as first:
                await recv(first)
                async with connect(f"ws://127.0.0.1:{port}") as second:
                    try:
                        await asyncio.wait_for(second.recv(), timeout=2)
                        raise AssertionError("second client should be closed")
                    except ConnectionClosed as e:
                        assert e.rcvd is not None
                        assert e.rcvd.code == CLOSE_BUSY
                assert server.has_client
        finally:
            await server.close()

    asyncio.run(scenario())


def test_publish_without_client_is_dropped():
    async def scenario():
        server, _ = make()
        await server.start()
        server.publish(protocol.hello())  # must not raise
        await server.close()

    asyncio.run(scenario())
