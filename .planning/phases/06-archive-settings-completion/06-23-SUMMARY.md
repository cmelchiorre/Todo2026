---
phase: 06-archive-settings-completion
plan: 23
subsystem: testing
tags: [conformance, keyboard-audit, action-registry, tab-stops, dialogs, wpf]
requires:
  - phase: 06-archive-settings-completion
    provides: ARCHIVE and SETTINGS pages, export and Data Path dialogs, the registry rows of plans 06-01 and 06-09
provides:
  - three-way conformance of use cases, ui-ux-specs section 2 and ActionRegistry (ids, shortcuts, labels)
  - KeyboardAuditChecklist: one keyboard path per registry action, plus the table of dialogs
  - TabCycle: the shared Tab walk
  - KeyboardAuditTests: per-page-state Tab cycles, shortcut bindings, per-dialog focus, Esc and Enter
affects: [06-25 smoke scenario KeyboardAudit, 06-26 hands-off run]
tech-stack:
  added: []
  patterns: ["spec-parsing conformance test with vacuity guards", "checklist-driven keyboard audit over real windows"]
key-files:
  created:
    - tests/Todo2026.Tests/KeyboardAuditTests.cs
    - tests/Todo2026.Tests/Support/KeyboardAuditChecklist.cs
    - tests/Todo2026.Tests/Support/TabCycle.cs
  modified:
    - tests/Todo2026.Tests/ActionRegistryConformanceTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs
key-decisions:
  - "The label rule of D-29 is encoded in the test (first ';' segment, 'Tooltip `X:` gives X, empty cell gives the menu entry of the trigger)"
  - "One checklist entry per action; shortcut entries of a field also require the field to be a Tab stop of its page"
  - "Drag-only operations are listed as not practical and raised as a decision request"
requirements-completed: [UI-06, UI-07]
status: complete
duration: ~1h
completed: 2026-12-02
plan_head_before: 1b0239d737ace73fd248a6a9153c9f5f68e8bb0a
plan_head_after: 6c0b0079afaedf1da373cc71bcf786ad443ff7f5
commits: 3
actuals:
  tokens: 30000
  tasks: 3
  commits: 3
---

# Phase 6 Plan 23: Action Registry conformance and keyboard audit Summary

**Three-way spec/use-case/registry conformance test plus a checklist-driven in-process keyboard audit of every page state and every dialog; the code of this phase passed both without any registry or view change.**

## Accomplishments

- Task 1 (tracer): `ActionRegistryConformanceTests` now reads `.specs/system-use-cases.md` and ui-ux-specs section 2 and fails when a use-case `<Action:...>` id has no row, a row has no definition, a definition has no row, a shortcut set differs, or a label differs under the D-29 label rule. Vacuity guards: at least 59 rows, at least one use-case id, no id in two rows. Ids compare whole and ordinal (`Archive.Filter` vs `Archive.Filter:Clear` stay distinct), shortcuts as sets, the ellipsis U+2026 kept. Today: 57 use-case ids, 59 rows, 59 definitions, all in agreement.
- Task 2: `KeyboardAuditChecklist` (`AuditPath`, `AuditEntry`, 59 entries), `TabCycle` (walk moved out of `TabStopTests`, which stays green), and `KeyboardAuditTests` for BACKLOG (two cards), ITEM PAGE editable (TAG, two LINKs, Deadline, expired recurring Reminder, open date selector), ITEM PAGE viewing, ARCHIVE (two cards), SETTINGS with two TAGs and SETTINGS with the Data Path unavailable. Each Tab-stop entry is reached by one cycle, no cycle visits a disabled or non-interactive element, each shortcut is bound once in its scope (MainWindow for window-level ids, the field or its owning view otherwise).
- Task 3: one audit over `DialogEntries` (20 dialog rows: capture, Archive/Delete, Undo/Redo/Reopen/Move data/Delete TAG/Open this file?/export-delete confirmations, unsaved changes with valid and blank Title, Reminder editor, link, remove link, delete-ITEM-files in both forms, TAG editor, export, export busy, busy). Each has its specified initial focus, a Tab cycle that stays inside it, Esc as specified (the busy dialogs stay open), and Enter where its rule says (TAG editor from both fields and a swatch, export from the format radio, confirmations on the focused button).

## Task Commits

1. Task 1: `6b6b0a3` three-way conformance test
2. Task 2: `07f9aa1` checklist, TabCycle, per-page checks
3. Task 3: `6c0b007` per-dialog checks

## Audit findings

No gap was found: every action has a keyboard path and every page and dialog behaves as specified. Nothing was fixed in a view or in `ActionRegistry.cs`.

| Action id | Page or dialog | Finding | Disposition |
|---|---|---|---|
| Backlog.MoveItem | BACKLOG | drag only | reported, decision request below |
| EditItem.ReorderTags | ITEM PAGE | drag only | reported, decision request below |
| EditItem.MoveLink | ITEM PAGE | drag only (its Esc only cancels a drag) | reported, decision request below |
| Settings.CreateNewTag | SETTINGS | Ctrl+N is not bound by this row: it reaches the page through the window binding of `Backlog.CreateItem` (documented in the registry). The checklist records the button as the row's Tab-stop path | note, no action |
| EditItem.AddTag:Cancel | ITEM PAGE | the Esc binding exists on the tag entry only while it holds text (P4-02, by design); the audit sets text before checking | note, no action |

## Decisions needing spec write-back

- ui-ux-specs 2.1 and 2.2 Label cells (D-29 label rule): write the plain labels ("Undo", "Redo", "Backlog", "Archive", "Settings") in the Label column and move the tooltip wording of Undo/Redo into the Trigger column, so the test's label rule needs no special cases (wording only). The test encodes the current spec.
- No spec/registry difference was found by Task 1, so there is no other write-back from this plan.

## Decision request for the USER (UI-07, "where practical")

Manual ordering of cards, TAG badges and LINK rows is drag-only (`Backlog.MoveItem`, `EditItem.ReorderTags`, `EditItem.MoveLink`). Option A: accept drag-only (no change). Option B: add `Alt+Up` / `Alt+Down` on the focused card, badge or row in a later change (three registry shortcuts, ui-ux-specs 2.3/2.4 rows, the same undo step names). Recommendation: B, as a follow-up after this phase. Nothing was built or invented here; the three actions are listed as "not practical" with the reason "drag gesture of the spec trigger; a keyboard move would need new registry shortcuts (USER decision)".

## Deviations from Plan

None - plan executed as written. Two small notes: (1) the TDD tracer and the audit tests passed on first run, because the Phase 6 code already conforms (no RED state exists to commit); their sensitivity was checked by temporarily mutating one checklist id and one Enter outcome, each of which failed the matching test and was reverted. (2) `DialogEntries` was written together with the checklist in the Task 2 commit, so the Task 3 commit contains only the dialog tests.

## Known Stubs

None.

## Threat Flags

None. The tests read the specs and never write them (T-06-53 mitigated by the parser guards and the one-entry-per-action check).

## Verification

`scripts/verify.ps1`: VERIFY PASSED (2322 passed, 2 skipped, 0 failed). One earlier mutation-check run of `EveryDialog_...` printed an unexplained `expected "Set" / actual "open"` line next to the intended failure; it did not reproduce in 9 further runs (3 plain, 6 `--no-build`, 2 mutated), so it is recorded here as a possible rare focus flake of the Link or Reminder Enter row, not as a defect.

## Self-Check: PASSED

- tests/Todo2026.Tests/ActionRegistryConformanceTests.cs, KeyboardAuditTests.cs, Support/KeyboardAuditChecklist.cs, Support/TabCycle.cs: present
- Commits 6b6b0a3, 07f9aa1, 6c0b007: in history
