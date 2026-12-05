# Changelog

Log of all actions and changes on the project, newest first. Every working session adds an entry.
Decisions are referenced by ADR number (see [decisions/README.md](decisions/README.md)).

Entry format:

```
## YYYY-MM-DD
### Added / Changed / Removed / Decided
- What was done (files) — why.
```

## 2026-12-05

### Added
- `CLAUDE.md` — working rules for Claude Code: project summary, git rules, documentation rules,
  discussion rules.
- `docs/requirements.md` — English Markdown copy of `docx/ТЗ — Беспроводная мышь из ручек.docx`,
  section numbers kept as in the original.
- `docs/architecture.md` — draft architecture (two processes: C# Avalonia app + Python MediaPipe
  service over localhost WebSocket), proposed repo layout.
- `docs/roadmap.md` — draft stage plan, mandatory features before optional ones.
- `docs/decisions/` — ADR index, template, open questions Q1–Q8.
- `docs/CHANGELOG.md` — this file.

### Changed
- `README.md` — project description and links to documentation.

### Decided
- ADR 0001 — documentation structure: CHANGELOG + ADRs; requirements kept in both `.docx` and `.md`.
- ADR 0002 — language policy: everything in English, original `.docx` stays in Russian.
- ADR 0003 — git workflow: commits only with permission, only in `dev`, English messages,
  no AI co-authorship.
