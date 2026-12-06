# 0024. File explorer: window layout, thumbnails cache, viewer placeholder

- **Status:** Accepted
- **Date:** 2026-12-06
- **Related:** 0021, 0022, 0023, REQ §2, §3

## Context

Stage 3 (file explorer, `REQ §2`) needed decisions on the main window layout now that pages appear
(explorer, later TikTok), the thumbnail cache (`REQ §2.2`: "thumbnails are cached"), what "like" on a
file does before the viewers of stage 4 exist, and whether view / sort / filter are remembered.

## Options considered

- Layout: explorer on the whole window with a toolbar and a status bar / a side navigation rail with
  sections.
- Thumbnail cache: on disk with a size limit / in memory only.
- Like on a file before stage 4: a viewer placeholder / the OS default app / nothing.
- View, sort, filter: remembered in settings (one for all folders) / per folder / not remembered.

## Decision

Agreed with the project owner:

- **Explorer on the whole window** (maximized at start): a toolbar (path from the root, grid / list,
  sort, filter) and a status bar at the bottom (recognition toggle, service, camera, hand, low light,
  last gesture, settings). The stage-2 status page is replaced by the status bar and the overlay. The
  owner's note for TikTok: when TikTok starts, a part of the screen will be given to it — see open
  question Q13.
- **Thumbnails on disk with a limit**: `%LOCALAPPDATA%\HandMouse\thumbs`, key = SHA-256 of path +
  modification time + size, JPEG 256 px wide (quality 85), trimmed at start-up to 400 MB when over
  500 MB (oldest first). Stage 3 makes thumbnails for images; video (first frame) and PDF (first
  page) come with the viewers' libraries in stage 4 — until then a file-type icon is shown, also for
  broken images.
- **Viewer placeholder**: like on a file opens a simple viewer page — images are shown whole, other
  types show "comes in the next version"; swipes / arrows go to the previous / next file of the
  folder, dislike / Backspace / Esc closes it and the explorer selects the last shown file
  (`REQ §2.3`). Replaced by real viewers in stage 4.
- **View, sort and filter are remembered** in `settings.json` (`explorerView`, `explorerSort`,
  `explorerFilter`), one for all folders; defaults: grid, by name, all.

Implementation (defaults chosen during implementation, reported to the owner):
- `HandMouse.Core/Explorer`: `ExplorerModel` (navigation and the edge cases of `REQ §2.3`, tested on
  an in-memory file system), `IFileSystem` / `PhysicalFileSystem` (hidden and system items skipped,
  supported formats only), `ViewerPlaylist`.
- Folders are listed first; sorting by date and size is newest / biggest first.
- Grid up / down moves by one row (columns computed from the window width); from a row above a
  shorter last row "down" goes to the last item, like Windows Explorer. List up / down moves by 10.
- Pages (`PageViewModel`: explorer, viewer) get gestures and keys from the shell; keys are taken at
  window level (tunnel) except while a combo box or text box is used. Mouse: double-click opens.
- "This is the root folder" / "No access to the folder" appear as a short toast in the window and
  on the overlay indicator.

## Consequences

- Stage 4 replaces the placeholder with real viewers and adds video / PDF thumbnails.
- Grid uses a non-virtualized wrap panel: fine for hundreds of files; very large folders may need
  virtualization later.
- EXIF orientation of photos is not applied yet.
