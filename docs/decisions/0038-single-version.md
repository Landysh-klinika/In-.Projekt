# 0038. One project version in Directory.Build.props, used by the installer

- **Status:** Accepted
- **Date:** 2026-12-07
- **Related:** 0037 (installer), REQ §10

## Context

The installer version (`0.1.0`) was written by hand in `installer/HandMouse.iss`, and the app had no
version at all. Every rebuild produced `HandMouse-Setup-0.1.0.exe`, so neither the file name nor
"Apps and features" showed which build was installed.

## Options considered

- One version in `app/Directory.Build.props`, raised by hand before a release; `build.ps1` passes it
  to Inno Setup.
- The same plus the git commit (`0.1.0+8225aab`): every build differs without manual work, but the
  version string is less tidy.

## Decision

Agreed with the project owner: **one version in `app/Directory.Build.props`** (`<Version>`), raised
by hand before a release.

- It sets the version of all app assemblies (`HandMouse.exe` file properties). The .NET SDK adds
  the git commit to the product version (`0.1.0+8225aab...`); the owner chose to keep it, it shows
  which commit a build came from. The setup name and "Apps and features" show plain `0.1.0`.
- `installer/build.ps1` reads it and calls `ISCC /DAppVersion=<version>`; `HandMouse.iss` no longer
  has its own version and stops with an error when built without `build.ps1`.
- The Python package version (`gesture-service/pyproject.toml`) is not used for releases; app and
  service compatibility is checked by the protocol version (`PROTOCOL_VERSION`).

## Consequences

- To release a new version: change `<Version>` and run `installer\build.ps1`; the new setup installs
  over the old one (same AppId, ADR 0037).
- Forgetting to raise the version gives a new build with the old number.
