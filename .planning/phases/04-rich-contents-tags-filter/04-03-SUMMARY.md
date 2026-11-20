---
phase: 04-rich-contents-tags-filter
plan: 03
subsystem: tags
tags: [litedb, session-history, tag-management, undo-redo, core]
requires: []
provides:
  - TagService (GetAllSorted, Find, IsNameTaken, CreateOrRecolor, Edit, CountActiveCarriers, Delete)
  - TagRules (name and color rules, dialog message constants)
  - TagRepository FindById / Update / Remove
  - StepNames (shared 40-character step naming rule)
  - BacklogFixture Tags, TagService, SeedTag, TAGs in StoreSnapshot
affects: [04-05, 04-07, 04-13]
tech-stack:
  added: []
  patterns:
    - whole-state snapshot history steps (TagState / ItemTags) with one Restore function for write, Undo and Redo
key-files:
  created:
    - src/Todo2026.Core/Tags/TagService.cs
    - src/Todo2026.Core/Tags/TagRules.cs
    - src/Todo2026.Core/History/StepNames.cs
    - tests/Todo2026.Tests/TagServiceTests.cs
    - tests/Todo2026.Tests/TagRulesTests.cs
  modified:
    - src/Todo2026.Core/Domain/Tag.cs
    - src/Todo2026.Core/Storage/TagRepository.cs
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.App/CompositionRoot.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/CompositionRootTests.cs
key-decisions:
  - "TAG steps are whole-state snapshots restored by one transaction; stale restores throw and keep the history (D-OPEN-6)"
  - "Rename carriers are found in memory with Tag.KeyOf, never by a LiteDB query (ordinal collation)"
requirements-completed: [SETT-05, SETT-06, SETT-07]
duration: 35 min
completed: 2026-11-20
status: complete
actuals:
  tokens: 30000
  tasks: 3
  commits: 5
plan_head_before: cdd4b3e007f3fff0e17d330cf9ee7580d87b814f
plan_head_after: 538b0a953b06761cc82810c35cc6d0a164039ef0
---

# Phase 4 Plan 03: TAG management service Summary

TagService in Core creates (or recolors), renames/recolors and deletes TAGs, each as ONE LiteDB transaction and ONE undoable session-history step carrying the Phase 2 confirmation metadata (OriginPage Settings, UndoRemoves on Create, RedoRemoves on Delete).

## Accomplishments

- Tracer: `CreateOrRecolor("work", "#e3ebfb")` stores the TAG (color normalized to `#E3EBFB`), pushes `Create TAG 'work'` with `UndoRemoves = (Tag, "work")`; Undo removes it, Redo re-inserts it with the same Id. An existing name (ignoring case) recolors (`Edit TAG`) or, with the same color, writes and pushes nothing. TagService and TagRepository are registered in the ready branch of the composition root only.
- `TagRules`: blank, whitespace, control characters, more than 100 characters and non `#RRGGBB` colors are rejected in Core before any write; the message constants are the single source of the dialog texts of plan 04-05.
- `Edit`: rename/recolor propagated to OPEN and SCHEDULED ITEMs at the same index of `Tags` in one transaction; ARCHIVED ITEMs, every LastModifiedDate and the BACKLOG ordering unchanged through edit, Undo and Redo; name collision rejected, case-only rename allowed, no change writes nothing.
- `Delete` and `CountActiveCarriers`: TAG removed from the set and from active ITEMs in one transaction, `RedoRemoves = (Tag, name)`; Undo restores each ITEM's exact Tags (position and spelling). Undo after the same name was created again throws "A TAG named 'work' exists again.", rolls back and the history keeps the step.
- `StepNames` extracted from BacklogService (40-character rule shared by ITEM and TAG steps); BacklogServiceTests unchanged and green.

## Verification

- RED (Task 1, tracer): the test project did not compile (`Todo2026.Core.Tags` / `TagService` missing, CS0234/CS0246); no commit, tests and implementation landed in the first feat commit.
- RED (Task 2, `bc248c1`): 25 existing TagServiceTests passed, the 9 new Edit tests failed with `NotImplementedException` / "Expected ArgumentException but caught NotImplementedException" from the throwing `Edit` stub (target tests executed and failed on the planned behavior).
- RED (Task 3, `dc50076`): 6 new tests failed on the `CountActiveCarriers` / `Delete` stubs, 25 passed.
- GREEN: TagServiceTests + ArchitectureTests 35/35; Task 1 filter (TagService, TagRules, CompositionRoot, BacklogService, Architecture, Transaction) 113/113.
- `scripts/verify.ps1`: `VERIFY PASSED` (708 passed, 2 skipped, baseline skips). A first full run showed 2 desktop-dependent WPF failures (`TabStopTests.EveryTabStop_StillShowsAnIndicator`, `...Esc_CancelsTheDialog_AndChangesNothing`) caused by other executors using the desktop; both pass alone and in the re-run.
- Acceptance greps: RemovedEntityKind.Tag 1, SessionPage.Settings 1, AddSingleton<TagService> 1, `.Delete(` in TagService.cs 0, `private static string Shorten` in BacklogService.cs 0, ItemStatus.Archived >= 1, RedoRemoves present, "exists again" 1.

## Task Commits

| Task | Commit | Type |
| --- | --- | --- |
| 1 Tracer: create / recolor | 1b88db3 | feat |
| 2 Edit TAG RED | bc248c1 | test |
| 2 Edit TAG GREEN | 947fc44 | feat |
| 3 Delete TAG RED | dc50076 | test |
| 3 Delete TAG GREEN | 538b0a9 | feat |

## Deviations from Plan

**1. [Rule 3 - Blocker] ITEM half of `Restore` written in Task 1**
- **Found during:** Task 1
- **Issue:** `TagService` takes `ItemRepository` as a primary-constructor parameter; with warnings as errors an unread parameter (CS9113) breaks the build, so the ITEM part of `Restore` (planned for Task 2) had to exist in Task 1.
- **Fix:** `RestoreItems` was written in Task 1 (exercised with empty item lists); Task 2/3 tests drive it with real ITEMs.
- **Commit:** 1b88db3

**2. [Rule 3 - Test hygiene] RED commits carry throwing stubs**
- Tasks 2 and 3 are `tdd="true"`: their RED commits include `NotImplementedException` stubs for `Edit`, `CountActiveCarriers` and `Delete` so the tests compile and fail on behavior (not on a build error). The stubs are replaced in the GREEN commits.

**Total deviations:** 2 (both workflow-level, no behavior impact).

## Decisions needing spec update

Never applied by this plan (`.specs/` untouched); carried over verbatim from the plan for the USER's confirmation:

- **SW-3, session part (D-OPEN-5, P4-10):** `system-use-cases.md` 1.55 -> 1.56, *Undo Last Change*, Additional Information, step naming bullet: verbs also "Create TAG", "Edit TAG", "Delete TAG", each followed by the TAG name (the name after the edit for Edit TAG); `ui-ux-specs.md` 1.20 -> 1.21 §2.1: add "A step of a TAG change is named "Create TAG '<name>'", "Edit TAG '<name>'" or "Delete TAG '<name>'"."
- **D-OPEN-6:** `system-use-cases.md`, *Undo Last Change* 3a (and *Redo* 3a), add: "This includes a step that can no longer be applied, e.g. undoing *Delete TAG* after a TAG with the same name was created again; the history keeps the step."
- **P4-15 (TAG name length and characters):** `entity-model.md` 1.4 -> 1.5, §2.2 Name rule: add "At most 100 characters."; `system-use-cases.md` *Create new TAG* 3b and *Edit TAG* 3b: add "or is longer than 100 characters"; control characters are not allowed in a name (same bullets).
- **P4-13 (sort):** `system-use-cases.md` *Show SETTINGS PAGE*, "Badges are ordered alphabetically by TAG name" -> add "ignoring case".

Plan-local choices (no spec text needed): a color-only edit leaves ITEMs untouched; a rename replaces every Tags entry whose key matches the old name (so an ITEM spelled "Work" becomes the new spelling); `Edit` with an unchanged name and color returns false.

## Known Stubs

None.

## Threat Flags

None. T-4-08 (rules in Core before any write), T-4-09 (one transaction, archived/dates untouched), T-4-10 (RequireMatch preconditions plus unique NameKey index, rollback keeps history), T-4-11 (UndoRemoves / RedoRemoves with OriginPage Settings) are mitigated and covered by tests; no package added (T-4-SC).

## Self-Check: PASSED

- Created files exist: TagService.cs, TagRules.cs, StepNames.cs, TagServiceTests.cs, TagRulesTests.cs.
- Commits 1b88db3, bc248c1, 947fc44, dc50076, 538b0a9 are ancestors of HEAD.
- VERIFY PASSED; STATE.md and ROADMAP.md untouched (orchestrator-owned).
