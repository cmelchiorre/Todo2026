---
phase: 02-backlog-core
verified: 2026-11-15T15:00:00Z
status: human_needed
score: 12/12 must-have groups verified (5/5 roadmap success criteria + 7/7 gap-closure plan truth groups); 16/16 requirement IDs accounted for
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
  - ".planning/phases/02-backlog-core/02-08-PLAN.md"
  - ".planning/phases/02-backlog-core/02-08-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-09-PLAN.md"
  - ".planning/phases/02-backlog-core/02-09-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-10-PLAN.md"
  - ".planning/phases/02-backlog-core/02-10-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-11-PLAN.md"
  - ".planning/phases/02-backlog-core/02-11-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-12-PLAN.md"
  - ".planning/phases/02-backlog-core/02-12-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-13-PLAN.md"
  - ".planning/phases/02-backlog-core/02-13-SUMMARY.md"
  - ".planning/phases/02-backlog-core/02-14-PLAN.md"
  - ".planning/phases/02-backlog-core/02-14-SUMMARY.md"
  - "scripts/smoke-phase1.ps1"
  - "src/Todo2026.App/CompositionRoot.cs"
  - "src/Todo2026.App/Resources/Styles/Inputs.xaml"
  - "src/Todo2026.App/Resources/Styles/Navigation.xaml"
  - "src/Todo2026.App/Services/DialogHost.cs"
  - "src/Todo2026.App/Services/SessionHistoryCommands.cs"
  - "src/Todo2026.App/ViewModels/BacklogCardViewModel.cs"
  - "src/Todo2026.App/ViewModels/BacklogPageViewModel.cs"
  - "src/Todo2026.App/ViewModels/DashboardViewModel.cs"
  - "src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs"
  - "src/Todo2026.App/Views/BacklogCardView.xaml"
  - "src/Todo2026.App/Views/BacklogPageView.xaml"
  - "src/Todo2026.App/Views/DashboardView.xaml"
  - "src/Todo2026.App/Views/DialogOverlay.xaml"
  - "src/Todo2026.App/Views/DialogOverlay.xaml.cs"
  - "src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml"
  - "src/Todo2026.App/Views/Reorder/CardReorderController.cs"
  - "src/Todo2026.Core/Actions/ActionRegistry.cs"
  - "src/Todo2026.Core/Backlog/BacklogService.cs"
  - "src/Todo2026.Core/Backlog/DefaultOrdering.cs"
  - "src/Todo2026.Core/Backlog/Expiry.cs"
  - "src/Todo2026.Core/History/ChangeHistory.cs"
  - "src/Todo2026.Core/History/HistoryConfirmation.cs"
  - "src/Todo2026.Core/History/HistoryStep.cs"
covered_digest: "v4:sha256:371a92883944f2982be37330ac6accb1682ae06a8913a5fda86b71f0559eb503"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: human_needed
  previous_score: "5/5 roadmap success criteria; 3 backstop truths and visual/real-input checks routed to human"
  gaps_closed:
    - "UAT gap 1: Tab inside a dialog visited the dialog panel (plan 02-08, DialogOverlay content host Focusable=False)"
    - "UAT gap 2: focus did not return to New item after Esc (plan 02-08, one deferred ContextIdle restore with page fallback)"
    - "UAT gap 3: menu highlight padding and double outline (plan 02-09, Style.FocusVisual.NavItem); input focus layout shift IN-03"
    - "Approved change: Undo/Redo confirmation before removing an ITEM/TAG (02-12) and for steps made on another page (02-13)"
    - "Review WR-01, WR-02, WR-03, WR-04, WR-05, IN-01 (plans 02-10, 02-11)"
    - "Missing Phase 2 smoke scenarios on the published exe (plan 02-14), now run by the USER: 13/13 passed"
    - "Backstop truths of 02-01, 02-02, 02-03 (UAT tests 10, 11, 12, all pass)"
  gaps_remaining: []
  regressions: []
human_verification:
  - test: "Menu highlight and keyboard focus ring (plan 02-09): in the Debug or published build click Backlog, Archive, Settings in the menu, press Ctrl+1/2/3, then Tab onto a menu entry"
    expected: "The accent highlight fills the whole entry with visible padding (16 DIPs left/right, 8 top/bottom) around icon and label; a mouse click or Ctrl+1/2/3 shows no second outline; a Tab focus shows one rounded accent ring exactly on the entry bounds; icon and label do not move when focus arrives"
    why_human: "Visual look of a highlight and ring; tests assert the template and style (FocusVisualTests) but not how it renders on a real display"
  - test: "Display scaling check of the BACKLOG and ARCHIVE pages at 100 %, 150 % and 200 %"
    expected: "Cards, header, toolbar row, dialogs and the drag grip keep their proportions and are not clipped; text is crisp; the card list scrolls normally"
    why_human: "Per-monitor DPI rendering cannot be judged by an in-process test; only the 200 % case has been exercised (smoke run), 100 % and 150 % have not"
  - test: "Manual look at the drag feedback (plan 02-07): about 15 ITEMs, drag a card by its grip near the list edge"
    expected: "Dragged card dims, a translucent copy follows the pointer, a thin accent line marks the slot, the list auto-scrolls near the edge, the move cursor shows, everything is gone after drop or Esc"
    why_human: "Visual and motion quality of the feedback; the behavior (drop, Esc, no step) is covered by the 02-14 Reorder smoke scenario run by the USER, not the look"
---

# Phase 2: Backlog Core Verification Report

**Phase Goal:** As the USER, I want to capture ITEMs on the BACKLOG, see them as cards, switch them between OPEN and SCHEDULED, archive or delete them and order them by rule or by hand, so that I can keep my list of things to do, decide what to work on today, and undo my mistakes.
**Verified:** 2026-11-15T15:00:00Z
**Status:** human_needed
**Re-verification:** Yes, after the gap-closure plans 02-08..02-14 (the previous report of 2026-11-12 was regenerated, not appended)

## Summary

The phase goal is achieved in the code. The five roadmap success criteria and all 16 requirement IDs are backed by real, wired implementations that I read myself, not taken from the SUMMARYs. The verifier re-ran the repo gate: `scripts/verify.ps1` finished with 0 warnings, 0 errors, 443 passed, 2 skipped (Phase 1 theme tests `Theme_LoadsAndInterResolves` and `IconStroke_FollowsInheritedForeground`), 0 failed, `VERIFY PASSED`. The USER's run of `smoke-phase1.ps1 -Scenario All` on the published exe (13 scenarios, real keyboard and mouse) passed. The earlier UAT issue (dialog Tab stop, focus return, menu highlight) and the approved Undo/Redo confirmation change are implemented and tested. No gap was found. The status is `human_needed` only because three visual items were never judged by a human.

## Goal Achievement

### Observable Truths (roadmap Success Criteria, the contract)

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | Create with Ctrl+N / "New item": capture dialog (required Title, optional Description, Enter confirms, Esc cancels, blank rejected, cancel creates nothing); ITEM first, OPEN, Medium; minimal ITEM PAGE host opens with menu and shortcuts hidden and a Close returning to the BACKLOG; ITEM stays if closed without edits | VERIFIED | `BacklogService.Create` (blank Title throws, `Item.Create` defaults, inserted at index 0 in one `InTransaction`, history pushed after commit). `CaptureItemDialogViewModel.CanCreate` rejects whitespace; line breaks become spaces (spec step 3). `BacklogPageViewModel.NewItemAsync` awaits the dialog, null creates nothing, then `_navigator.OpenItem` (guarded: failure keeps the ITEM and shows "The ITEM could not be opened"). `DashboardViewModel.ShowItemPage` sets `IsMenuVisible=false` and Ctrl+1/2/3 commands require `IsMenuVisible`; `CloseItemPage` returns a fresh BACKLOG page. `ActionRegistry` rows `Backlog.CreateItem` (Ctrl+N), `:Confirm` (Enter), `:Cancel` (Esc). Tests in the 443-test green run: `CreateItemFlowTests`, `KeyboardFlowTests`, `BacklogServiceTests`, `DashboardViewModelTests`. Real input: smoke `CreateItem` (USER run, passed) and UAT tests 1, 2 (after fix), 12. |
| 2 | Every OPEN/SCHEDULED ITEM is a card (Title, Description, Status as background, Archive/Delete control, TAG and expiry area) in persisted order; same order after relaunch; double-click body opens ITEM, own controls do not; toggling Status switches OPEN/SCHEDULED without moving the card | VERIFIED | `BacklogPageViewModel.Refresh` reconciles card VMs against `BacklogRepository.GetOrderedBacklog()` (move/insert/remove, never rebuilt). `BacklogCardView.xaml` has Title, Description, `Card.Tags` and `Card.Expiry` areas, `Card.Toggle`, `Card.ArchiveDelete`, `MouseBinding LeftDoubleClick -> OpenCommand`; the grip `Thumb` and buttons consume their own clicks. `BacklogService.ToggleStatus` rewrites the identical ordering and flips only Status (archived refused). `Expiry.IsExpired` is the one expiry rule. Tests: `BacklogCardViewModelTests`, `BacklogCardViewTests`, `CreateItemFlowTests` (relaunch from a reopened store), `Toggle_*`. Smoke `Persistence` (USER run) re-checks the relaunch order on the published exe. UAT 4, 5 pass. |
| 3 | Archive/Delete control opens a three-choice dialog; Archive removes the ITEM with ArchivedDate set without re-sorting; Delete permanently removes an ITEM without managed files with no further confirmation; Cancel changes nothing; nothing deleted without that explicit choice | VERIFIED | `BacklogService.Archive` (Status ARCHIVED, `ArchivedDate = Today()`, LastModifiedDate untouched, id leaves ordering, others keep relative order, one transaction, one step). `DeletePermanently` removes record and id in one transaction, `history.Clear()` after commit. `ArchiveOrDeleteAsync` awaits the dialog before any service call; only `ArchiveDeleteChoice.Delete` reaches `DeletePermanently`. I confirmed by grep: `DeletePermanently(` is called from exactly one place (`BacklogPageViewModel.cs:248`) and `ItemRepository.Delete` only from `BacklogService`; `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` enforces both. Smoke `ArchiveDelete` (USER run) re-checked archive-middle/Undo/Delete on the published exe. UAT 6 pass. |
| 4 | "Default order" reorders (SCHEDULED, expired Deadline, expired Reminder, higher Priority, ties keep current order) and dragging a card by its grip persists the new position; both survive restart | VERIFIED | `DefaultOrdering.Apply` is a stable `OrderBy/ThenBy` on exactly the four criteria; `BacklogService.ApplyDefaultOrder` persists in one transaction and is a no-op (no write, no step) when already sorted. `MoveItem` rejects an index outside 0..N-1, same index is a no-op, else one transaction and one step. `CardReorderController` (Thumb drag, id-based source index at drop, single `EndDrag` exit, `CancelActiveDrag` on list change/dialog/failure) is wired from `BacklogPageView.xaml.cs` to `MoveItemCommand`, which writes nothing while a dialog is open. Tests: `DefaultOrderingTests`, `DefaultOrderFlowTests` (reopened store), `Move_*`, `CardReorderControllerTests`. Smoke `Ordering` and `Reorder` (USER run) re-checked the order after relaunch and the drag on the published exe with a real mouse. UAT 7, 8 pass. |
| 5 | Undo/redo of create, toggle, archive, default ordering and each move with Ctrl+Z, Ctrl+Y / Ctrl+Shift+Z or circular buttons (disabled when nothing); at least 20 steps; Delete empties the history; history gone after closing; failed persist during Undo/Redo shows an error and leaves data and history as before | VERIFIED | `ChangeHistory` (capacity default 50, constructor rejects < 20, oldest dropped, push clears redo; `Undo()`/`Redo()` move the step only after its delegate returned, so a throwing restore leaves both stacks unchanged). Every `BacklogService` mutation records a whole-state snapshot step restored by one `Restore` transaction. `SessionHistoryCommands` is the single command pair bound by the header buttons and by `ActionRegistry.Undo` (Ctrl+Z) / `Redo` (Ctrl+Y, Ctrl+Shift+Z), unavailable behind a dialog or on the ITEM PAGE; a failed restore shows "Undo failed"/"Redo failed ... Your data is unchanged." The history is an in-memory singleton, never persisted. Approved change (flows 1b): `HistoryConfirmation.IsRequired` asks before an Undo that removes an ITEM/TAG or a step made on another page; the named-step guard (`ReferenceEquals(NextUndo, step)`) makes only the confirmed step run. Tests: `ChangeHistoryTests`, `BacklogServiceTests` (failed Undo/Redo rollback, Delete empties both stacks), `SessionHistoryCommandsTests` (confirmed Undo, history changed or emptied while the dialog was open, ITEM PAGE and open dialog disable both commands, shortcuts open the same confirmation), `HistoryConfirmationTests`. Smoke `UndoRedo` (USER run) re-checked it with real keys. UAT 3, 11 pass. |

### Gap-closure plan truths (02-08..02-14), each read in code and checked against its tests

| # | Truth group | Status | Evidence |
|---|-------------|--------|----------|
| 6 | 02-08: Tab inside a dialog never stops on a container; focus returns to the invoker (New item) after Esc, also when the invoker is still disabled; page host never takes focus | VERIFIED | `DialogOverlay.xaml:26` and `DashboardView.xaml:103` host content in `ContentControl Focusable="False"`. `DialogOverlay.xaml.cs` remembers the invoker only if it is a real tab-stop control, restores once at `ContextIdle` (after the async command's `CanExecute` requery), skips the restore while another dialog is open, and falls back to the first focusable control of the page. Tests `DialogOverlayTests`, `DialogHostTests`; smoke `CreateItem` re-checked Tab cycle and Esc focus with real input (USER run, passed). |
| 7 | 02-09: menu highlight fills the entry with padding, keyboard-only focus ring; inputs keep a constant border | VERIFIED (visual part to human) | `Navigation.xaml` defines `Style.FocusVisual.NavItem` and the entry style references it; `Inputs.xaml:23` uses a constant `Brushes.Transparent` border. `FocusVisualTests` assert the template/style. The rendered look is routed to human verification. |
| 8 | 02-10: honest failure notices (list refresh failing after a committed Undo/Redo, after a write; ITEM PAGE opening failing), page subscribes to the history only after its first refresh | VERIFIED | `BacklogPageViewModel` constructor subscribes after `Refresh()` (line 46); every post-write and post-Undo refresh goes through `TryRefresh(dataChanged)`; `SessionHistoryCommands.ForwardApplied` isolates each `Applied` subscriber and reports `ShowRefreshFailed`, so a throwing view never reaches the "Undo failed / Your data is unchanged" catch. Tests `BacklogPageViewModelTests`, `SessionHistoryCommandsTests`, `NotificationCenterTests`. |
| 9 | 02-11: a drag ends safely on list change, dialog open or failure; no write behind a dialog | VERIFIED | `CardReorderController`: `OnListChanged -> CancelActiveDrag`, drag object assigned before any state is applied and every piece recorded as applied so `EndDrag` removes exactly what exists, `UpdateFeedbackOrCancel` routes pointer/timer failures through the cleanup; `DialogOverlay` releases a foreign mouse capture when a dialog opens; `MoveItem` returns early when `_dialogs.IsOpen`. `CardReorderControllerTests`; smoke `Reorder` (Esc and Ctrl+N during a captured drag) passed in the USER run. |
| 10 | 02-12: Undo/Redo confirmation before removing an ITEM or TAG | VERIFIED | `BacklogService.Create` records `UndoRemoves = RemovedEntity(Item, Shorten(title))`; `ExecuteUndoAsync` shows `ConfirmationDialogViewModel("Undo?", msg, "Undo")` before `_history.Undo()`; Cancel, Esc and dismissal complete with `false`; Undo button has initial focus (`ConfirmationDialogView`), dialog-local Esc binding. Steps that remove nothing run at once. Text matches the spec example and ui-ux-specs §2.1. Tests `SessionHistoryCommandsTests`, `HistoryConfirmationTests`. |
| 11 | 02-13: confirmation for steps made on another page; only the named step runs; nothing on the ITEM PAGE or behind a dialog | VERIFIED | `DashboardViewModel.OnActivePageChanged` sets `SessionHistory.ActivePage` (Backlog/Archive/Settings, null on the ITEM PAGE); `BacklogService.Record` stamps `OriginPage = SessionPage.Backlog`; `HistoryConfirmation.IsRequired` compares origin and active page; `ConfirmationMessage` names the page; Execute-time guards re-check `IsAvailable`, `_dialogs.IsOpen`, and `ReferenceEquals` after the await. History is never cleared on navigation. Tests `SessionHistoryCommandsTests` (`HistoryChangedWhileTheDialogWasOpen_...`, `OnTheItemPage_...`, `Commands_AreDisabled_WhileADialogIsOpen`). |
| 12 | 02-14: thirteen smoke scenarios on the published exe, sandboxed, real input only to the foreground Todo2026 window | VERIFIED | `scripts/smoke-phase1.ps1` defines the 7 Phase 1 scenarios plus `CreateItem` (line 881), `ArchiveDelete` (937), `Ordering` (969), `Reorder` (993), `UndoRedo` (1056), `Persistence` (1125) and runs `All` ending with `SMOKE PASSED`. The USER's authoritative run on 2026-11-15 passed all 13 (recorded in 02-14-SUMMARY and given by the orchestrator). I did not run the script (it injects input). |

**Score:** 12/12 must-have groups verified. No override applied. The three `backstop` truths of the first verification (window closed with the dialog open, rapid mixed operations, failed Create notice) were exercised by the USER in UAT tests 10, 11, 12 (all pass); the 02-14 `backstop` truth (USER run of the full smoke) is attested by the USER's run.

### Required Artifacts (Levels 1-4)

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `src/Todo2026.Core/Backlog/BacklogService.cs` | Create, ToggleStatus, Archive, DeletePermanently, ApplyDefaultOrder, MoveItem, Restore | VERIFIED | 269 lines, all writes in `InTransaction`, history pushed after commit, `OriginPage`/`UndoRemoves` stamped |
| `src/Todo2026.Core/Backlog/DefaultOrdering.cs`, `Expiry.cs` | Pure sort, single expiry rule | VERIFIED | used by service, card VM, ordering |
| `src/Todo2026.Core/History/{ChangeHistory,HistoryStep,HistoryConfirmation}.cs` | Bounded stacks, step metadata, confirmation rule | VERIFIED | consumed by `SessionHistoryCommands` and `BacklogService` |
| `src/Todo2026.App/Services/{DialogHost,SessionHistoryCommands}.cs` | Modal host, shared Undo/Redo | VERIFIED | singletons in `CompositionRoot`; commands shared by buttons and shortcuts |
| `ViewModels/{BacklogPageViewModel,BacklogCardViewModel,DashboardViewModel}.cs` | Reconciled list, commands, page state | VERIFIED | wired to service, dialogs, navigator, history |
| `ViewModels/Dialogs/ConfirmationDialogViewModel.cs`, `Views/Dialogs/ConfirmationDialogView.xaml` | Reusable confirmation | VERIFIED | typed template in `DialogOverlay.xaml`, used by `SessionHistoryCommands` |
| `Views/{BacklogCardView,BacklogPageView,DialogOverlay,DashboardView}.xaml(.cs)` | Card, page, modal host, shell | VERIFIED | grip, toggle, archive/delete, default order, history buttons present; `Focusable=False` hosts |
| `Views/Reorder/CardReorderController.cs` | Drag reorder with single exit | VERIFIED | created from `BacklogPageView.xaml.cs`, detached on unload |
| `src/Todo2026.Core/Actions/ActionRegistry.cs` | Rows for every Phase 2 action | VERIFIED | `ActionRegistryConformanceTests` green |
| `scripts/smoke-phase1.ps1` | 13 scenarios | VERIFIED | all six Phase 2 scenarios defined |

### Key Link Verification

| From | To | Via | Status |
|------|----|-----|--------|
| BacklogPageViewModel | DialogHost / dialogs | `ShowAsync` before every service call | WIRED |
| BacklogPageViewModel | BacklogService | Create, ToggleStatus, Archive, DeletePermanently, ApplyDefaultOrder, MoveItem | WIRED |
| BacklogPageViewModel | PageNavigator -> DashboardViewModel | `OpenItem` -> `ItemOpenRequested` -> `ShowItemPage` | WIRED |
| DashboardViewModel | SessionHistoryCommands | same command objects in `CommandsByActionId`; `IsAvailable` and `ActivePage` set on page change | WIRED |
| SessionHistoryCommands | DialogHost / ConfirmationDialogViewModel | `ShowAsync` before `_history.Undo/Redo` when `HistoryConfirmation.IsRequired` | WIRED |
| BacklogService | ChangeHistory | `history.Push` after commit, `history.Clear` after Delete | WIRED |
| ChangeHistory.Applied | BacklogPageViewModel | forwarded per subscriber by `SessionHistoryCommands`, `TryRefresh` then `Reveal` | WIRED |
| BacklogPageView.xaml.cs | CardReorderController | callback -> `MoveItemCommand` -> `BacklogService.MoveItem` | WIRED |
| DialogOverlay | CardReorderController | opening a dialog releases the capture, the grip Thumb cancels its drag | WIRED |
| DialogOverlay | DashboardView page host | `FallbackFocusTarget` and non-focusable `ContentControl` | WIRED |
| MainWindow | ActionRegistry.WindowLevel | `ActionKeyBindings` (no hand-written KeyBinding) | WIRED |
| smoke script | card/dialog automation ids | `Card.Grip`, `Card.Toggle`, `Card.ArchiveDelete`, `ConfirmDialog.*` exist in XAML | WIRED |

### Data-Flow Trace (Level 4)

| Artifact | Data variable | Source | Real data | Status |
|----------|---------------|--------|-----------|--------|
| BacklogPageView cards | `Items` | `BacklogRepository.GetOrderedBacklog()` (LiteDB) via `Refresh()` | Yes | FLOWING |
| Card expiry pills | `HasExpiredDeadline/Reminder` | `Item.Deadline/Reminder` + `Expiry.IsExpired(.., Today)` | Yes (settable only from Phase 3; exercised by tests/seeded data) | FLOWING |
| Card Tags | `Tags` | `Item.Tags` | Yes (empty until Phase 4 by design, area collapses) | FLOWING |
| Undo/Redo tooltips and confirmation text | `NextUndo/NextRedo.Description`, `OriginPage`, `UndoRemoves` | `ChangeHistory` steps built by `BacklogService` | Yes | FLOWING |
| ITEM PAGE host | Title, Description | `ItemRepository.FindById(id)` in the factory | Yes | FLOWING |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| Whole gate: warnings-as-errors build + all tests | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` | 0 warnings, 0 errors; 443 passed, 2 skipped, 0 failed; `VERIFY PASSED` (run once by the verifier, working tree stayed clean) | PASS |
| Single deletion path (STORE-05) | grep `DeletePermanently(` in `src` + `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` (in the run above) | one call site in `BacklogPageViewModel.cs:248`; test green | PASS |
| No debt markers in modified code | grep `TBD\|FIXME\|XXX` (and `TODO\|HACK\|NotImplemented`) in `src`, `tests`, `scripts` | no matches | PASS |
| Published-exe smoke, 13 scenarios | `smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All` | Not run by the verifier (input-injecting); USER run 2026-11-15 reported `SMOKE PASSED`; the six Phase 2 scenarios are present in the script | PASS (attested) |

Constraint note: the full suite was run exactly once; named tests were located by reading the test files, not re-run per truth.

### Probe Execution

Step 7c: SKIPPED. No `probe-*.sh` scripts exist and no plan declares probes; the equivalent is `smoke-phase1.ps1`, not run here by instruction.

### Requirements Coverage

All 16 IDs of the phase appear in the union of the plans' `requirements:` frontmatter, and REQUIREMENTS.md maps exactly these 16 to Phase 2 (verified by grep; BKLG-02 is Phase 1, BKLG-08 is Phase 5, BKLG-11..15 are Phase 4). No orphaned requirement. Note: the checkboxes and "Pending" status in REQUIREMENTS.md are not yet updated for these IDs; that is a tracking step for phase completion, not an implementation gap.

| Requirement | Source Plan(s) | Description | Status | Evidence |
|-------------|----------------|-------------|--------|----------|
| BKLG-01 | 02-01, 02-04, 02-05, 02-14 | Cards in persisted order | SATISFIED | `Refresh` from `GetOrderedBacklog`, card template, `Persistence` smoke |
| BKLG-03 | 02-01, 02-02, 02-03 | Create from capture dialog, first, OPEN/Medium, opens ITEM PAGE | SATISFIED | `Create`, `NewItemAsync`, `CreateItemFlowTests`, smoke `CreateItem` |
| BKLG-04 | 02-01, 02-02 | Cancel creates nothing, blank Title rejected | SATISFIED | `CanCreate`, `Create_BlankTitle_Throws`, dialog tests |
| BKLG-05 | 02-04 | Toggle OPEN/SCHEDULED, position unchanged | SATISFIED | `ToggleStatus`, `Toggle_*` tests |
| BKLG-06 | 02-05 | Three-choice dialog, Archive | SATISFIED | `ArchiveDeleteDialogViewModel`, `Archive`; the ITEM stays in the store as ARCHIVED, the ARCHIVE PAGE listing itself belongs to Phase 6 |
| BKLG-07 | 02-05 | Delete with no further confirmation (no managed files) | SATISFIED | `DeletePermanently`, `ArchiveDeleteFlowTests`, smoke `ArchiveDelete` |
| BKLG-09 | 02-06 | Default order | SATISFIED | `DefaultOrdering`, `ApplyDefaultOrder`, `DefaultOrderFlowTests`, smoke `Ordering` |
| BKLG-10 | 02-07, 02-11 | Drag by grip, persisted | SATISFIED | `MoveItem`, `CardReorderController`, smoke `Reorder` |
| BKLG-16 | 02-04 | Double-click body opens, own controls do not | SATISFIED | `LeftDoubleClick` MouseBinding, `BacklogCardViewTests`, UAT 5 |
| BKLG-17 | 02-02, 02-08 | Ctrl+N, Enter, Esc | SATISFIED | registry rows + `ActionKeyBindings`, `KeyboardFlowTests`, smoke `CreateItem` |
| DASH-03 | 02-02 | Menu and shortcuts hidden on ITEM PAGE | SATISFIED | `IsMenuVisible`, `DashboardViewModelTests`, smoke `CreateItem` (Nav.Backlog absent) |
| APP-05 | 02-03, 02-12, 02-13 | Undo, depth >= 20, lost at close | SATISFIED | `ChangeHistory`, in-memory singleton, `UndoRedo` smoke |
| APP-06 | 02-03 | Redo | SATISFIED | same |
| APP-07 | 02-05 | Not-undoable changes empty the history | SATISFIED | `history.Clear()` after Delete commit (Save ITEM, Change Data Path, Export, Create FILE belong to later phases) |
| APP-08 | 02-03, 02-10, 02-12 | Failed Undo/Redo leaves data and history, shows error | SATISFIED | step moves only after the delegate returns; one-transaction `Restore`; retry asks again |
| STORE-05 | 02-05 | Deletion always an explicit choice | SATISFIED | `ArchiveDeleteChoice.Cancel` default, single call site, arch test |

### Anti-Patterns Found

None blocking. No `TBD/FIXME/XXX/TODO/HACK/NotImplemented` in `src`, `tests` or `scripts`. No stub handlers; empty-collection initialisers are filled by `Refresh()`.

Non-blocking items carried by decision (none contradicts a success criterion):

| Item | Disposition | Impact |
|------|-------------|--------|
| WR-06, IN-06, IN-07 | deferred to Phase 6 hardening (assistant decision, USER delegated) | only reachable on a store failure; advisory |
| IN-02, IN-05 | deferred by the USER | test-only constructor overloads; an un-restorable step could block the Undo stack, needs a spec decision |
| IN-04 | open | unit tests for the Esc-cancel drag are synthetic; the real path was covered by the USER's published-exe smoke `Reorder` scenario |
| Security N1 | accepted (02-SECURITY.md: SECURED, 52/52) | raw exception text in some notices, same class as the accepted Phase 1 risk |

### Other observations

1. **WARNING, spec write-back pending (no goal impact):** the plan SUMMARYs list "Decisions needing spec update" that are not yet in `.specs/` (system-use-cases 1.53, ui-ux-specs 1.16 hold only the earlier recorded decisions). By grep I found no spec text for: the "The list could not be refreshed" notice (02-10), the drag-ends-on-list-change/dialog rule (02-11), the "confirm runs only if the named step is still next" sentence and cross-page text (02-13), the dialog invoker/focus-return rule (02-08), and the §2.2 highlight/ring rule (02-09). Per CLAUDE.md these need the USER's confirmation of a diff before being recorded; they are not implementation defects.
2. **INFO, product concern outside Phase 2's goal:** the first window opens oversized (DPI 96, 5120x3200 physical, partly off-screen) when the pointer is on the secondary 4K monitor at launch; recorded in STATE.md, the smoke harness works around it. No Phase 2 success criterion requires it; track for Phase 6 polish or a gap plan.
3. **INFO, test stability:** the WPF tests can flake on focus when the desktop is in use; my single gate run was green (443/0/2).
4. **INFO, MVP guard:** the ROADMAP goal reads "As the USER, I want ..." (the project's established convention, same as Phase 1), so verification used the five success criteria; their `[outcome]` clause (keep the list, decide what to work on today, undo mistakes) is covered by criteria 1-5.

### Human Verification Required

Three items that only a human can judge (frontmatter `human_verification`), none performed so far:

1. **Menu highlight and keyboard focus ring (02-09):** visual padding of the active entry and the single rounded ring; confirm there is no second outline after a click or Ctrl+1/2/3 and that icon and label do not shift on Tab focus.
2. **Scaling at 100 %, 150 % and 200 %** for the BACKLOG and ARCHIVE pages (only 200 % was exercised through the smoke run).
3. **Look of the drag feedback (02-07):** dimmed source, translucent copy, accent insertion line, auto-scroll, move cursor.

### Gaps Summary

No gaps. All five roadmap success criteria, the seven gap-closure plan truth groups and all 16 requirement IDs are implemented, wired, data-flowing and backed by passing behavioral tests (gate run by the verifier) and by the USER's real-input runs (UAT and the 13-scenario smoke on the published exe). The earlier UAT issue and the approved Undo/Redo confirmation change are closed in code. What remains is human judgment of three visual items and the USER's confirmation of the pending spec write-backs.

---

_Verified: 2026-11-15T15:00:00Z_
_Verifier: Claude (gsd-verifier)_
