---
phase: 06-archive-settings-completion
plan: 06
subsystem: archive
tags: [wpf, mvvm, litedb, session-history, reopen, tags]

requires:
  - phase: 06-archive-settings-completion
    provides: "06-01 ARCHIVE page (ArchiveService.GetArchive, ArchivePageViewModel, virtualized card list); 06-03 Open ITEM for Viewing (card double-click, Archive.OpenItem)"
provides:
  - "ArchiveService.Reopen(Guid) and ArchiveService.MissingTagsOf(Guid); optional Random ctor parameter"
  - "ArchiveSnapshot record (ITEM, BACKLOG ordering, re-created TAGs)"
  - "RemovedEntity.Names and the several-TAGs Undo/Redo confirmation text"
  - "Archive card circular Reopen button (Archive.Card.Reopen), ArchivePageViewModel.ReopenAsync and ReopenFocusRequested"
affects: [06-08 archive filter (focus fallback becomes the filter field), 06-13 export deletion (ArchiveService gains the sanctioned ITEM deletion), 06-26 spec write-back]

actuals:
  tokens: 17000
  tasks: 2
  commits: 4
plan_head_before: 03f6d34fb91d9c05c782930941e409b005c76de5
plan_head_after: 80516b750ee96bc78e61fc01ab969049055472f0

tech-stack:
  added: []
  patterns:
    - "Snapshot step over ITEM + ordering + TAGs: one Restore(target, current) writes all three in one transaction; TAG removal only while name and color still match"
    - "View focus after a dialog-driven list change is deferred to ApplicationIdle so it runs after DialogOverlay's ContextIdle focus restore"

key-files:
  created:
    - src/Todo2026.Core/Archive/ArchiveSnapshot.cs
    - tests/Todo2026.Tests/ArchiveReopenTests.cs
  modified:
    - src/Todo2026.Core/Archive/ArchiveService.cs
    - src/Todo2026.Core/History/HistoryStep.cs
    - src/Todo2026.App/Services/SessionHistoryCommands.cs
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
    - src/Todo2026.App/ViewModels/ArchiveCardViewModel.cs
    - src/Todo2026.App/Views/ArchiveCardView.xaml
    - src/Todo2026.App/Views/ArchivePageView.xaml.cs
    - tests/Todo2026.Tests/ArchivePageViewModelTests.cs
    - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs
    - tests/Todo2026.Tests/ArchivePageViewTests.cs

key-decisions:
  - "Names in the Reopen dialog text (Title and TAG names) are cut at 40 characters (39 + ellipsis), the rule of every step and dialog name"
  - "A carried TAG name that is blank (no key) is never re-created"
  - "The missing-TAG check uses the stored NameKey, the key of the unique index, so a re-created TAG can never collide with it"
  - "Undo of a Reopen fails (Undo failed, step kept) when a re-created TAG was renamed, recolored or deleted; Redo fails when a TAG with that name exists again"
  - "After a Reopen the focus is set at ApplicationIdle, after the dialog's own ContextIdle restore, so the removed invoker's fallback cannot win"

patterns-established:
  - "RemovedEntity.Names: a step that removes several entities of one kind names them all; null keeps the one-name texts byte-identical"

requirements-completed: [ARCH-03]

coverage:
  - id: D1
    description: "Reopen puts an ARCHIVED ITEM first on the BACKLOG as OPEN, dated today, ArchivedDate cleared, every other field kept, missing TAGs re-created with distinct unused colors, in one transaction"
    requirement: "ARCH-03"
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ArchiveReopenTests.cs#Reopen_OpensTheItem_DatesItToday_PutsItFirst_AndRecreatesTheMissingTag"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ArchiveReopenTests.cs#Reopen_MatchesTagsIgnoringCase_AndCreatesOneTagForCaseVariants_WithTheFirstSpelling"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ArchiveReopenTests.cs#Reopen_FailingInsideTheTransaction_LeavesTheStoreAsBefore_AndPushesNoStep"
        status: pass
    human_judgment: false
  - id: D2
    description: "Reopen confirmation dialog (heading, D-13 text with the TAG(s) sentence, Cancel changes nothing) and card removal without re-sorting"
    requirement: "ARCH-03"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchivePageViewModelTests.cs#Reopen_AsksWithTheReopenText_AndCancelChangesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchivePageViewModelTests.cs#Reopen_Confirmed_RemovesTheCard_AndKeepsTheOtherCardsInTheirOrder"
        status: pass
    human_judgment: false
  - id: D3
    description: "Undoable 'Reopen' step: Undo asks naming the TAGs and restores the exact snapshot, Redo re-creates the same colors, recolored TAG makes Undo fail"
    requirement: "ARCH-03"
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#UndoOfAReopen_OnTheArchivePage_AsksNamingTheTag_AndRestoresTheArchivedItem"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ArchiveReopenTests.cs#Undo_RestoresTheArchivedItemExactly_AndRedoRecreatesTheTagWithTheSameColor"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#UndoOfAReopen_AfterTheTagWasRecolored_ShowsUndoFailed_AndKeepsTheStep"
        status: pass
    human_judgment: false
  - id: D4
    description: "Keyboard focus after the card leaves: next card's Reopen button, else previous, else first focusable element"
    requirement: "ARCH-03"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchivePageViewTests.cs#Reopen_MovesFocusToTheNextCard_ThenToThePreviousOne_ThenToThePage"
        status: pass
    human_judgment: false
  - id: D5
    description: "End-of-phase check in the running app: reopen an ITEM whose TAG was deleted, the dialog names it, the ITEM is first on the BACKLOG with the TAG back; Ctrl+Z on the ARCHIVE asks before removing the TAG"
    requirement: "ARCH-03"
    verification: []
    human_judgment: true
    rationale: "Plan's <human-check>: the real window (DialogOverlay focus, shortcut routing, visual button placement) is only partly covered by in-process tests"

duration: ~30min
completed: 2026-11-30
status: complete
---

# Phase 6 Plan 06: Reopen ITEM Summary

**Archive-card Reopen button that, after a D-13 confirmation, puts the ITEM back first on the BACKLOG as OPEN in one LiteDB transaction, re-creates its missing TAGs with unused colors from the stored names, and records an undoable "Reopen '<Title>'" step whose Undo asks before removing those TAGs.**

## Performance

- **Duration:** about 30 min (the recorded start, 2026-11-30T17:06:24Z, was taken after the context reading; end 2026-11-30T17:19:02Z)
- **Tasks:** 2 of 2 (one tracer, one expansion), each RED then GREEN
- **Files modified:** 12 (2 created)

## Accomplishments

- `ArchiveService.Reopen(id)`: one transaction sets Status OPEN, clears ArchivedDate, sets LastModifiedDate from the TimeProvider, inserts the ITEM first in the BACKLOG ordering and inserts each missing TAG (`Tag.Create` + `TagColors.PickUnused`, colors accumulated so two new TAGs never share one). It refuses an ITEM that is not ARCHIVED and writes nothing.
- `ArchiveService.MissingTagsOf(id)`: the carried names without a TAG, matched ignoring case, one per key (first spelling), in carried order.
- `ArchiveSnapshot` plus a private `Restore(target, current)` over the ITEM, the ordering and the re-created TAGs. Undo removes a TAG only while its stored name and color still match; Redo refuses to overwrite a TAG of the same name created again. The service makes no ITEM delete call, so `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` stays green.
- History step "Reopen '<Title>'" (title cut to 39 + "…"), `OriginPage = Archive`, `AffectedItemId = id`, `UndoRemoves` with `Names` listing every re-created TAG.
- `SessionHistoryCommands`: "The TAG(s) 'a', 'b' will be removed. Redo can bring them back until your next change." ("it" for one name). Every existing one-name text is byte-identical, and the existing tests still pass.
- Archive card: a circular `Archive.Card.Reopen` button (Icon.Undo = Heroicons arrow-uturn-left, tooltip and name "Reopen", `Style.IconButton.Circular`). `ReopenAsync` does nothing while a dialog is open, shows the dialog, and on Confirm removes the card without re-sorting the others. A refused Reopen gives the notice "The ITEM could not be reopened … Your data is unchanged."
- `ArchivePageView`: after `ReopenFocusRequested(index)`, focus goes to the Reopen button of the card now at that index, else the previous card, else `MoveFocus(First)` on the page. The card is realized through `BringIndexIntoViewPublic` when it is off screen.

## Task Commits

1. **Task 1 (tracer): Reopen from the card, one transaction, first in the BACKLOG, missing TAGs re-created**
   - RED `b4c7c3e` (test, with compile-only stubs)
   - GREEN `083acba` (feat)
   - Tracer gate: auto mode off, `human_verify_mode` end-of-phase, the tracer `<verify>` is automated only. It was re-run and passed (36/36, ArchitectureTests included), so the plan moved on to Task 2.
2. **Task 2: undoable "Reopen" step, its confirmations, focus after the card leaves**
   - RED `7ba4e69` (test, with the `RemovedEntity.Names` property and an unraised event stub)
   - GREEN `80516b7` (feat)

No REFACTOR commits were needed.

## TDD Evidence

- **RED 1:** 14 new tests failed on their assertions (no status change, empty `MissingTagsOf`, no dialog, no exception thrown); the 9 existing tests passed. Semantic assessment: every target failed for the planned reason, with no build, load or fixture failure.
- **RED 2:** 14 new tests failed. Some failed on assertions (no step, no dialog, wrong message, no focus); some hit a NullReference on the missing `NextUndo` step, which is the same missing behavior. The other 61 tests in the filter passed.
- **GREEN 1:** 36/36 on the Task 1 filter, plus 92 related view and registry tests.
- **GREEN 2:** 128/128 on the Task 2 filter. `scripts/verify.ps1` printed VERIFY PASSED (1972 passed, 2 skipped).
- `gsd_run check tdd-red-evidence` was not used. MSTest's localized console output is not one of the supported report formats, and this plan may not add a JUnit logger package. The assessment above was done by hand from the real runs.

## Decisions Made

- Names in the Reopen dialog are cut at 40 characters (39 + "…"), the same rule as the session-history steps and the SETTINGS delete dialog.
- A blank carried TAG name is never re-created: it has no key, and a TAG with an empty name would be invalid data.
- The missing-TAG check uses the stored `NameKey`, the key of the unique index.
- If the ITEM no longer exists, Reopen throws "The ITEM no longer exists." The page shows this as the same calm notice.
- The page lowers `TotalCount` by one instead of re-reading the store, so the remaining cards keep their order (D-14).
- The focus after a Reopen runs at `ApplicationIdle`. `DialogOverlay` gives focus back to its invoker at `ContextIdle`, and that invoker (the removed card's button) is gone, so its fallback would otherwise win. Until plan 06-08, the first focusable element of the page is the header Undo button.

## Decisions needing spec write-back

These are for the USER at plan 06-26. `.specs/` was not edited.

1. **ui-ux-specs 2.5 / 1.11, Reopen dialog (D-13):**
   ```diff
   + Reopen ITEM confirmation: heading "Reopen ITEM?"; text "'<Title>' will go back to the top of the BACKLOG as open."
   + plus, when TAGs must be re-created, " The TAG(s) '<a>', '<b>' will be created again."; buttons Cancel and Reopen
   + (primary, initial focus, Enter); Esc cancels. Names longer than 40 characters are cut to 39 plus "…".
   ```
2. **system-use-cases *Undo Last Change* / *Redo Last Undone Change* and ui-ux-specs 2.1 (D-15, Pitfall 10):**
   ```diff
   - ... *Order BACKLOG, Manual Ordering* (each move is one step), *Reopen ITEM*, ...
   + (verb list) the step of *Reopen ITEM* is named "Reopen '<Title>'" and records the ARCHIVE page as its origin.
   + When an Undo or Redo removes several TAGs, the confirmation names them all:
   + "The TAG(s) '<a>', '<b>' will be removed. Redo can bring them back until your next change." ("it" for one TAG).
   + The Undo of a Reopen fails, and keeps the step, when a re-created TAG was renamed, recolored or deleted since;
   + its Redo fails when a TAG with that name exists again.
   ```
3. **system-use-cases *Reopen ITEM*, step 6 (D-14):**
   ```diff
   + 6. ... The keyboard focus goes to the Reopen button of the next card, or of the previous card when the reopened
   +    card was the last one, or to the filter field when no card is left.
   ```
4. **system-use-cases *Reopen ITEM*, step 4 (minor):**
   ```diff
   + A carried TAG name is matched ignoring case; names that differ only in case create one TAG, spelled as first
   + carried; the ITEM keeps its own spelling. A blank name is not re-created.
   ```

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] RED commits include compile-only stubs**
- **Found during:** Task 1 and Task 2 RED
- **Issue:** C# tests that call missing members do not compile, and a build failure is not valid RED. The analyzers (warnings as errors: CS9113, CA1822, CS0067) also reject empty stubs.
- **Fix:** The stubs had no real behavior but touched instance data (and one `#pragma` around the unraised event), so the tests compiled and failed on their assertions. All stubs were replaced in the GREEN commits.
- **Committed in:** b4c7c3e, 7ba4e69

**2. [Rule 2 - Missing critical] Redo guard against a same-name TAG created after the Undo**
- **Found during:** Task 1 (Restore)
- **Issue:** The plan's Restore only guarded the removal side. A Redo after the USER created a TAG with the same name would have hit the unique NameKey index with a raw store error, or duplicated the TAG.
- **Fix:** Before inserting, Restore checks the id and the name and throws "A TAG named '<x>' exists again." The step stays, as `TagService.RestoreTag` does.
- **Verification:** `ArchiveReopenTests.Redo_AfterTheSameTagNameWasCreatedAgain_Fails_AndKeepsTheStep`
- **Committed in:** 083acba

**3. [Scope] One extra file: `tests/Todo2026.Tests/ArchivePageViewTests.cs`**
- The focus behavior row needs a real WPF view test, so one focus test was added to the existing view test file. This file is not in `files_modified`.

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 missing critical) and 1 extra test file.
**Impact on plan:** Both fixes were needed for correctness. There is no scope creep.

## Issues Encountered

- **Flake:** `ItemPageViewTests.ReopeningTheSelector_ShowsTheDraftDeadline` (date-selector popup not found) failed once in the first full `verify.ps1` run while sibling worktrees were running tests. It passed alone and in the second full run (VERIFY PASSED). This is a known focus/foreground flake and not related to this plan.

## Known Stubs

None. The fallback focus target (first focusable element) is intentional until plan 06-08 adds the filter field.

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- ARCH-03 is complete. ROADMAP success criterion 2 (first half) is met; the end-of-phase human check is listed as D5.
- Plan 06-08 should change `ArchivePageView.FocusAfterReopen`'s fallback from `MoveFocus(First)` to the filter field.
- Plan 06-13 adds the export deletion to `ArchiveService`. That file has no ITEM delete call today, so the plan must update `ArchitectureTests.ExpectedRepositoryDeleters`.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-11-30*

## Self-Check: PASSED

- Files: ArchiveSnapshot.cs, ArchiveReopenTests.cs and this SUMMARY exist.
- Commits b4c7c3e, 083acba, 7ba4e69 and 80516b7 are on HEAD (4 commits measured from plan_head_before).
- Acceptance greps: `public void Reopen` 1, `Reopen ITEM?` 1, `SessionPage.Archive` 1, `Names` in HistoryStep.cs 2, `TAG(s)` in SessionHistoryCommands.cs 2, `.Delete(` in ArchiveService.cs 0.
- `scripts/verify.ps1`: VERIFY PASSED.
