# 0010. DOCX rendering via HTML and PDF

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** Q2, 0009, REQ §3.2, §11

## Context

DOCX must be shown page by page, read-only, with swipe page turning and 50–400 % zoom (`REQ §3.2`).
The requirements suggested LibreOffice headless conversion or a simplified OpenXml renderer.

## Options considered

1. **DOCX → HTML → PDF** — convert DOCX to HTML with DocumentFormat.OpenXml, print the HTML to PDF with
   WebView2 (`PrintToPdfAsync`), show it in the PDF viewer (PDFium). Real pages, no heavy dependencies,
   approximate layout.
2. **LibreOffice headless** — exact layout, but ~300 MB in the installer (or a LibreOffice install
   requirement) and slow conversion start.
3. **Own OpenXml renderer in Avalonia** — light, but the most work and the roughest layout.

## Decision

Agreed with the project owner: option 1.

- One document viewer for both PDF and DOCX: DOCX is converted to a temporary PDF first.
- Converted PDFs are cached (keyed by path + modification time) next to the thumbnail cache.
- `REQ §11` stack table updated in both the `.docx` and `requirements.md`.

## Consequences

- Layout fidelity is approximate (complex layouts, floating objects may differ) — acceptable for
  read-only viewing.
- DOCX viewing depends on the WebView2 abstraction; on other OSes it needs its own print-to-PDF path.
- The converter needs tests on sample DOCX files (headings, lists, tables, images).
