# 0001. Documentation structure

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** 0002

## Context

The project owner requires that all actions, changes and decisions are recorded in documents.
The requirements exist as a Word file (`docx/ТЗ — Беспроводная мышь из ручек.docx`), which is hard to
reference and diff in git.

## Options considered

Journals:
1. **CHANGELOG + ADR** — `docs/CHANGELOG.md` for actions by date; one file per decision in `docs/decisions/`.
2. **Two flat files** — `WORKLOG.md` and `DECISIONS.md`. Simpler, but the decisions file grows large.
3. **One journal** — actions and decisions mixed in one file by date.

Requirements:
1. **Markdown copy** of the requirements, kept in sync with the `.docx`.
2. **Reference the `.docx` only.**

## Decision

Agreed with the project owner:
- Journals: option 1 — `docs/CHANGELOG.md` + ADRs in `docs/decisions/` with an index and a list of open
  questions in `docs/decisions/README.md`.
- Requirements: a Markdown copy `docs/requirements.md`; **both** the `.docx` and the `.md` are updated
  when the requirements change.

## Consequences

- Every working session appends to `CHANGELOG.md`.
- Every agreed decision gets an ADR; undecided questions are listed with options as open questions.
- Any requirements change must be applied to both files in the same change (the `.docx` is edited with
  python-docx or Word).
