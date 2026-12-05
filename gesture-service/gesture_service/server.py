"""WebSocket server: one app client on 127.0.0.1 (docs/protocol.md, ADR 0008)."""

from __future__ import annotations

import asyncio
import logging
from collections.abc import Callable
from typing import Any

from websockets.asyncio.server import Server, ServerConnection, serve
from websockets.exceptions import ConnectionClosed

from gesture_service import protocol

log = logging.getLogger(__name__)

CLOSE_BUSY = 4001
"""Close code sent to a second client while one app is already connected."""


class GestureServer:
    """Serves exactly one client at a time.

    ``publish`` is thread-safe: recognition threads call it to send messages to the client.
    Messages published while no client is connected are dropped.
    """

    def __init__(
        self,
        host: str = "127.0.0.1",
        port: int = 0,
        on_text: Callable[[str], None] | None = None,
        on_connect: Callable[[], None] | None = None,
        on_disconnect: Callable[[], None] | None = None,
    ) -> None:
        self.host = host
        self.port = port
        self.on_text = on_text or (lambda _raw: None)
        self.on_connect = on_connect or (lambda: None)
        self.on_disconnect = on_disconnect or (lambda: None)
        self._loop: asyncio.AbstractEventLoop | None = None
        self._server: Server | None = None
        self._client: ServerConnection | None = None
        self._queue: asyncio.Queue[str] | None = None

    @property
    def has_client(self) -> bool:
        return self._client is not None

    async def start(self) -> int:
        """Start listening; returns the bound port (useful with ``port=0``)."""
        self._loop = asyncio.get_running_loop()
        self._server = await serve(self._handle, self.host, self.port)
        self.port = self._server.sockets[0].getsockname()[1]
        log.info("listening on ws://%s:%d", self.host, self.port)
        return self.port

    async def close(self) -> None:
        if self._server is not None:
            self._server.close()
            await self._server.wait_closed()
            self._server = None

    def publish(self, message: dict[str, Any]) -> None:
        """Send a message to the connected client. Safe to call from any thread."""
        loop = self._loop
        if loop is None or loop.is_closed():
            return
        text = protocol.dumps(message)
        try:
            loop.call_soon_threadsafe(self._enqueue, text)
        except RuntimeError:  # loop is shutting down
            pass

    def _enqueue(self, text: str) -> None:
        if self._queue is not None:
            self._queue.put_nowait(text)

    async def _handle(self, conn: ServerConnection) -> None:
        if self._client is not None:
            log.warning("rejecting second client %s", conn.remote_address)
            await conn.close(CLOSE_BUSY, "another client is connected")
            return
        self._client = conn
        self._queue = asyncio.Queue()
        sender = asyncio.create_task(self._send_loop(conn, self._queue))
        log.info("client connected %s", conn.remote_address)
        try:
            self.publish(protocol.hello())
            self._safe(self.on_connect)
            async for raw in conn:
                self._safe(self.on_text, raw if isinstance(raw, str) else raw.decode("utf-8"))
        except ConnectionClosed:
            pass
        finally:
            sender.cancel()
            self._client = None
            self._queue = None
            log.info("client disconnected")
            self._safe(self.on_disconnect)

    @staticmethod
    async def _send_loop(conn: ServerConnection, queue: asyncio.Queue[str]) -> None:
        try:
            while True:
                await conn.send(await queue.get())
        except ConnectionClosed:
            pass

    @staticmethod
    def _safe(callback: Callable[..., None], *args: Any) -> None:
        try:
            callback(*args)
        except protocol.ProtocolError as e:
            log.warning("ignored invalid message: %s", e)
        except Exception:
            log.exception("callback failed")
