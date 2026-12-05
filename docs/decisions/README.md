# Decisions

Every decision made on the project is recorded here as an ADR (Architecture Decision Record):
one file per decision, `NNNN-short-title.md`, using [template.md](template.md).

Rules:
- A decision is recorded **after** it is agreed with the project owner. Before that it lives in
  "Open questions" below, with the options under discussion.
- ADRs are not rewritten after acceptance. If a decision changes, write a new ADR and mark the old one
  `Superseded by NNNN`.
- Every new ADR is also mentioned in [../CHANGELOG.md](../CHANGELOG.md).

## Index

| # | Title | Status | Date |
|---|-------|--------|------|
| [0001](0001-documentation-structure.md) | Documentation structure | Accepted | 2026-12-05 |
| [0002](0002-language-policy.md) | Language policy | Accepted | 2026-12-05 |
| [0003](0003-git-workflow.md) | Git workflow | Accepted | 2026-12-05 |

## Open questions

Questions to discuss before the corresponding work starts. When one is resolved, it moves to an ADR
and is removed from this list.

| ID | Question | Options on the table | Needed before |
|----|----------|----------------------|---------------|
| Q1 | Repository layout | (a) `src/App` + `src/GestureService` + `tests/` (proposed in architecture.md); (b) two top-level folders `app/` and `gesture-service/`; (c) separate repositories | First code |
| Q2 | DOCX rendering (`REQ §11`) | (a) LibreOffice headless → PDF → PDFium (exact layout, but large dependency in installer); (b) simplified render via DocumentFormat.OpenXml (light, loses layout fidelity); (c) other converter library | Document viewer |
| Q3 | Gesture classification method | (a) MediaPipe Gesture Recognizer built-ins (thumb up/down, open palm…) + rule-based for heart/frame/swipe; (b) fully rule-based on landmarks; (c) custom-trained classifier on landmarks | Gesture service |
| Q4 | WebView for TikTok (`REQ §4`) | (a) CefGlue-based WebView for Avalonia (cross-platform, heavy); (b) native WebView2 on Windows behind an abstraction; (c) Avalonia's own WebView component (check license) | TikTok section |
| Q5 | IPC protocol details | Message types, gesture names, coordinate system, control/status messages, port handshake — see architecture.md §4 | Gesture service + app integration |
| Q6 | Where hold time / cooldown are enforced | (a) Python service only; (b) C# app only; (c) service detects, app debounces | Gesture service |
| Q7 | Installer tooling (`REQ §10`) | (a) Inno Setup; (b) WiX; (c) Velopack (installer + updates) | Release |
| Q8 | Testing approach | Unit tests for C# logic (xUnit/NUnit) and Python classifiers (pytest); recorded landmark sequences as fixtures for gestures | First code |
