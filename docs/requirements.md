# Requirements Specification — "Wireless Mouse from Hands"

> **Source of truth:** `docx/ТЗ — Беспроводная мышь из ручек.docx` (Russian original).
> This file is an English Markdown copy of it. Both files are kept in sync: any change to the
> requirements is applied to **both** files and logged in [CHANGELOG.md](CHANGELOG.md).
> Section numbers match the original so they can be referenced as `REQ §N.N`.
>
> Last synced with the original: 2026-12-06.

## General description

The desktop application "Wireless Mouse from Hands" is a file explorer and file viewer controlled by
hand gestures in front of a webcam. The user browses photos, videos and documents, opens and closes
them, takes screenshots and watches short TikTok videos without touching the mouse or keyboard.
Gesture recognition runs locally on the user's computer; the camera image is never sent anywhere.

**Version 0 (current spec):** one computer, one user, no server and no user accounts. Items marked
"(optional)" are implemented after the mandatory functionality.

## User roles

**User** — the only role. Launches the application on their computer, works with local files and
TikTok, changes gesture settings. No registration or authentication in the application.

## Gesture mapping

| # | Gesture | Action | Priority |
|---|---------|--------|----------|
| 1 | Open palm | Pause / resume video and audio playback | Mandatory |
| 2 | Hand swipe left / right | Explorer: move selection to previous / next item; viewer: previous / next file (in a document — page); TikTok: previous / next video | Mandatory |
| 3 | Hand swipe up / down inside the frame, or the index finger pointing up / down (other fingers curled, held ~0.5 s) | Explorer: move selection one row up / down (grid mode) | Mandatory |
| 4 | "Like" (thumbs up) | Open the selected item: enter the folder or open the file | Mandatory |
| 5 | "Dislike" (thumbs down) | One level up: viewer — close the file; explorer — go to the parent folder | Mandatory |
| 6 | Pinching / spreading a finger "frame" | Zoom in / out (images, documents, video) | Mandatory |
| 7 | Finger "heart" | Screenshot | Mandatory |
| 8 | "Crossing oneself" (fingers pressed together) | Show / hide cursor (mouse mode) | Optional |
| 9 | "Fixiki" gesture with the second hand | Left mouse click at the cursor position | Optional |
| 10 | Middle finger | Shut down the computer (with confirmation) | Optional |
| 11 | Showing digits with fingers ("six seven") | Digit input; the 6-7 combination is an easter egg | Optional |
| — | Reserve | Additional gestures based on testing results | — |

## Modules

### 1. Gesture recognition

#### 1.1 Video capture
- The application uses the default webcam; another one can be selected in settings.
- Capture resolution 640×480, processing rate at least 15 frames per second.
- If the camera is unavailable or busy, a message with the reason is shown; mouse and keyboard control
  keeps working.
- Frames are processed in memory only. Video is never saved to disk or sent over the network.

#### 1.2 Recognition
- Recognition is performed by a local Python service (MediaPipe) that starts together with the main
  application and closes with it.
- The service detects up to two hands at once, their landmarks and the gesture type (see "Gesture
  mapping").
- Static gestures (like, palm, heart, etc.) count if held for at least 0.5 s.
- Dynamic gestures (swipe, frame) are detected from the hand trajectory over the last 0.3–0.7 s.
- A gesture counts when recognition confidence is not below the threshold (default 0.7).
- After a gesture fires, a 1 s cooldown applies during which the same gesture does not fire again
  (protection against double triggering).

#### 1.3 Interaction with the main application
- The recognition service and the C# application exchange messages over WebSocket on localhost
  (port is configurable).
- Gesture message format: JSON `{ gesture, hand, confidence, timestamp, position: {x, y} }`.
- For cursor mode the service additionally sends index fingertip coordinates at frame rate.
- On connection loss the application restarts the service (max 3 attempts), then shows an error and
  offers a manual restart.

#### 1.4 Turning recognition on and off
- Recognition is toggled by a UI button and a hotkey.
- When recognition is off, the camera is released.

#### 1.5 Limitations
- The system is designed for one person in the frame. If several people are in the frame, the hand
  closest to the camera is used.
- Recognition quality depends on lighting; in low light the application shows a warning.

### 2. File explorer

#### 2.1 Navigation
- The explorer shows folder contents: subfolders and supported files (see §3).
- Start folder is the user's "Pictures" folder; configurable in settings.
- The selected item is highlighted. On entering a folder, the first item is selected.
- Swipe left / right — selection to previous / next item; swipe up / down — one row up / down
  (in list mode — by 10 items).
- Like on a folder — enter that (child) folder; like on a file — open the file.
- Dislike — go to the parent folder. The selection lands on the folder we just left, so a repeated
  like returns into it.
- Navigation root is the start folder. Dislike does not go above it; other folders and drives are
  reached via settings or with the mouse.
- Quick jump to an item by number — by entering digits with gestures (§7, optional).
- The path to the current folder is shown above the list.
- Duplicate control with mouse and keyboard (arrows, Enter, Backspace).

#### 2.2 Display
- Modes: thumbnail grid and list.
- Thumbnails are generated for images, video (first frame) and PDF (first page). Thumbnails are cached.
- Sorting: by name, modification date, type, size.
- Type filter: all, documents, images, video, audio.

#### 2.3 Workflow
1. **Launch.** The user starts the application. The recognition service starts, the camera turns on,
   a recognition indicator appears in the corner of the screen.
2. **Choosing a file.** The user moves the selection with swipes; to enter a nested folder, selects it
   and shows a like; to return to the parent — a dislike.
3. **Opening.** "Like" — the file opens in the built-in viewer of the corresponding type.
4. **Viewing.** Swipes switch files in the same folder, "frame" — zoom, palm — pause (video).
5. **Closing.** "Dislike" — the viewer closes, the selection stays on the last opened file.

**Edge cases:**
- Empty folder — message "No supported files".
- No access to folder — error message, selection stays in place.
- File is corrupted or cannot be opened — error message, return to the explorer.
- Dislike in the start folder — nothing happens, the indicator briefly shows "This is the root folder".
- Selection on the first / last item and a swipe further — selection stays (no wrap-around).
- The folder we left was deleted or renamed — selection goes to the first item of the parent folder.

### 3. File viewing

#### 3.1 Supported formats
- Documents: PDF, DOCX.
- Images: JPEG, PNG.
- Video: MP4.
- Audio: MP3, WAV (optional).

#### 3.2 Documents
- Page-by-page viewing. Swipe — next / previous page.
- Zoom with the "frame" gesture (50 % to 400 %).
- DOCX is read-only; editing is not provided.

#### 3.3 Images
- The image is fitted to the window. Zoom with "frame", panning a zoomed image — by moving the hand.
- Swipe — next / previous image in the folder.

#### 3.4 Video and audio
- Palm — pause / resume.
- Swipe — next / previous file in the folder.
- Progress bar, current time and duration are shown.
- Volume: slider and mute button, keys Up / Down and M; the volume is remembered in the settings.

### 4. TikTok viewing (main feature)

#### 4.1 Built-in viewing
- A separate section of the application that opens the TikTok feed in an embedded browser (WebView).
- The user logs in to TikTok themselves in the embedded browser. The application does not store the
  login and password; the session is kept by the browser.
- Without login, the general feed is available.
- The section is opened with a secret two-hand "T" gesture (one hand held horizontally with the palm
  turned to the camera, the fingertips of the other hand pointing up into its middle from below) or a
  secret button in the application window; the gesture is not shown in the gesture help.

#### 4.2 Gesture control
- Swipe — next / previous video.
- Palm — pause / resume.
- Like — like the video.
- Dislike — leave the TikTok section back to the explorer.

#### 4.3 Limitations
- The section works only with an internet connection; without network a message is shown.
- If TikTok changes its page markup, gesture control may stop working — element selectors are kept in
  a configuration file so they can be updated without rebuilding.

### 5. System actions

#### 5.1 Screenshot
- The "heart" gesture takes a screenshot of the whole screen.
- The file is saved as PNG to "Pictures/Screenshots" with date and time in the name.
- After the capture a notification with a thumbnail is shown.

#### 5.2 Computer shutdown (optional)
- The "middle finger" gesture opens a confirmation window with a 10 s countdown.
- Repeating the gesture or the button — shut down immediately; dislike or the "Cancel" button — cancel.
- The feature is off by default and is enabled in settings.

### 6. Mouse mode (optional)
- The "crossing oneself" gesture turns the cursor on and off.
- The system cursor follows the index finger; movement is smoothed so the cursor does not jitter.
- The "Fixiki" gesture with the second hand — left click at the current cursor position.
- Cursor sensitivity is set in settings.

### 7. Digit input and easter egg (optional)
- The number of fingers shown (on one or two hands) inputs a digit from 0 to 10.
- Used to jump to a document page and to select a file by number.
- Easter egg: showing 6 and then 7 plays a "six seven" animation on screen.

### 8. Interface and feedback
- Recognition indicator in the corner of the screen: camera on / off, hand in frame / not.
- The last recognized gesture is briefly shown on screen (icon and name).
- Camera preview window with a hand skeleton — enabled in settings (for debugging and learning).
- Help screen with the list of gestures, opened from the menu.
- Light and dark themes.
- Interface languages: Polish, Russian, English; the language is chosen in settings and changes
  without a restart. Default — Polish.

### 9. Settings
- Camera selection.
- Recognition confidence threshold and gesture hold time.
- Enabling / disabling individual gestures, including optional ones.
- Start folder and screenshots folder.
- Settings are stored in a local JSON file in the user's folder.

### 10. Non-functional requirements
- Latency from gesture to action — no more than 300 ms.
- CPU load during recognition — no more than 30 % on a mid-range PC.
- Target OS for version 0 — Windows 10/11. The architecture must not prevent running on Linux and macOS.
- Installation — a single installer; the Python service ships pre-built (the user does not need to
  install Python).
- Privacy: the camera image is never saved and never leaves the computer.

### 11. Stack

Recommended stack:

| Component | Technology |
|-----------|------------|
| Main application language | C# (.NET 10) |
| UI framework | AvaloniaUI (cross-platform) |
| UI architecture | MVVM (CommunityToolkit.Mvvm) |
| PDF viewing | PDFium (PDFtoImage 5.2.1 — the same SkiaSharp line as Avalonia 12; ADR 0025) |
| DOCX viewing | Conversion DOCX → HTML (DocumentFormat.OpenXml) → PDF (printed via WebView2) → viewed with PDFium (ADR 0010) |
| Video and audio | LibVLCSharp |
| Embedded browser (TikTok) | Microsoft Edge WebView2 (Windows) behind an abstraction; Linux/macOS implementations later (ADR 0009) |
| Gesture recognition | Python 3.12 (dependencies managed with uv), MediaPipe Hands / Gesture Recognizer, OpenCV (ADR 0014) |
| C# ↔ Python link | WebSocket on localhost, JSON |
| Python service build | PyInstaller |
| Mouse emulation | OS system APIs (SendInput on Windows) |
| Settings storage | Local JSON file |
