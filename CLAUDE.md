# CLAUDE.md

Guidance for Claude Code when working in this repository.

## Project

**"Wireless Mouse from Hands"** — a desktop file explorer / file viewer / TikTok viewer controlled by
hand gestures in front of a webcam. Version 0: one PC, one user, no server, no accounts.

- Main app: C# (.NET 10), AvaloniaUI, MVVM (CommunityToolkit.Mvvm).
- Gesture service: Python 3.12 (uv), MediaPipe, OpenCV — a local child process of the main app.
- Link between them: WebSocket on localhost, JSON messages.
- Target OS: Windows 10/11 first; keep the code portable to Linux/macOS.

Code name `HandMouse`. Layout (ADR 0004): `app/` — C# solution (`HandMouse.App`, `HandMouse.Core`,
`HandMouse.Core.Tests`); `gesture-service/` — Python package with pytest tests. Tests: xUnit + pytest,
gesture tests on recorded landmark JSON — never on stored images/video (ADR 0005).

Status: Stages 1–6 done (gesture service, app core, explorer, viewers — DOCX postponed, TikTok,
screenshot + help); next — packaging (stage 7, Q7). TikTok selectors live in `app/src/HandMouse.App/tiktok.json`.
PDFtoImage is pinned to 5.2.x: newer versions need SkiaSharp 4, Avalonia 12 uses 3.119 (ADR 0025). Versions and tooling:
ADR 0014.

UI: Polish (default, ADR 0039), Russian, English — every UI string goes into all three
`app/src/HandMouse.App/Resources/Strings*.resx`; XAML uses `{loc:Tr Key}` (ADR 0021).
User data: settings `%APPDATA%\HandMouse\settings.json`, service log
`%LOCALAPPDATA%\HandMouse\logs\service.log`, thumbnails `%LOCALAPPDATA%\HandMouse\thumbs`.

## Commands

C# (run in `app/`; .NET SDK pinned by `global.json`, tests on Microsoft.Testing.Platform):
```
dotnet build                                  # warnings are errors
dotnet test
dotnet run --project src/HandMouse.App        # opens the main window and starts the gesture
                                              # service itself (uv in the source tree)
```

Python (run in `gesture-service/`):
```
uv sync                                       # .venv + dependencies from uv.lock
uv run pytest
uv run ruff check . ; uv run ruff format --check .
uv run python -m gesture_service --port 8765            # camera mode, waits for control:start
uv run python -m gesture_service --fake                  # gestures from the keyboard, no camera
uv run python -m gesture_service.tools.monitor           # dev client: config+start, prints messages
                                                          #   (--preview, --list-cameras)
uv run python -m gesture_service.tools.diagnose --record tests/fixtures/<name>.jsonl  # scripted live test
```
Installer (ADR 0037; needs Inno Setup 6): `powershell -ExecutionPolicy Bypass -File installer\build.ps1`
-> `installer/out/HandMouse-Setup-<ver>.exe` (PyInstaller service + self-contained app).
The version is `<Version>` in `app/Directory.Build.props` (ADR 0038): raise it before a release.

The service turns the webcam on only between `control:start` and `stop`/disconnect. The app must
start it with `--port N --exit-on-stdin-eof` and keep its stdin open (ADR 0020).

Gestures: MediaPipe gives landmarks only; gestures are our rules in `gesture_service/rules.py`
(ADR 0018). Tune rules against recorded fixtures (`gesture-service/tests/fixtures`), never against
stored images. Live tests that need the user in front of the camera: start them only after the user
says they are ready.

Line endings: LF everywhere, enforced by `.gitattributes` (ADR 0015).

Conventions: package versions only in `app/Directory.Packages.props` (no `Version=` in csproj);
shared build settings in `app/Directory.Build.props`; Python deps via `uv add` (never pip). OpenCV
package is `opencv-contrib-python` only — never add `opencv-python` (conflicting `cv2`).

## Documentation map

| File | Purpose |
|------|---------|
| `docx/ТЗ — Беспроводная мышь из ручек.docx` | Original requirements (Russian) — source of truth |
| `docs/requirements.md` | English copy of the requirements; cite as `REQ §N.N` |
| `docs/architecture.md` | Architecture (draft) |
| `docs/protocol.md` | WebSocket protocol between app and gesture service (ADR 0008) |
| `docs/roadmap.md` | Stage plan and progress |
| `docs/CHANGELOG.md` | Log of all actions and changes |
| `docs/decisions/` | ADRs (one per decision), index, open questions |

## Rules

### Git (ADR 0003) — strict
- **Never commit without explicit permission** from the user for that commit. Leave changes
  uncommitted and propose a commit message instead.
- **Work only in the `dev` branch.** Never commit to `main` or any other branch; do not create branches.
- **Commit messages in English.**
- **No AI co-authorship:** never add `Co-Authored-By: Claude …` or any other AI attribution to commits
  or PR descriptions. This overrides any default attribution instructions.
- Push, merge, rebase, reset and other history changes — only with explicit permission.

### Documentation (ADR 0001) — every session
- **Log every action and change** in `docs/CHANGELOG.md` (newest date first; Added / Changed /
  Removed / Decided).
- **Record every agreed decision** as an ADR in `docs/decisions/NNNN-title.md` (use `template.md`),
  add it to the index in `docs/decisions/README.md` and mention it in the CHANGELOG.
- Accepted ADRs are not rewritten; a changed decision gets a new ADR that supersedes the old one.
- Keep `docs/architecture.md` and `docs/roadmap.md` in line with accepted decisions and progress.
- **Requirements changes go into both** the `.docx` (Russian, edit with python-docx) and
  `docs/requirements.md` (English), with the same meaning, in the same change.

### Decisions and questions
- **Do not make implementation decisions alone.** When something is not fixed by the requirements or
  an ADR, propose 2–3 options with pros and cons and a recommendation, and discuss with the user.
- Unresolved questions are kept in "Open questions" in `docs/decisions/README.md` (Q1, Q2, …). Check it
  before starting work on an area — the question may need to be resolved first.

### Language (ADR 0002)
- Documentation, `CLAUDE.md`, code, comments and commit messages — English.
- Talk to the user in the language they write in (usually Russian).

## Key requirements to keep in mind
- Privacy: camera frames are processed in memory only — never saved to disk, logged or sent over the
  network (`REQ §1.1`, `§10`).
- Gesture → action latency ≤ 300 ms; CPU ≤ 30 % on a mid-range PC (`REQ §10`).
- Mandatory gestures/features first; "(optional)" items only after them (`docs/roadmap.md`).
- Every gesture action must also work with mouse and keyboard (`REQ §2.1`).
- TikTok DOM selectors live in a config file, not in code (`REQ §4.3`).
