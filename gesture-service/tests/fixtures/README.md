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
| `session2_dynamic.jsonl` | 2026-12-06, project owner, laptop webcam, normal light, ~15 FPS: open-hand swipes left / right / up / down (3 each, hand returned between them), one-hand finger heart x2, two-hand L-frame spread and squeeze, natural movements. Recorded with `--scenario dynamic` (hand labels already real). Known weak spots: swipes right / up mostly missed, squeeze zoom starts late (wide frame partly outside the camera view), one false zoom in natural movements. |
| `session3_tune.jsonl` | 2026-12-06, project owner, laptop webcam, ~15:45 (December dusk, dim light), **~8 FPS** (camera slowed down): finger heart x4 the owner's way (index finger often bent), like x3, dislike x3, swipes left / right / up / down x5 each, natural movements. Recorded with `--scenario tune` (ADR 0028). The hand is lost during most right / up / down swipes (motion blur), so only the left swipes are usable. |
| `session4_vertical.jsonl` | 2026-12-06 ~16:10, project owner, laptop webcam, room light on, still **~7.5 FPS** (the camera's auto exposure; brightness ~60): swipes up / down x5 each, zoom in x2 and out x2, natural movements. Recorded with `--scenario vertical` (ADR 0028). In most up swipes the hand is not seen while moving (it is visible at rest, disappears, comes back). |
| `session5_t.jsonl` | 2026-12-06, project owner, laptop webcam, lamp on, **~30 FPS**: two-hand "T" x3 (the third with the hands swapped), two open palms side by side, L-frame, natural movements with touching / clapping / rubbing hands. Recorded with `--scenario t` (ADR 0030). |
