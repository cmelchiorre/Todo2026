---
phase: 02-backlog-core
verified: 2026-11-12T17:30:00Z
status: human_needed
score: 5/5 roadmap success criteria verified by automated evidence (16/16 requirement IDs accounted for); 3 plan-level backstop truths and the real-input/visual checks routed to human
covered_files:
  - ".planning/phases/02-backlog-core/02-01-PLAN.md"
  - ".planning/phases/02-backlog-core/02-01-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-02-PLAN.md"
  - ".planning/phases/02-backlog-core/02-02-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-03-PLAN.md"
  - ".planning/phases/02-backlog-core/02-03-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-04-PLAN.md"
  - ".planning/phases/02-backlog-core/02-04-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-05-PLAN.md"
  - ".planning/phases/02-backlog-core/02-05-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-06-PLAN.md"
  - ".planning/phases/02-backlog-core/02-06-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-07-PLAN.md"
  - ".planning/phases/02-backlog-core/02-07-SUMMARY.md"
  - "src/Todo2026.App/CompositionRoot.cs"
  - "src/Todo2026.App/Services/SessionHistoryCommands.cs"
  - "src/Todo2026.App/ViewModels/BacklogCardViewModel.cs"
  - "src/Todo2026.App/ViewModels/BacklogPageViewModel.cs"
  - "src/Todo2026.App/ViewModels/DashboardViewModel.cs"
  - "src/Todo2026.App/Views/BacklogCardView.xaml"
  - "src/Todo2026.App/Views/BacklogPageView.xaml"
  - "src/Todo2026.App/Views/Reorder/CardReorderController.cs"
  - "src/Todo2026.Core/Backlog/BacklogService.cs"
  - "src/Todo2026.Core/Backlog/DefaultOrdering.cs"
  - "src/Todo2026.Core/Backlog/Expiry.cs"
  - "src/Todo2026.Core/History/ChangeHistory.cs"
covered_digest: "v4:sha256:c4065b6b40bde539e6009219609f25504f0b0cf4b63abe7b575ea8e2ba021b3a"
behavior_unverified: 3
overrides_applied: 0
behavior_unverified_items:
  - truth: "Closing the main window while the capture dialog is open creates nothing and the process exits with code 0 (02-02, verification: backstop)"
    test: "Run the Debug build, press Ctrl+N so the capture dialog is open, type a Title, close the window with the title-bar X (or Alt+F4), then check the process exit code and that no ITEM was added on relaunch"
    expected: "Process ends with exit code 0; the typed ITEM does not exist after relaunch"
    why_human: "No test closes the window with a pending dialog task; the code has no explicit handling (the awaiting task is simply abandoned), so presence checks cannot show the exit path is clean"
  - truth: "A card list refresh only reads committed data: every mutation and every Undo/Redo commits in one DataStore transaction on the UI thread before the page refreshes, and no store call runs on another thread (02-03, verification: backstop)"
    test: "Code/behavior review under real use: perform create, toggle, archive, move and Ctrl+Z/Ctrl+Y quickly in a row in the Debug build"
    expected: "No LiteDB threading error, no card list showing uncommitted or stale state"
    why_human: "Inspection shows every service call is synchronous on the UI thread and Refresh follows the commit, but the invariant is non-inferable from presence and no test asserts it"
  - truth: "A failed Create writes neither ITEM nor ordering and shows the error notice 'The ITEM could not be created' (02-01, verification: backstop)"
    test: "Make the store unwritable (e.g. read-only store file) in the Debug build and press Create in the capture dialog"
    expected: "Notice 'The ITEM could not be created' with a plain cause and 'Your data is unchanged.'; BACKLOG unchanged; no ITEM page opens"
    why_human: "Service-level rollback is tested (FailedCreate_PushesNoStep, TransactionTests); the user-visible notice text and the view-model path have no end-to-end failing-store test"
human_verification:
  - test: "Capture dialog look (02-01): click 'New item'"
    expected: "Dimmed scrim, centred white rounded panel, grey placeholders 'Title' and 'Add a description...' with no labels, caret already in Title, Create looks muted until a visible character is typed, Cancel adds no card"
    why_human: "Visual style, scrim opacity and placeholder colour"
  - test: "Real keyboard flow (02-02): Ctrl+N, Tab, Ctrl+2, click on dimmed menu, Esc, Ctrl+N + Title + Enter, Esc on ITEM PAGE"
    expected: "Dialog opens with caret in Title; Tab cycles Title, Description, Cancel, Create and never reaches the menu; Ctrl+2 and menu clicks do nothing; Esc closes the dialog and focus returns to 'New item'; Enter creates and opens the ITEM PAGE without the menu; Esc returns to the BACKLOG with the ITEM first"
    why_human: "KeyGesture matching reads the physical modifier state, so Ctrl+N and Ctrl+Z/Y cannot be raised in-process; tests cover the bindings and commands, not real keystrokes"
  - test: "Undo/Redo (02-03): create three ITEMs, hover Undo, Ctrl+Z x3, Ctrl+Y, Ctrl+3 then Ctrl+Z, open an ITEM then Ctrl+Z"
    expected: "Circular arrows left of 'New item' with tooltip \"Undo: Create '...'\"; cards disappear one by one with no toast; Undo muted when empty; Redo brings the card back with a soft glow; same arrows and working Ctrl+Z on Settings; Ctrl+Z does nothing on the ITEM PAGE"
    why_human: "Real keystrokes, tooltip and glow animation"
  - test: "Card look (02-04): several ITEMs, one with a long Title and Description, one SCHEDULED, one with an expired Deadline"
    expected: "White rounded softly shadowed cards 16 DIPs apart; SCHEDULED pale yellow with clock icon; one-line Title ellipsis; two-line Description ellipsis with full-text tooltip; shadow lifts on hover in about 150 ms; expiry shown as calm peach pill"
    why_human: "Visual appearance, animation timing, text trimming rendering"
  - test: "Real double-click (02-04): double-click a card's text; double-click the Status icon"
    expected: "ITEM PAGE opens with the menu hidden and Esc returns; double-click on the Status icon flips Status twice and never opens the ITEM PAGE"
    why_human: "Real mouse double-click routing (tests inject it in-process)"
  - test: "Archive/Delete (02-05): three ITEMs, click the archive-box icon on one"
    expected: "Dialog names the ITEM and explains Archive vs Delete in one line; Cancel, Delete (plain) and Archive (accent, focused); Esc changes nothing; Archive on the middle card removes it with no toast and the others keep order, Ctrl+Z restores it in the middle; Delete removes at once with no second question and Undo is muted"
    why_human: "Visual button styling and focus on a real display; real keystrokes"
  - test: "Default order (02-06): three ITEMs, one SCHEDULED and not first; press 'Default order' twice"
    expected: "Sort-icon button on the right under the title; SCHEDULED card moves to top; Undo tooltip 'Undo: Default order'; second press moves nothing and Undo still names the same step"
    why_human: "Visual placement; tooltip"
  - test: "Manual drag (02-07): about 15 ITEMs; drag by the grip, drop, Esc during a drag, drop on the start slot, double-click the grip, relaunch the app"
    expected: "Grip faint, brightens on hover with move cursor; dragged card dims, translucent copy follows the pointer, thin accent line shows the slot, list auto-scrolls near the edge; drop lands on the line and Ctrl+Z restores; Esc snaps back with no step; same-slot drop does nothing; double-click on the grip does not open the ITEM PAGE; the dragged order survives relaunch"
    why_human: "Real mouse drag with capture, cursor override (assumption A4), DPI-aware pointer (A3) and the visual feedback"
  - test: "Published-build smoke (VALIDATION): run scripts/publish.ps1 then scripts/smoke-phase1.ps1 -Scenario All"
    expected: "Green. NOTE: no Phase 2 scenario exists in the smoke script (plans refer to a plan '02-08' that was never created), so this only re-checks Phase 1 behavior on the published exe; the Phase 2 flow on the self-contained build (create, archive, delete, reorder, relaunch) must be exercised by hand"
    why_human: "Self-contained published build and UI Automation need an interactive desktop"
---

# Phase 2: Backlog Core Verification Report

**Phase Goal:** As the USER, I want to capture ITEMs on the BACKLOG, see them as cards, switch them between OPEN and SCHEDULED, archive or delete them and order them by rule or by hand, so that I can keep my list of things to do, decide what to work on today, and undo my mistakes.
**Verified:** 2026-11-12T17:30:00Z
**Status:** human_needed
**Re-verification:** No, initial verification

## Summary

The phase goal is achieved in the code. Every roadmap success criterion is backed by real, wired, non-stub implementation and by passing behavioral tests, and the full gate was re-run by the verifier: `scripts/verify.ps1` finished with 0 warnings, 0 errors, "Superato!" with 381 passed, 2 skipped (both pre-existing Phase 1 theme tests), 0 failed, and `VERIFY PASSED` (exit 0). No gaps were found. The status is `human_needed` because the plans' real-keyboard, real-mouse and visual `human-check` items were never performed (executors could not) and three plan-level `backstop` truths have no test exercising them.

## Goal Achievement

### Observable Truths (roadmap Success Criteria, the contract)

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | Create with Ctrl+N / "New item": capture dialog (required Title, optional Description, Enter confirms, Esc cancels, blank rejected, cancel creates nothing); ITEM first, OPEN, Medium; minimal ITEM PAGE host opens with menu and shortcuts hidden and a Close returning to the BACKLOG; ITEM stays if closed without edits | VERIFIED | `BacklogService.Create` (blank Title throws, `Item.Create` defaults OPEN/Medium, inserts at index 0 inside one `InTransaction`, pushes history only after commit). `BacklogPageViewModel.NewItemAsync` awaits `CaptureItemDialogViewModel`, null result creates nothing, success calls `_navigator.OpenItem`. `DashboardViewModel.ShowItemPage` sets `IsMenuVisible=false` (bound in `DashboardView.xaml:33`), Ctrl+1/2/3 commands gated on `IsMenuVisible`; `CloseItemPage` returns a fresh Backlog page. `ActionRegistry` rows `Backlog.CreateItem` (Ctrl+N), `:Confirm` (Enter), `:Cancel` (Esc) feed `ActionKeyBindings`. Tests: `Create_*` (BacklogServiceTests), `CreateItemFlowTests` (incl. relaunch via reopened store), `KeyboardFlowTests` (CtrlN_Enter_Esc..., EnterWithABlankTitle_DoesNothing, CtrlShiftN_HasNoBinding, CtrlNWhileTheDialogIsOpen...), `DashboardViewModelTests` (ShowItemPage_HidesTheMenu..., CloseItemPage_...). Real keyboard and visuals: see Human Verification. |
| 2 | Every OPEN/SCHEDULED ITEM is a card (Title, Description, Status as background, Archive/Delete control, TAG and Deadline/Reminder expiry area) in persisted order; same order after relaunch; double-click on body opens ITEM, clicks on own controls do not; toggling Status switches OPEN/SCHEDULED without moving the card | VERIFIED | `BacklogPageViewModel.Refresh` reads `BacklogRepository.GetOrderedBacklog()` and reconciles `BacklogCardViewModel`s by id. `BacklogCardView.xaml`: Title/Description/Tags/Expiry areas, `Card.Toggle`, `Card.ArchiveDelete`, `MouseBinding LeftDoubleClick -> OpenCommand`; `Thumb` grip and buttons consume the click. `BacklogService.ToggleStatus` rewrites the identical ordering and only flips Status (archived refused). `Expiry.IsExpired` is the single rule. Tests: `BacklogCardViewModelTests`, `BacklogCardViewTests` (template, toggle, double-click on body vs. status button), `BacklogServiceTests` (Toggle_KeepsTheOrderingDocument..., Toggle_ChangesOnlyTheStatus), `CreateItemFlowTests` relaunch order. |
| 3 | Archive/Delete control opens a three-choice dialog; Archive removes the ITEM with ArchivedDate set without re-sorting others; Delete permanently removes an ITEM without managed files with no further confirmation; Cancel changes nothing; nothing deleted without that explicit choice | VERIFIED | `ArchiveDeleteDialogViewModel` (enum with `Cancel` first so `default` and every dismissal mean Cancel). `BacklogService.Archive` (Status ARCHIVED, ArchivedDate = today, LastModifiedDate untouched, id leaves ordering, others keep relative order, one transaction, one undo step). `BacklogService.DeletePermanently` (item and id removed in one transaction, history cleared after commit). `BacklogPageViewModel.ArchiveOrDeleteAsync` awaits the dialog before any service call. `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` enforces exactly one `DeletePermanently(` call site and the only `ItemRepository.Delete` callers. Archive is accent/focused, Delete `Style.Button.Neutral` (`ArchiveDeleteDialogView.xaml`). Tests: `ArchiveDeleteFlowTests` (ArchiveHasInitialFocus_DeleteIsNotTheAccent, Esc_CancelsTheDialog..., DeleteButton_DeletesWithoutFurtherConfirmation...), `BacklogServiceTests` Archive_*/Delete_*. |
| 4 | "Default order" reorders (SCHEDULED, expired Deadline, expired Reminder, higher Priority, ties keep current order) and dragging a card by its grip persists the new position; both survive restart | VERIFIED | `DefaultOrdering.Apply` = stable `OrderBy/ThenBy` on exactly the four spec criteria; `Priority` enum is declared Highest..Low so `(int)Priority` sorts correctly; `BacklogService.ApplyDefaultOrder` persists via `SaveCurrentOrdering` in one transaction and is a no-op (no write, no step) when already sorted. `BacklogService.MoveItem` rejects index outside 0..N-1, same-index is a no-op, otherwise one transaction and one step. `CardReorderController` (Thumb drag, `InsertionSlot.Compute`, adorner, Esc, cleanup in single `EndDrag`) wired from `BacklogPageView.xaml.cs` to `MoveItemCommand` -> `service.MoveItem`. Tests: `DefaultOrderingTests`, `DefaultOrderFlowTests` (relaunch reads the persisted order from a reopened store), `Move_*` in `BacklogServiceTests`, `CardReorderControllerTests` (drop moves as one step, Esc cancels with no step, same slot no-op, cleanup on completion and Unloaded). Persisting uses the same `SaveCurrentOrdering` path whose restart behaviour is asserted for Create and Default order. |
| 5 | Undo/redo of create, toggle, archive, default ordering and each move with Ctrl+Z, Ctrl+Y / Ctrl+Shift+Z or circular buttons (disabled when nothing to undo/redo); at least 20 steps kept; Delete empties the history; history gone after closing; a failed persist during Undo/Redo shows an error and leaves data and history as before | VERIFIED | `ChangeHistory` (capacity default 50, constructor rejects < 20, oldest dropped, push clears redo, step moves between stacks only after its delegate returns, so a throwing delegate leaves both stacks unchanged). Every `BacklogService` mutation records a whole-state `BacklogSnapshot` step restored by one `Restore` transaction. `SessionHistoryCommands` is the single command pair shared by the three page headers (`HistoryButtonsView`) and `ActionRegistry.Undo` (Ctrl+Z) / `Redo` (Ctrl+Y, Ctrl+Shift+Z); disabled when history empty, dialog open, or ITEM PAGE active; failure shows "Undo failed"/"Redo failed ... Your data is unchanged." History is an in-memory singleton (`CompositionRoot`), never persisted. `DeletePermanently` calls `history.Clear()` after commit. Tests: `ChangeHistoryTests` (Push25IntoCapacity20..., ThrowingUndo/Redo_Leaves...), `BacklogServiceTests` (FailedUndo_LeavesStoreAndStacksUnchanged_AndTheStepCanBeRetried, FailedRedo..., Delete_EmptiesBothStacks_AlsoRightAfterAnUndo), `SessionHistoryCommandsTests` (FailedUndo_ShowsOneCalmNotice, Commands_AreUnavailable_WhileTheItemPageIsOpen, History_KeepsTwentyStepsWithCapacityTwenty...), `UndoRedoFlowTests`, `HistoryButtonsViewTests`. Real Ctrl+Z/Y keystrokes: see Human Verification. |

**Score:** 5/5 roadmap success criteria verified by automated evidence. Plan-level truths: all non-backstop truths checked against the tests listed in the Spot-Checks table; 3 `backstop` (non-inferable) truths are `behavior_unverified` and routed to human (see frontmatter).

No `overrides:` exist. No deferred items: nothing identified as a gap.

### Behavior-dependent truths

State-transition and cancellation/cleanup invariants (Undo/Redo restore and rollback, Delete empties history, drag cleanup, Esc cancel, dialog completes once) all have a named passing test (listed above), so they are VERIFIED on behavioral evidence, not presence. The three exceptions are the `backstop` truths in `behavior_unverified_items`.

### Required Artifacts (Levels 1-3)

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `src/Todo2026.Core/Backlog/BacklogService.cs` | Create, ToggleStatus, Archive, DeletePermanently, ApplyDefaultOrder, MoveItem, Restore | VERIFIED | 263 lines, all in `InTransaction`, history pushed after commit; registered in `CompositionRoot` |
| `src/Todo2026.Core/Backlog/DefaultOrdering.cs`, `Expiry.cs`, `BacklogSnapshot.cs` | Pure sort, single expiry rule, snapshot records | VERIFIED | Used by service, card view model and ordering |
| `src/Todo2026.Core/History/ChangeHistory.cs` | Bounded stacks, Applied event | VERIFIED | Subscribed by `SessionHistoryCommands`, singleton in DI |
| `src/Todo2026.App/Services/DialogHost.cs`, `Views/DialogOverlay.xaml` | Modal host | VERIFIED | `DialogOverlay` is last child in `DashboardView.xaml:108`; typed templates for both dialogs |
| `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs`, `BacklogCardViewModel.cs` | Reconciled card list, commands | VERIFIED | Wired to service, dialogs, navigator, history |
| `src/Todo2026.App/Views/BacklogCardView.xaml`, `BacklogPageView.xaml` | Card, grip, toolbar, header | VERIFIED | Backlog.DefaultOrder bound to `ApplyDefaultOrderCommand`; `HistoryButtonsView` in header |
| `src/Todo2026.App/Services/PageNavigator.cs`, `ViewModels/ItemPageViewModel.cs`, `Views/ItemPageView.xaml` | Minimal ITEM PAGE host | VERIFIED | Intentionally read-only (editing is Phase 3, per roadmap) |
| `src/Todo2026.App/Services/SessionHistoryCommands.cs`, `Views/HistoryButtonsView.xaml` | Shared Undo/Redo | VERIFIED | Present on Backlog, Archive and Settings pages |
| `src/Todo2026.App/Views/Reorder/{CardReorderController,InsertionSlot,DragAdorner}.cs` | Drag reorder | VERIFIED | Created from `BacklogPageView.xaml.cs`, detached on unload |
| `src/Todo2026.Core/Actions/ActionRegistry.cs` | New rows | VERIFIED | Backlog.CreateItem(+Confirm/Cancel), EditItem.Close, OpenEditItem, ToggleStatus, ArchiveOrDelete(+3 dialog rows), ApplyDefaultOrder, MoveItem, Undo, Redo; `ActionRegistryConformanceTests` green |

### Key Link Verification

| From | To | Via | Status |
|------|----|-----|--------|
| BacklogPageViewModel | DialogHost / CaptureItemDialogViewModel | `ShowAsync` before `service.Create` | WIRED |
| BacklogPageViewModel | BacklogService | Create, ToggleStatus, Archive, DeletePermanently, ApplyDefaultOrder, MoveItem | WIRED |
| BacklogPageViewModel | PageNavigator -> DashboardViewModel | `OpenItem` -> `ItemOpenRequested` -> `ShowItemPage` | WIRED |
| DashboardViewModel | SessionHistoryCommands | `CommandsByActionId[Undo/Redo]` are the same command objects; `IsAvailable` false on ITEM PAGE | WIRED |
| BacklogService | ChangeHistory | `history.Push` after commit; `history.Clear` after Delete | WIRED |
| BacklogPageViewModel | SessionHistoryCommands.Applied | Refresh + Reveal; `Dispose` unsubscribes; page created through `ActivatorUtilities` and disposed by DASHBOARD | WIRED |
| BacklogCardViewModel | Expiry.IsExpired | Deadline/Reminder pills | WIRED |
| DefaultOrdering | Expiry.IsExpired | criteria 2 and 3 | WIRED |
| BacklogPageView.xaml.cs | CardReorderController | over `Backlog.Scroll` and `CardList`, callback -> `MoveItemCommand` | WIRED |
| MainWindow | ActionRegistry.WindowLevel | `ActionKeyBindings.Create` (no hand-written KeyBinding) | WIRED |
| CompositionRoot | BacklogService, DialogHost, PageNavigator, ChangeHistory, SessionHistoryCommands | singleton registrations (ready branch for store-backed ones); `ValidateOnBuild` true | WIRED |

### Data-Flow Trace (Level 4)

| Artifact | Data variable | Source | Real data | Status |
|----------|---------------|--------|-----------|--------|
| BacklogPageView cards | `Items` | `BacklogRepository.GetOrderedBacklog()` (LiteDB) via `Refresh()` | Yes | FLOWING |
| Card expiry pills | `HasExpiredDeadline/Reminder`, texts | `Item.Deadline/Reminder` + `Expiry.IsExpired(.., Today)` | Yes (Deadline/Reminder are only settable in Phase 3, so pills are exercised by seeded data/tests) | FLOWING |
| Card Tags | `Tags` | `Item.Tags` | Yes (empty until Phase 4 by design, area collapses) | FLOWING |
| Undo/Redo tooltips | `NextUndo/NextRedo.Description` | `ChangeHistory` | Yes | FLOWING |
| ITEM PAGE host | Title, Description | `ItemRepository.FindById(id)` in factory | Yes | FLOWING |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| Whole gate: warnings-as-errors build, all tests | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` | 0 warnings, 0 errors; Superato: 381 passed, 2 skipped, 0 failed; `VERIFY PASSED`, exit 0 | PASS |
| Undo/Redo atomic rollback | `FailedUndo_LeavesStoreAndStacksUnchanged_AndTheStepCanBeRetried`, `FailedRedo_...` (inside the run above) | pass | PASS |
| Delete empties history only after commit | `Delete_EmptiesBothStacks_AlsoRightAfterAnUndo`, `Delete_CommitsBeforeTheHistoryIsEmptied`, `FailedDelete_KeepsStoreAndHistory` | pass | PASS |
| Default order persists across restart | `DefaultOrderFlowTests` (reopens the store from disk) | pass | PASS |
| Create persists first across restart | `CreateItemFlowTests` (reopens the store) | pass | PASS |
| Single deletion path (STORE-05) | `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` | pass | PASS |
| Drag cancel/cleanup | `Esc_CancelsTheDrag_WithNoChangeAndNoStep`, `AfterCompletionOrCancel_EverythingIsRestored`, `Unloaded_DuringADrag_CleansUp` | pass | PASS |

Constraint note: the full suite was run once (the repo's own gate); individual results above are read from that run's coverage by named tests listed in the test files, not re-run per truth. The 2 skipped tests are Phase 1 theme tests (`Theme_LoadsAndInterResolves`, `IconStroke_FollowsInheritedForeground`) and are unrelated to this phase.

### Probe Execution

Step 7c: SKIPPED. No `probe-*.sh` scripts exist and the phase does not declare probes; `scripts/smoke-phase1.ps1` is a UI Automation smoke on the published exe (see Human Verification).

### Requirements Coverage

All 16 phase requirement IDs appear in the union of the plans' `requirements:` frontmatter (01: BKLG-01,03,04; 02: BKLG-03,04,17, DASH-03; 03: APP-05,06,08, BKLG-03; 04: BKLG-01,05,16; 05: BKLG-01,06,07, APP-07, STORE-05; 06: BKLG-09; 07: BKLG-10) and REQUIREMENTS.md maps exactly these 16 to Phase 2. No orphaned requirements.

| Requirement | Source Plan(s) | Description | Status | Evidence |
|-------------|----------------|-------------|--------|----------|
| BKLG-01 | 02-01, 02-04, 02-05 | Cards in persisted order | SATISFIED | Refresh from `GetOrderedBacklog`, card template, tests |
| BKLG-03 | 02-01, 02-02, 02-03 | Create from capture dialog, first, OPEN/Medium, opens ITEM PAGE | SATISFIED | `Create`, `NewItemAsync`, `CreateItemFlowTests` |
| BKLG-04 | 02-01, 02-02 | Cancel creates nothing, blank Title rejected | SATISFIED | `CaptureItemDialogViewModelTests`, `Create_BlankTitle_Throws...`, `CancelButton_...` |
| BKLG-05 | 02-04 | Toggle OPEN/SCHEDULED, position unchanged | SATISFIED | `ToggleStatus`, `Toggle_*` tests |
| BKLG-06 | 02-05 | Three-choice dialog, Archive | SATISFIED | `ArchiveDeleteDialogViewModel`, `Archive`, tests |
| BKLG-07 | 02-05 | Delete with no further confirmation (no managed files) | SATISFIED | `DeletePermanently`, `DeleteButton_DeletesWithoutFurtherConfirmation...` (managed-files choice is BKLG-08, Phase 5) |
| BKLG-09 | 02-06 | Default order | SATISFIED | `DefaultOrdering`, `ApplyDefaultOrder`, tests |
| BKLG-10 | 02-07 | Drag by grip, persisted | SATISFIED | `MoveItem`, `CardReorderController`, tests |
| BKLG-16 | 02-04 | Double-click body opens, own controls do not | SATISFIED | `LeftDoubleClick` MouseBinding, `BacklogCardViewTests`; real mouse: human |
| BKLG-17 | 02-02 | Ctrl+N, Enter, Esc | SATISFIED | Registry rows + `ActionKeyBindings`, `KeyboardFlowTests`; real keystrokes: human |
| DASH-03 | 02-02 | Menu and shortcuts hidden on ITEM PAGE | SATISFIED | `IsMenuVisible`, `DashboardViewModelTests` |
| APP-05 | 02-03 | Undo, depth >= 20, lost at close | SATISFIED | `ChangeHistory`, in-memory singleton |
| APP-06 | 02-03 | Redo | SATISFIED | same |
| APP-07 | 02-05 | Not-undoable Delete empties history | SATISFIED | `history.Clear()` after commit, tests (Save/Change Data Path/Export/Create FILE belong to later phases per the roadmap conventions) |
| APP-08 | 02-03 | Failed Undo/Redo leaves data and history, shows error | SATISFIED | `ChangeHistory` ordering + one-transaction `Restore`, tests |
| STORE-05 | 02-05 | Deletion always an explicit choice | SATISFIED | `ArchiveDeleteChoice.Cancel` default, single call site arch test |

### Anti-Patterns Found

None blocking. A scan for `TBD|FIXME|XXX|TODO|HACK|NotImplemented` in `src` and `tests` (`.cs`, `.xaml`) returned no matches. No stub patterns: handlers are real, empty-collection initialisers are overwritten by `Refresh()`. Working tree was clean.

Advisory context from `02-REVIEW.md` (5 warnings, 5 info, all still `open` in `02-REVIEW-DISPOSITION.md`, no critical), not must-haves and not gaps:
- WR-01 page subscribes to the singleton history before its first `Refresh`; WR-02 a failing view refresh after a committed Undo/Redo is reported as "Your data is unchanged"; WR-03/WR-04 drag controller edge cases (list changing under a drag, `BeginDrag` not exception-safe); WR-05 unguarded `Refresh` after a failed write can produce a second, technical notice.
- IN-01..IN-05: misleading comment, test-only constructor overloads in production code, focus ring layout shift, Esc-cancel only partly exercised, un-restorable step could block the Undo stack.
These are recommended for triage in a follow-up; none contradicts a success criterion.

### Other observations

1. **WARNING, validation gap (no goal impact):** plans 02-01..02-05 and `02-VALIDATION.md` rely on "plan 02-08 smoke scenarios" / new scenarios in `smoke-phase1.ps1`. No plan 02-08 exists and `scripts/smoke-phase1.ps1` still lists only Phase 1 scenarios (Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable). The Phase 2 flow has therefore never run against the published self-contained exe; the in-process WPF tests cover the real composition but not real input or the published build. Included as a human verification item.
2. **INFO, MVP guard:** the ROADMAP goal reads "As the USER, I want ..." while the verifier's user-story regex expects "As a ...". This is the project's established convention (Phase 1 uses the same wording), so verification proceeded on the goal-backward success criteria; the `[outcome]` clause (keep the list, decide what to work on today, undo mistakes) is covered by criteria 1-5.
3. **INFO, spec write-back:** each SUMMARY lists "Decisions needing spec update" (e.g. dialog Surfaces in the Action Registry, `MouseBinding` allowed in XAML for pointer gestures). Per the orchestrator brief these await a spec diff and are not verification failures. `.specs/` was not edited by this verification.

### Gaps Summary

No gaps. All five roadmap success criteria and all 16 requirement IDs are implemented, wired, data-flowing and covered by passing behavioral tests; the gate (`verify.ps1`) passes on the current tree. Remaining work before declaring the phase fully accepted is human: the real-keyboard, real-mouse and visual checks listed in the frontmatter, the three backstop truths, and a manual (or newly scripted) pass of the Phase 2 flow on the published build.

---

_Verified: 2026-11-12T17:30:00Z_
_Verifier: Claude (gsd-verifier)_
