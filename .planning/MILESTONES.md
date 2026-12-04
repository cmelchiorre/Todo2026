# Milestones

## v1.0 MVP (Shipped: 2026-12-04)

**Phases completed:** 6 phases, 89 plans, 164 tasks

**Delivered:** Todo2026, a self-contained single-user Windows to-do manager built from the specs in `.specs/`.

**Key accomplishments:**
- Self-contained WPF app with a LiteDB store, first-run and failure paths, and a tokenized soft-modern design system (Phase 1)
- BACKLOG with capture, status, archive/delete, rule and manual ordering, and session undo/redo (Phase 2)
- Draft-based ITEM PAGE with explicit Save, guarded Close and its own undo/redo (Phase 3)
- Rich-text Contents behind a XAML allowlist, colored TAGs and a fuzzy text / `#tag` filter (Phase 4)
- LINKs to files, folders, web pages and Outlook emails, by drag and drop, opened behind safety checks (Phase 5)
- ARCHIVE PAGE with reopen and export, movable Data Path, keyboard and Action Registry conformance (Phase 6)

**Stats:** 2026-11-09 to 2026-12-04; about 800 commits; 25.5k lines of C#/XAML in `src/`, 46.9k lines of tests.
**Last evidence (build 285e817):** `verify.ps1` 2364 passed, 0 failed, 2 ignored; smoke All 23/23 on the published build.

**Closeout type:** override_closeout (USER decision, 2026-12-04)
Known verification overrides: 4 newly acknowledged, 0 carried forward (see STATE.md Deferred Items)

### Known Gaps
- Requirements: 83/83 checked off; none unmet.
- Phase 3 verification is `human_needed`: not checked are a real Windows logoff, a real Ctrl+V of multi-line text, closing a minimized window, long Title/Description, and a full real-desktop visual pass.
- Verification of Phases 1, 2, 4, 5 and 6 reads `stale`: covered files changed after it ran. It was not re-run.
- Open debt is listed in `milestones/v1.0-MILESTONE-AUDIT.md`.

---
