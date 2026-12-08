# 0039. Polish is the default language of the app and the installer

- **Status:** Accepted
- **Date:** 2026-12-08
- **Related:** 0021 (UI languages), 0037 (installer), REQ §8

## Context

ADR 0021 made Russian the default UI language "for now; later — Polish". The installer picked its
wizard language (ru / pl / en) from the Windows language. The owner asked for Polish by default in
both.

## Options considered

- Installer: Polish by default with Russian and English still selectable / Polish only.
- App language on first start: always Polish / taken from the language chosen in the installer.

## Decision

Agreed with the project owner:

- **Installer:** the wizard opens in Polish (`LanguageDetectionMethod=none`, Polish listed first);
  the language dialog is always shown, so Russian or English can still be chosen.
- **App:** the default UI language is Polish (`AppSettings.Language = "pl"`; `Localizer` starts in
  Polish and falls back to it). The installer language is **not** passed to the app: a new install
  starts in Polish, the language is changed in settings.
- Requirements §8 updated: "Default — Polish" (docx and `requirements.md`).

## Consequences

- An existing `settings.json` keeps its saved language: on a PC where the app was used before, the
  language does not change by itself.
- `Strings.resx` (neutral resources) stays Russian; every key exists in all three files, so this
  changes nothing visible.
