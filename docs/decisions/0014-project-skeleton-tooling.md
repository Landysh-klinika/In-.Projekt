# 0014. Project skeleton tooling and versions

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** 0004, 0005, REQ §11

## Context

Creating the project skeleton (ADR 0004) required choosing concrete versions and tools. Findings at
the time: .NET SDK 10.0.301 and 11.0.100 installed; Avalonia 12.2.1 latest stable (template default
12.0.1); MediaPipe 1.3.0 ships universal `py3-none` wheels, so it no longer pins a Python version;
Python 3.12 installed; `uv` installed.

## Options considered

- Python: 3.12 / 3.11 (as in REQ §11) / 3.13.
- Python dependencies: uv (`pyproject.toml` + `uv.lock`) / pip + venv + requirements.txt.
- Avalonia: 12.2.1 / 11.x.
- Scope: skeleton only / skeleton + end-to-end WebSocket connection.

## Decision

Agreed with the project owner:
- **Python 3.12**, dependencies with **uv** (`gesture-service/pyproject.toml`, `uv.lock`,
  `.python-version`). REQ §11 updated in both the `.docx` and `requirements.md`.
- **Avalonia 12.2.1**, **.NET 10** (LTS, as in REQ §11), SDK pinned in `app/global.json`
  (10.0.301, `rollForward: latestFeature`).
- **Skeleton only**; the end-to-end connection is the first task of the next stages.

Technical choices made while creating the skeleton (conventional defaults, reported to the owner):
- The solution file is `app/HandMouse.slnx` (new XML solution format, default in .NET 10 SDK) instead
  of `HandMouse.sln` named in ADR 0004.
- Shared MSBuild settings in `app/Directory.Build.props` (net10.0, nullable, implicit usings,
  **warnings as errors**); package versions managed centrally in `app/Directory.Packages.props`.
- Tests use **xunit.v3** on **Microsoft.Testing.Platform** (enabled in `global.json`), because the
  .NET 10 SDK no longer runs xunit.v3 through VSTest; the template's xunit 2 / VSTest packages were removed.
- Executable name `HandMouse.exe` (`AssemblyName`).
- OpenCV dependency is `opencv-contrib-python` — the same package MediaPipe depends on; adding
  `opencv-python` as well installs two conflicting `cv2` modules.
- Python lint/format: **ruff** (line length 100); tests: pytest. Root `.editorconfig` for both languages.

## Consequences

- Build/test commands are documented in `CLAUDE.md`.
- Removing an OpenCV package with uv can break the shared `cv2` files: fix with
  `uv sync --reinstall-package opencv-contrib-python`.
