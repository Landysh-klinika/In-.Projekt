# Gesture service protocol

> **Status: baseline (ADR 0008), protocol_version 3** (v2: one-hand heart, ADR 0019; v3: secret two-hand `t_pose`, ADR 0030). Implemented by the Python service and by
> `HandMouse.Core`. Any change here must bump `protocol_version`, update both sides and their contract
> tests, and be logged in [CHANGELOG.md](CHANGELOG.md).

## Transport and lifecycle

- WebSocket, text frames, one JSON object per frame, UTF-8.
- The **service is the server**, bound to `127.0.0.1` only. The app starts the service process with
  `--port <n>` (setting, default 8765) and connects as a client, retrying while the service starts.
- Only one client at a time; a second connection is closed with code **4001** ("another client is
  connected").
- On connect the service sends `hello` and the current `status`; the app checks `protocol_version`
  and sends `config`. Recognition is **stopped** until the app sends `control: start`.
- Invalid app messages are logged and ignored; the connection stays open.
- When the app disconnects, recognition stops and the camera is released.
- If the connection drops, the app restarts the service (max 3 attempts), then shows an error with a
  manual restart button (`REQ §1.3`).
- The service exits when the app process exits (`REQ §1.2`): the app starts it with
  `--exit-on-stdin-eof` and keeps its stdin pipe open; when the app ends for any reason, the pipe
  closes and the service stops (ADR 0020).

## Common fields

| Field | Type | Notes |
|-------|------|-------|
| `type` | string | Message type, see below |
| `timestamp` | integer | Unix time in milliseconds, sender's clock |

Coordinates are normalized to `0..1` in the camera frame, **mirrored** so that `x` grows to the user's
right (as in a mirror), `y` grows downwards.

`hand` is `"left"` or `"right"` — the user's actual hand.

## Service → app

### `hello`
```json
{ "type": "hello", "timestamp": 1764950400000, "protocol_version": 3, "service_version": "0.1.0" }
```

### `gesture` — a fired discrete gesture
Sent only after threshold, hold time, cooldown and the enabled list are applied (ADR 0007).
A static gesture fires once per hold; to repeat it, the user releases and shows it again (ADR 0016).
Open palm (pause) needs a 2 s hold of a still palm (the hold starts again when the palm moves more
than 0.1 of the frame) and does not fire within 2 s after a swipe or any sharp movement of a hand
already in the frame (ADR 0019, 0032).
```json
{ "type": "gesture", "timestamp": 1764950400123, "gesture": "thumbs_up", "hand": "right",
  "confidence": 0.92, "position": { "x": 0.51, "y": 0.42 } }
```
`heart` is a one-hand finger heart (ADR 0019), so `hand` is that hand. Two-hand gestures use
`"both"`, `position` is then the midpoint of the two hands (`t_pose`).

Gesture names:

| Name | REQ gesture | Priority |
|------|-------------|----------|
| `open_palm` | #1 Open palm | Mandatory |
| `swipe_left`, `swipe_right` | #2 Swipe | Mandatory |
| `swipe_up`, `swipe_down` | #3 Swipe | Mandatory |
| `thumbs_up` | #4 Like | Mandatory |
| `thumbs_down` | #5 Dislike | Mandatory |
| `heart` | #7 Heart | Mandatory |
| `cross` | #8 Crossing oneself | Optional |
| `fixiki_click` | #9 Fixiki | Optional |
| `middle_finger` | #10 Middle finger | Optional |
| `digit` (+ `"value": 0..10`) | #11 Digits | Optional |
| `t_pose` | — (secret "T" of two hands: opens TikTok, Q14 / ADR 0030; not in the help, not a settings toggle — the app always enables it) | Secret |

Swipe direction is from the user's point of view: `swipe_right` = hand moves to the user's right.
After a swipe, the opposite direction does not fire for 1 s and any swipe for 0.5 s (ADR 0019, 0034).
`swipe_up` / `swipe_down` are also sent for the index finger pointing up / down, held like a static
gesture - once per hold (ADR 0034).

### `zoom` — continuous "frame" gesture (#6)
```json
{ "type": "zoom", "timestamp": 1764950400200, "phase": "start", "scale": 1.0, "center": { "x": 0.5, "y": 0.45 } }
{ "type": "zoom", "timestamp": 1764950400266, "phase": "update", "scale": 1.35, "center": { "x": 0.52, "y": 0.44 } }
{ "type": "zoom", "timestamp": 1764950401100, "phase": "end", "scale": 1.6, "center": { "x": 0.52, "y": 0.44 } }
```
- `scale` is relative to the frame size at `start` (> 1 spread / zoom in, < 1 pinch / zoom out).
- `update` is sent at frame rate while the frame is held. The app multiplies the zoom level at `start`
  by `scale` and clamps it (documents: 50–400 %, `REQ §3.2`).
- The cooldown does not apply between `update`s; it applies to starting a new zoom session.
- Moving `center` between messages **pans** the zoomed content (ADR 0012); the app converts the
  change of `center` into a view offset.

### `cursor` — fingertip stream (mouse mode, optional, `REQ §6`)
```json
{ "type": "cursor", "timestamp": 1764950400300, "x": 0.63, "y": 0.28, "hand": "right" }
```
Sent at frame rate only while mouse mode is on (`config.cursor_stream`). Smoothing is applied in the app.

### `status`
Sent on connect and whenever a value changes.
```json
{ "type": "status", "timestamp": 1764950400000, "camera": "on", "hand_present": true,
  "low_light": false, "error": null }
```
- `camera`: `"on"` | `"off"` | `"unavailable"`.
- `low_light`: on after 3 s of mean brightness < 40/255 or < 12 FPS, off after 3 s of brightness
  > 55 and > 14 FPS (ADR 0020).
- `error`: `null` or `{ "code": "camera_busy", "message": "..." }`. Codes: `camera_busy`,
  `camera_not_found`, `model_load_failed`, `internal`.

### `cameras` — reply to `list_cameras` (ADR 0013)
```json
{ "type": "cameras", "timestamp": 1764950400030,
  "cameras": [ { "index": 0, "name": "Integrated Camera" }, { "index": 1, "name": "USB Webcam" } ] }
```
`index` is what `config.camera_index` expects.

## App → service

### `config`
Sent after `hello` and whenever settings change. Applied without restarting the service.
```json
{ "type": "config", "timestamp": 1764950400010, "camera_index": 0, "confidence_threshold": 0.7,
  "hold_ms": 500, "cooldown_ms": 1000, "enabled_gestures": ["open_palm", "swipe_left", "..."],
  "zoom_enabled": true, "cursor_stream": false, "preview": false }
```

### `control`
```json
{ "type": "control", "timestamp": 1764950400020, "action": "stop" }
```
- `start` — open the camera and recognize; `stop` — stop recognizing and **release the camera**
  (`REQ §1.4`).

### `list_cameras` (ADR 0013)
```json
{ "type": "list_cameras", "timestamp": 1764950400025 }
```
The service replies with `cameras`.

## Notes
- `cameras` lists the cameras of the capture backend (DirectShow on Windows) via
  `cv2-enumerate-cameras`; an empty list means enumeration failed (ADR 0020).
- `config.preview = true` makes the service open its own OpenCV window with the frame and the hand
  skeleton; frames never leave the service process (ADR 0011).
