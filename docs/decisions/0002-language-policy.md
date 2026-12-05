# 0002. Language policy

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** 0001, 0003

## Context

The original requirements are in Russian. A language had to be chosen for documentation, `CLAUDE.md`,
code and commits.

## Options considered

1. Russian documentation and `CLAUDE.md`; English code and commits.
2. Russian documentation, English `CLAUDE.md`.
3. Everything in English; the original `.docx` stays in Russian.

## Decision

Agreed with the project owner: option 3 — documentation, `CLAUDE.md`, code, code comments and commit
messages are in English. The original requirements `.docx` remains in Russian; `docs/requirements.md`
is its English translation.

## Consequences

- Requirements changes are written in Russian in the `.docx` and in English in `docs/requirements.md`
  (see 0001), so both must carry the same meaning.
- User-facing UI language is a separate question, not covered by this ADR.
