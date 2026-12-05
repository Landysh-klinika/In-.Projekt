# 0004. Repository layout and naming

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** Q1, 0005, REQ §11

## Context

The project has two components in different languages with different toolchains: a C# Avalonia
application (`dotnet`, `.sln`) and a Python gesture service (`pyproject.toml`, PyInstaller). A layout
and a code name were needed before creating the project skeleton.

## Options considered

1. **By component** — top-level `app/` and `gesture-service/`, each self-contained with its own
   sources and tests. Each toolchain lives in its own root; easy to build and test separately.
2. **By file type** — `src/` and `tests/` at the root with C# and Python mixed. Classic for .NET, but
   mixes toolchains in the same folders.
3. **Two repositories** — protocol and versions must be synced by hand; awkward for a single installer.

Names: `HandMouse`, `WirelessHandMouse`, `GestureExplorer`.

## Decision

Agreed with the project owner: option 1, code name **HandMouse**.

```
app/
  HandMouse.sln
  src/
    HandMouse.App/          Avalonia UI (views, view models, platform glue)
    HandMouse.Core/         UI-independent logic: gesture dispatch, explorer model, settings, IPC client
  tests/
    HandMouse.Core.Tests/   xUnit
gesture-service/
  pyproject.toml
  gesture_service/          Python package
  tests/                    pytest
docs/
docx/
```

## Consequences

- Logic that can be tested without UI goes into `HandMouse.Core`; `HandMouse.App` stays thin.
- Root namespace `HandMouse`, executable `HandMouse.exe`.
- Additional projects (e.g. platform-specific mouse emulation) are added under `app/src/` when needed.
