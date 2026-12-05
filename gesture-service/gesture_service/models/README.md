# Models

`hand_landmarker.task` — MediaPipe Hand Landmarker (hand detector + 21 landmarks), float16 (ADR 0018).

- Extracted unchanged from the MediaPipe Gesture Recognizer bundle, float16 version 1:
  https://storage.googleapis.com/mediapipe-models/gesture_recognizer/gesture_recognizer/float16/1/gesture_recognizer.task
  (bundle SHA-256 `97952348cf6a6a4915c2ea1496b4b37ebabc50cbbf80571435643c455f2b0482`)
- Size: 7 819 105 bytes
- SHA-256: `1c454b1f487e6a9f46d1e2cda05454c00189735d250e427d3b472e30c843ede1`
- License: Apache 2.0 (Google MediaPipe)

Gestures are classified by our own landmark rules (`gesture_service/rules.py`), not by a model.
