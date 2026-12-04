# Phase 6: Archive & Settings Completion - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-11-27
**Phase:** 6-archive-settings-completion
**Areas discussed:** DOCX library, Change Data Path runtime store swap, read-only ITEM PAGE, Reopen undo and TAG re-creation, export formats, ARCHIVE layout, registry audit, carried hardening
**Mode:** autonomous. The USER instructed: act as expert architect, senior developer and UI designer, resolve doubts yourself, ask only when strictly necessary. Every choice below was made by the assistant; spec refinements wait for the USER in the end-of-phase batch.

---

## DOCX library (D-16)

| Option | Description | Selected |
|--------|-------------|----------|
| DocumentFormat.OpenXml (MIT) | Typed Open XML object model; `OpenXmlValidator` usable in tests | ✓ |
| Extend hand-written `DocxWriter` (System.IO.Packaging) | No dependency; styles, runs, hyperlink rels written by hand, no validator | (fallback) |
| Commercial / copyleft libraries | Excluded by the USER's licence rule (Phase 5 D-11) | |

**Choice:** Open XML SDK. Schema validity is the main risk of a DOCX writer; the SDK and its validator remove it at the cost of one MIT package.

## Change Data Path: swapping the store at runtime (D-27, D-28)

| Option | Description | Selected |
|--------|-------------|----------|
| Reload: dispose services, re-run startup, rebuild composition root, keep the window | One path for move and switch; new session history for free | ✓ |
| Swappable store holder behind every repository | In-place swap; touches every singleton holding the database | |
| Ask the USER to restart the app | Simple, but contradicts spec 7a ("become usable again") | |

**Choice:** reload. Copy-verify-then-delete instead of `Directory.Move` (uniform across volumes, all-or-nothing).

## Read-only ITEM PAGE (D-09..D-12)

| Option | Description | Selected |
|--------|-------------|----------|
| Same page, Viewing mode, modifying controls disabled in place, text fields read-only | Spec says "shown disabled"; text stays readable and copyable | ✓ |
| Hide the modifying controls | Cleaner, but contradicts "shown disabled" | |
| Separate viewer page | Duplicates layout | |

## Reopen undo (D-15)

| Option | Description | Selected |
|--------|-------------|----------|
| Exact snapshot restore incl. removal of re-created TAGs, confirmation per 1b(b) | Faithful to "data as before the step" and to 1b(b) | ✓ |
| Keep re-created TAGs on Undo | Leaves state differing from before the step | |

## Export formats (D-17..D-23)

- JSON: envelope with `formatVersion`, camelCase, ISO dates, `contents.text`/`contents.html` (block tags added to the §1.4 inline set).
- DOCX: Heading 1 per ITEM, muted metadata lines, web/mail links clickable, local paths as text, lists as prefixed paragraphs.
- Writing: temp file + move; delete only after success; the delete confirmation gives Cancel the initial focus when it has two choices (destructive).

## ARCHIVE layout (D-01..D-08)

- BACKLOG-like composition, dedicated archive card, segmented sort control, virtualized list, `Color.Tag.Neutral` for vanished TAGs, `Enter` opens a focused card.

## Registry audit (D-29)

- Automated test comparing the spec tables with `ActionRegistry`, plus a per-page keyboard checklist run by the smoke script and the USER's final hands-off smoke.

## Carried hardening (D-30)

- Folded in because earlier phases deferred these items to Phase 6 by decision; scheduled after the feature plans. `.lnk` opens after the confirmation; SC-10 closed as built.

## Claude's Discretion

Icons, spacing, neutral token value, hint wording, service split, busy overlay look, smoke script organization.

## Deferred Ideas

- Import of an exported JSON file (future version per spec).
- App-level PIN/password lock (out of scope per architectural-decisions 1.6).
