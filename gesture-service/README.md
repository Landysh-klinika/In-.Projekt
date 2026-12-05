# gesture-service

Python service that recognizes hand gestures from the webcam and sends them to the HandMouse app over
WebSocket. See `../docs/architecture.md` and `../docs/protocol.md`.

```
uv sync                                  # create .venv and install dependencies
uv run python -m gesture_service --port 8765
uv run pytest                            # tests
uv run ruff check . && uv run ruff format --check .
```
