# 0025. Viewers: PDFtoImage for PDF, LibVLC frames for video, DOCX postponed

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0010, 0012, 0024, REQ §3, §11

## Context

Stage 4: built-in viewers (`REQ §3`). Checking the libraries suggested by `REQ §11` showed:
- **Docnet.Core** (PDF) was last released in September 2023 with an old PDFium.
- **PDFtoImage** is maintained (MIT, PDFium), but 5.3+ needs SkiaSharp 4 while Avalonia 12.2.1 uses
  SkiaSharp 3.119 — mixing them risks breaking Avalonia. **PDFtoImage 5.2.1** uses SkiaSharp 3.119.2
  and PDFium 147.
- **LibVLCSharp.Avalonia** (ready video view) is built for Avalonia 11; a native video window also
  cannot be drawn over or zoomed by Avalonia.
- DOCX per ADR 0010 is printed to PDF with WebView2, which arrives only in stage 5 (TikTok).

## Options considered

- PDF: PDFtoImage 5.2.1 / Docnet.Core as in the requirements / own P/Invoke wrapper over PDFium.
- Video: LibVLC decoding into memory and drawing frames with Avalonia / LibVLCSharp.Avalonia.
- DOCX: in stage 5 with WebView2 / now with a hidden WebView2 / not for now.
- Scope: images + PDF first / the whole stage at once.

## Decision

Agreed with the project owner:

- **PDF: PDFtoImage 5.2.1**, pinned (comment in `Directory.Packages.props`); `REQ §11` updated in
  both the `.docx` and `requirements.md`.
- **Video and audio: LibVLCSharp 3.10.2 + VideoLAN.LibVLC.Windows 3.0.24**; video frames are decoded
  by LibVLC into memory ("RV32", at most 1920 px wide) and drawn by Avalonia (`VideoFrameSink`), so
  zoom and overlays work and there is no dependency on an Avalonia-11 control.
- **DOCX: not for now** (owner's decision). DOCX opens a placeholder "not supported yet". ADR 0010
  stays the plan if DOCX is taken up again.
- **The whole stage at once.**

Behaviour (`REQ §3`) and defaults chosen during implementation (reported to the owner):
- One `ZoomPanState` (Core, tested) for all zoomable content: frame gesture zooms relative to the
  gesture start and moving the frame pans (ADR 0012); mouse wheel zooms, drag pans, keys `+` / `-` /
  `0`. Ranges: images 1–8× (fit = 1), PDF 50–400 % (`REQ §3.2`), video 1–4×.
- Images: fitted to the window; images wider than 4096 px are decoded down to 4096.
- PDF: page by page; swipe left / right (arrows, PageUp / PageDown) turns pages, and at the first /
  last page goes to the previous / next file; swipe up / down (arrows) scrolls a zoomed page. Pages are
  rendered in the background 1400 px wide and again sharper (up to 5600 px) after zooming in.
- Video / audio: open palm (Space, button) pauses / resumes, progress bar (click to seek), current
  time and duration; swipes go to the previous / next file. Audio shows the audio icon.
- A file that fails to open (broken PDF / image, missing libvlc) → "The file could not be opened",
  back to the explorer with the file selected (`REQ §2.3`).
- Thumbnails: PDF first page (PDFium), video first frame (LibVLC, one video at a time, 5 s timeout),
  in the same disk cache (ADR 0024).

## Consequences

- Installer size grows by the native libvlc (~100 MB) and PDFium.
- PDFtoImage cannot be updated past 5.2.x until Avalonia moves to SkiaSharp 4.
- Video drawn by Avalonia costs more CPU than a native video window; to be measured in stage 7 (`REQ §10`).
- Linux / macOS need their own libvlc packages later.
