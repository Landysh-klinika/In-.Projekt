# Gesture fixtures

Recorded hand landmark sequences (JSON lines) used to test gesture rules (ADR 0005, 0018).
Only coordinates are stored here — never images or video (REQ §1.1, §10).

Record a new session with the scripted live test:

```
uv run python -m gesture_service.tools.diagnose --record tests/fixtures/<name>.jsonl
```

Line format: `{"t": ms, "phase": str, "expected": gesture | null, "hands": [{"hand": "left" | "right",
"landmarks": [[x, y, z] x 21]}]}` — coordinates normalized 0..1 in the mirrored frame.

| File | Content |
|------|---------|
| `session1_static.jsonl` | 2026-12-05, project owner, laptop webcam, normal light: open palm, like, dislike with the right then the left hand (6 s each), hand down between. The other (resting) hand is partly visible at the bottom left during the right-hand phases. Hand labels corrected to the real hand (ADR 0018). |
