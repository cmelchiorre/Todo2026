---
phase: 02-backlog-core
verified: 2026-11-15T17:00:00Z
status: passed
score: 13/13 must-have groups verified (5/5 roadmap success criteria + 8/8 gap-closure plan truth groups); 16/16 requirement IDs accounted for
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
  - ".planning/phases/02-backlog-core/02-15-PLAN.md"
  - ".planning/phases/02-backlog-core/02-15-SUMMARY.md"
  - "scripts/smoke-phase1.ps1"
  - "src/Todo2026.App/CompositionRoot.cs"
  - "src/Todo2026.App/Resources/Styles/Buttons.xaml"
  - "src/Todo2026.App/Resources/Styles/Inputs.xaml"
  - "src/Todo2026.App/Resources/Styles/Navigation.xaml"
  - "src/Todo2026.App/Resources/Styles/Page.xaml"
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
  - "tests/Todo2026.Tests/TabStopTests.cs"
covered_digest: "v4:sha256:5887c354d73883d0807db53ce6a324d5d59a1ef4f8866362d2ce1882746390e0"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: human_needed
  previous_score: "12/12 must-have groups; 3 visual human_verification items open"
  gaps_closed:
    - "Cosmetic UAT issue (Check 1 step 3): dotted focus rectangle on the page area and container Tab stops (plan 02-15); re-checked by the USER, pass"
    - "human_verification 1 (menu highlight and focus ring): performed by the USER 2026-11-15, pass"
    - "human_verification 2 (BACKLOG and ARCHIVE at 100/150/200 % scaling): performed by the USER 2026-11-15, pass"
    - "human_verification 3 (drag feedback): performed by the USER 2026-11-15, pass"
  gaps_remaining: []
  regressions: []
---

# Phase 2: Backlog Core Verification Report

**Phase Goal:** As the USER, I want to capture ITEMs on the BACKLOG, see them as cards, switch them between OPEN and SCHEDULED, archive or delete them and order them by rule or by hand, so that I can keep my list of things to do, decide what to work on today, and undo my mistakes.
**Verified:** 2026-11-15T17:00:00Z
**Status:** passed
**Re-verification:** Yes. The previous report (`human_needed`, 12/12) was made stale by plan 02-15; this report is regenerated, not appended.

## Summary

The phase goal is achieved in the code. Delta since the previous report: plan 02-15 (commits 8b0a691 RED test, 82efb01 GREEN fix) and the USER's performance of the three visual checks (all pass, the one cosmetic issue found was fixed by 02-15 and re-checked by the USER: pass). I read the 02-15 diff myself (`git diff de2400d~1..HEAD -- src tests`): it adds 9 lines to 6 XAML files and one test file, nothing else. It sets `Focusable="False"` on four `ItemsControl`s (menu, notices, card list, card TAG list) and `FocusVisualStyle = null` on `Style.IconButton.Circular`, `Style.Input.Text`, `Style.Input.ReadOnly`, whose templates already draw their own indicator (`Ring` shown on `IsKeyboardFocused` in `Buttons.xaml`, accent border trigger in `Inputs.xaml`/`Page.xaml`). No C#, view model, service, registry or command changed. The gate `scripts/verify.ps1` was run once by me: 0 warnings, 0 errors, 447 passed, 0 failed, 2 skipped (the two Phase 1 theme tests), `VERIFY PASSED`. No gap found; nothing new needs a human. Status `passed`.

## Goal Achievement

### Observable Truths (roadmap Success Criteria, the contract)

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | Create with Ctrl+N / "New item": capture dialog (required Title, optional Description, Enter confirms, Esc cancels, blank rejected, cancel creates nothing); ITEM first, OPEN, Medium; minimal ITEM PAGE host opens with menu and shortcuts hidden and a Close returning to the BACKLOG; ITEM stays if closed without edits | VERIFIED | `BacklogService.Create` (blank Title throws, `Item.Create` defaults, inserted at index 0 in one `InTransaction`, history pushed after commit); `CaptureItemDialogViewModel.CanCreate` rejects whitespace; `BacklogPageViewModel.NewItemAsync` awaits the dialog, null creates nothing, then `_navigator.OpenItem` (failure keeps the ITEM and shows a notice); `DashboardViewModel.ShowItemPage` sets `IsMenuVisible=false`, Ctrl+1/2/3 require `IsMenuVisible`; `ActionRegistry` rows `Backlog.CreateItem` (Ctrl+N), `:Confirm` (Enter), `:Cancel` (Esc). Tests in the green 447-test run: `CreateItemFlowTests`, `KeyboardFlowTests`, `BacklogServiceTests`, `DashboardViewModelTests`. Real input: smoke `CreateItem` (USER run, passed), UAT 1, 2, 12. 02-15 did not touch any of this code; the capture dialog's own focus calls (`TitleBox.Focus()`) are unaffected by container focusability. |
| 2 | Every OPEN/SCHEDULED ITEM is a card (Title, Description, Status as background, Archive/Delete control, TAG and expiry area) in persisted order; same order after relaunch; double-click body opens ITEM, own controls do not; toggling Status switches OPEN/SCHEDULED without moving the card | VERIFIED | `BacklogPageViewModel.Refresh` reconciles card VMs against `GetOrderedBacklog()`; `BacklogCardView.xaml` has Title, Description, `Card.Tags`, `Card.Expiry`, `Card.Toggle`, `Card.ArchiveDelete`, `MouseBinding LeftDoubleClick -> OpenCommand` (unchanged by 02-15, which only added `Focusable="False"` to the TAG `ItemsControl`, a non-clickable list; mouse routing does not depend on Focusable). `BacklogService.ToggleStatus` flips only Status. Tests `BacklogCardViewModelTests`, `BacklogCardViewTests`, `CreateItemFlowTests`, `Toggle_*`; smoke `Persistence` (USER run); UAT 4, 5 pass. |
| 3 | Archive/Delete control opens a three-choice dialog; Archive removes the ITEM with ArchivedDate set without re-sorting; Delete permanently removes an ITEM without managed files with no further confirmation; Cancel changes nothing; nothing deleted without that explicit choice | VERIFIED | `BacklogService.Archive`, `DeletePermanently`; `ArchiveOrDeleteAsync` awaits the dialog before any service call. By grep `DeletePermanently(` has one call site, `BacklogPageViewModel.cs:248` (definition `BacklogService.cs:106`); `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` enforces it. Smoke `ArchiveDelete` (USER run), UAT 6 pass. |
| 4 | "Default order" reorders (SCHEDULED, expired Deadline, expired Reminder, higher Priority, ties keep order) and dragging a card by its grip persists the new position; both survive restart | VERIFIED | `DefaultOrdering.Apply` stable sort on the four criteria; `ApplyDefaultOrder` one transaction, no-op when sorted; `MoveItem` range-checked; `CardReorderController` wired from `BacklogPageView.xaml.cs` (it takes `Scroller` and `CardList` by reference and uses hit testing, not focus, so `CardList` becoming non-focusable does not affect it) to `MoveItemCommand`. Tests `DefaultOrderingTests`, `DefaultOrderFlowTests`, `Move_*`, `CardReorderControllerTests`; smoke `Ordering`, `Reorder` (USER run); UAT 7, 8 and visual check 3 (drag feedback) pass. |
| 5 | Undo/redo of create, toggle, archive, default ordering and each move with Ctrl+Z, Ctrl+Y / Ctrl+Shift+Z or circular buttons (disabled when nothing); at least 20 steps; Delete empties the history; history gone after closing; failed persist during Undo/Redo shows an error and leaves data and history as before | VERIFIED | `ChangeHistory` (capacity default 50, rejects < 20, step moves only after its delegate returned); every `BacklogService` mutation records a snapshot step restored in one transaction; `SessionHistoryCommands` is the single command pair for buttons and `ActionRegistry` shortcuts; Undo confirmation (`HistoryConfirmation.IsRequired`). 02-15 only changed the circular buttons' focus visual (template `Ring` kept, theme dotted rectangle removed); the buttons' commands and bindings are unchanged. Tests `ChangeHistoryTests`, `BacklogServiceTests`, `SessionHistoryCommandsTests`, `HistoryConfirmationTests`; smoke `UndoRedo` (USER run); UAT 3, 11 pass. |

### Gap-closure plan truths (02-08..02-15)

| # | Truth group | Status | Evidence |
|---|-------------|--------|----------|
| 6 | 02-08: Tab inside a dialog never stops on a container; focus returns to the invoker after Esc; page host never takes focus | VERIFIED | `DialogOverlay.xaml` / `DashboardView.xaml` content hosts `Focusable="False"`; `DialogOverlay.xaml.cs` restores focus to the remembered invoker only if it is a `Control` that is `Focusable` and a tab stop, with a `MoveFocus(First)` fallback on the page. 02-15 keeps this working: the invoker (New item button) is still focusable, and the fallback skips the now non-focusable `ItemsControl`s (it is a "first focusable element" search). `DialogOverlayTests` and `TabStopTests` green; UAT 2 re-check, smoke `CreateItem` pass. |
| 7 | 02-09: menu highlight fills the entry with padding, keyboard-only focus ring; inputs keep a constant border | VERIFIED | `Navigation.xaml` `Style.FocusVisual.NavItem`; `FocusVisualTests` green; the visual part was judged by the USER (visual check 1: pass). |
| 8 | 02-10: honest failure notices, page subscribes to history after its first refresh | VERIFIED | `BacklogPageViewModel` subscribes after `Refresh()`; `TryRefresh`; `ForwardApplied` isolates subscribers. Tests `BacklogPageViewModelTests`, `SessionHistoryCommandsTests`, `NotificationCenterTests`. |
| 9 | 02-11: a drag ends safely on list change, dialog open or failure; no write behind a dialog | VERIFIED | `CardReorderController` single exit `EndDrag`, `OnListChanged -> CancelActiveDrag`; `MoveItem` returns early while a dialog is open. `CardReorderControllerTests`; smoke `Reorder` (USER run). |
| 10 | 02-12: Undo/Redo confirmation before removing an ITEM or TAG | VERIFIED | `UndoRemoves` stamped by `BacklogService.Create`; `ExecuteUndoAsync` confirms before `_history.Undo()`. `SessionHistoryCommandsTests`, `HistoryConfirmationTests`. |
| 11 | 02-13: confirmation for steps made on another page; only the named step runs; nothing on the ITEM PAGE or behind a dialog | VERIFIED | `OriginPage`/`ActivePage`, `HistoryConfirmation.IsRequired`, `ReferenceEquals(NextUndo, step)` guard. `SessionHistoryCommandsTests`. |
| 12 | 02-14: thirteen smoke scenarios on the published exe, real input | VERIFIED (attested) | `scripts/smoke-phase1.ps1` defines the Phase 2 scenarios `CreateItem`, `ArchiveDelete`, `Ordering`, `Reorder`, `UndoRedo`, `Persistence`; the USER's run on 2026-11-15 passed 13/13 and predates 02-15. I did not run it (input injection, forbidden). The smoke's only Tab use (capture dialog, 02-15-SUMMARY "Carried forward") and its automation ids do not depend on a container being focusable (no `Wait-Focus` on page/card/list ids). 02-15 changed focus visuals and Tab stops only, so the attested run stays valid; the dialog Tab cycle is additionally covered by `DialogOverlayTests`/`TabStopTests`. |
| 13 | 02-15: Tab visits only interactive controls; no focusable element keeps the default dotted focus visual; every Tab stop still shows exactly one indicator; shortcuts, double-click, dialog Tab cycling, focus return unchanged | VERIFIED | Code: `Focusable="False"` on `ItemsControl`s in `DashboardView.xaml` (menu, notices), `BacklogPageView.xaml` (`Backlog.Items`), `BacklogCardView.xaml` (`Card.Tags`); `FocusVisualStyle` null on `Style.IconButton.Circular` (`Buttons.xaml`, template `Ring` on `IsKeyboardFocused` at lines 25-33), `Style.Input.Text` (`Inputs.xaml`, trigger at line 44), `Style.Input.ReadOnly` (`Page.xaml`, trigger at line 39). Menu radio entries keep `Style.FocusVisual.NavItem`. Tests: `TabStopTests` (4 tests, read: the Tab-cycle tests walk the real window with three cards and assert 3x `Card.Toggle`, 3x `Card.ArchiveDelete`, `Backlog.NewItem`, `Backlog.DefaultOrder` are reached, so they cannot pass empty; the audit tests walk BACKLOG, ITEM PAGE, the three dialogs, ARCHIVE, SETTINGS and assert every state has Tab stops). RED at 8b0a691 then GREEN at 82efb01 (TDD order in git). No existing test weakened (447 passed vs 443 before: +4 new). Behavior-regression review of the diff: no keyboard shortcut (window-level `ActionKeyBindings`), double-click `MouseBinding`, dialog `.Focus()` calls (`TitleBox`, `ArchiveButton`, `ConfirmButton`), `RestoreFocus` or drag code reads focusability of the four changed controls (grep of `Focus`/`Focusable` in `src`). The look was judged by the USER on the rebuilt app: pass ("looks fine"). |

**Score:** 13/13 must-have groups verified. No override applied. No behavior-dependent truth lacks a behavioral test (the cancel/cleanup/ordering invariants have named tests and the USER's real-input runs).

### Required Artifacts (Levels 1-4)

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `src/Todo2026.Core/Backlog/BacklogService.cs`, `DefaultOrdering.cs`, `Expiry.cs` | Create, toggle, archive, delete, order, move, restore | VERIFIED | all writes in one transaction, history pushed after commit |
| `src/Todo2026.Core/History/{ChangeHistory,HistoryStep,HistoryConfirmation}.cs` | Bounded stacks, step metadata, confirmation rule | VERIFIED | consumed by `SessionHistoryCommands` and `BacklogService` |
| `src/Todo2026.App/Services/{DialogHost,SessionHistoryCommands}.cs` | Modal host, shared Undo/Redo | VERIFIED | singletons in `CompositionRoot` |
| `ViewModels/{BacklogPageViewModel,BacklogCardViewModel,DashboardViewModel}.cs`, `Dialogs/ConfirmationDialogViewModel.cs` | Reconciled list, commands, page state | VERIFIED | wired to service, dialogs, navigator, history |
| `Views/{BacklogCardView,BacklogPageView,DialogOverlay,DashboardView}.xaml(.cs)`, `Dialogs/ConfirmationDialogView.xaml` | Card, page, modal host, shell | VERIFIED | grip, toggle, archive/delete, default order, history buttons present; non-focusable hosts and lists |
| `Views/Reorder/CardReorderController.cs` | Drag reorder with single exit | VERIFIED | created from `BacklogPageView.xaml.cs`, detached on unload |
| `src/Todo2026.Core/Actions/ActionRegistry.cs` | Rows for every Phase 2 action | VERIFIED | `ActionRegistryConformanceTests` green |
| `Resources/Styles/{Buttons,Inputs,Page,Navigation}.xaml` | One focus mark per control | VERIFIED | see truth 13 |
| `tests/Todo2026.Tests/TabStopTests.cs` | Real Tab-order walk and focus audit | VERIFIED | 300 lines, 4 substantive tests, green |
| `scripts/smoke-phase1.ps1` | 13 scenarios | VERIFIED | six Phase 2 scenarios defined |

### Key Link Verification

| From | To | Via | Status |
|------|----|-----|--------|
| BacklogPageViewModel | DialogHost / dialogs | `ShowAsync` before every service call | WIRED |
| BacklogPageViewModel | BacklogService | Create, ToggleStatus, Archive, DeletePermanently, ApplyDefaultOrder, MoveItem | WIRED |
| BacklogPageViewModel | PageNavigator -> DashboardViewModel | `OpenItem` -> `ItemOpenRequested` -> `ShowItemPage` | WIRED |
| DashboardViewModel | SessionHistoryCommands | same command objects for buttons and shortcuts; `ActivePage` set on page change | WIRED |
| SessionHistoryCommands | DialogHost / ConfirmationDialogViewModel | `ShowAsync` before `_history.Undo/Redo` when required | WIRED |
| BacklogService | ChangeHistory | `Push` after commit, `Clear` after Delete | WIRED |
| BacklogPageView.xaml.cs | CardReorderController | callback -> `MoveItemCommand` -> `MoveItem` | WIRED |
| DialogOverlay | DashboardView page host | `FallbackFocusTarget` and non-focusable `ContentControl` | WIRED |
| MainWindow | ActionRegistry.WindowLevel | `ActionKeyBindings` | WIRED |
| Styles (circular icon button, inputs) | focus indicator | template `Ring` / accent border trigger + `FocusVisualStyle` null | WIRED |

### Data-Flow Trace (Level 4)

| Artifact | Data variable | Source | Real data | Status |
|----------|---------------|--------|-----------|--------|
| BacklogPageView cards | `Items` | `GetOrderedBacklog()` (LiteDB) via `Refresh()` | Yes | FLOWING |
| Card expiry pills | `HasExpiredDeadline/Reminder` | `Item.Deadline/Reminder` + `Expiry.IsExpired` | Yes (settable from Phase 3; unit-tested) | FLOWING |
| Card Tags | `Tags` | `Item.Tags` | Yes (empty until Phase 4 by design) | FLOWING |
| Undo/Redo tooltips and confirmation text | `NextUndo/NextRedo`, `OriginPage`, `UndoRemoves` | `ChangeHistory` steps from `BacklogService` | Yes | FLOWING |
| ITEM PAGE host | Title, Description | `ItemRepository.FindById` | Yes | FLOWING |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| Whole gate: warnings-as-errors build + all tests | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` | 0 warnings, 0 errors; 447 passed, 2 skipped, 0 failed; `VERIFY PASSED` (run once by the verifier; working tree clean afterwards) | PASS |
| Single deletion path (STORE-05) | grep `DeletePermanently(` in `src` + `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` | one call site (`BacklogPageViewModel.cs:248`); test green in the run above | PASS |
| No debt markers | grep `TBD\|FIXME\|XXX\|NotImplemented` in `src`, `tests`, `scripts` (excluding obj/bin) | no matches | PASS |
| Published-exe smoke, 13 scenarios | `smoke-phase1.ps1 -Scenario All` | Not run by the verifier (input-injecting); USER run 2026-11-15, `SMOKE PASSED`; run predates 02-15, whose diff cannot change the smoke's behaviors (see truth 12) | PASS (attested) |

The full suite was run exactly once; named tests were located by reading, not re-run per truth.

### Probe Execution

Step 7c: SKIPPED. No `probe-*.sh` scripts exist and no plan declares probes; `smoke-phase1.ps1` is the equivalent and is not run here by instruction.

### Requirements Coverage

All 16 IDs given for the phase appear in the union of the plans' `requirements:` frontmatter (extracted by grep: APP-05 APP-06 APP-07 APP-08 BKLG-01 BKLG-03 BKLG-04 BKLG-05 BKLG-06 BKLG-07 BKLG-09 BKLG-10 BKLG-16 BKLG-17 DASH-03 STORE-05), and `REQUIREMENTS.md` maps exactly these 16 to Phase 2. No orphaned requirement. Note: the checkboxes and "Pending" status in REQUIREMENTS.md are not yet updated; that is a phase-completion tracking step, not an implementation gap.

| Requirement | Source Plan(s) | Status | Evidence |
|-------------|----------------|--------|----------|
| BKLG-01 | 02-01, 02-04, 02-05, 02-14 | SATISFIED | `Refresh` from `GetOrderedBacklog`, card template, `Persistence` smoke |
| BKLG-03 | 02-01, 02-02, 02-03 | SATISFIED | `Create`, `NewItemAsync`, `CreateItemFlowTests`, smoke `CreateItem` |
| BKLG-04 | 02-01, 02-02 | SATISFIED | `CanCreate`, `Create_BlankTitle_Throws`, dialog tests |
| BKLG-05 | 02-04 | SATISFIED | `ToggleStatus`, `Toggle_*` |
| BKLG-06 | 02-05 | SATISFIED | `ArchiveDeleteDialogViewModel`, `Archive` (the ITEM stays in the store as ARCHIVED; the ARCHIVE PAGE listing belongs to Phase 6 by roadmap) |
| BKLG-07 | 02-05 | SATISFIED | `DeletePermanently`, `ArchiveDeleteFlowTests`, smoke `ArchiveDelete` |
| BKLG-09 | 02-06 | SATISFIED | `DefaultOrdering`, `ApplyDefaultOrder`, `DefaultOrderFlowTests`, smoke `Ordering` |
| BKLG-10 | 02-07, 02-11 | SATISFIED | `MoveItem`, `CardReorderController`, smoke `Reorder`, visual check 3 |
| BKLG-16 | 02-04 | SATISFIED | `LeftDoubleClick` MouseBinding, `BacklogCardViewTests`, UAT 5 |
| BKLG-17 | 02-02, 02-08, 02-15 | SATISFIED | registry rows + `ActionKeyBindings`, `KeyboardFlowTests`, smoke `CreateItem`, `TabStopTests` |
| DASH-03 | 02-02 | SATISFIED | `IsMenuVisible`, `DashboardViewModelTests` |
| APP-05 | 02-03, 02-12, 02-13 | SATISFIED | `ChangeHistory`, in-memory singleton, smoke `UndoRedo` |
| APP-06 | 02-03 | SATISFIED | same |
| APP-07 | 02-05 | SATISFIED | `history.Clear()` after Delete commit (the other not-undoable changes belong to later phases) |
| APP-08 | 02-03, 02-10, 02-12 | SATISFIED | step moves only after the delegate returns; one-transaction `Restore` |
| STORE-05 | 02-05 | SATISFIED | `ArchiveDeleteChoice.Cancel` default, single call site, arch test |

### Anti-Patterns Found

None blocking. No `TBD/FIXME/XXX/NotImplemented` in `src`, `tests` or `scripts`. No stub handlers.

Non-blocking items carried by decision, none contradicts a success criterion and none is a Phase 2 gap:

| Item | Disposition | Impact |
|------|-------------|--------|
| WR-06, IN-06, IN-07 | deferred to Phase 6 hardening (decision) | only reachable on a store failure |
| IN-02, IN-05 | deferred by the USER | test-only constructor overloads; an un-restorable step could block the Undo stack, needs a spec decision |
| IN-04 | open | Esc-cancel drag unit tests are synthetic; the real path is covered by the USER's published-exe smoke `Reorder` |
| Security N1 | accepted (02-SECURITY.md: SECURED, 52/52) | raw exception text in some notices |
| First window oversized when the pointer is on the secondary 4K monitor at launch | STATE.md concern, Phase 6 | not required by any Phase 2 success criterion |
| WPF tests can flake on an in-use desktop | STATE.md concern | my single gate run was green |
| Menu radio entries are separate Tab stops (Nav.Archive, Nav.Settings) | noted in 02-15-SUMMARY, ui-ux-specs 1.18 records the rule | not a defect against the spec as written |

### Human Verification Required

None. The three visual items of the previous report were performed by the USER on 2026-11-15 and all pass (menu highlight and focus ring, 100/150/200 % scaling of BACKLOG and ARCHIVE, drag feedback); the cosmetic issue found in check 1 step 3 was fixed by plan 02-15 and re-checked by the USER: pass. The spec write-backs listed as pending in the previous report are recorded (ui-ux-specs v1.18, system-use-cases v1.54, per the orchestrator).

### Gaps Summary

No gaps. All five roadmap success criteria, the eight gap-closure plan truth groups and all 16 requirement IDs are implemented, wired, data-flowing and backed by a passing gate (447/0/2, run by the verifier), by the USER's real-input published-exe smoke (13/13), by UAT (12 tests plus the visual checks, all pass) and by review/security/validation artifacts (0 critical, SECURED, Nyquist compliant). The 02-15 diff is confined to focus visuals and Tab stops and cannot break keyboard shortcuts, dialog Tab cycling, focus return, double-click open or drag.

---

_Verified: 2026-11-15T17:00:00Z_
_Verifier: Claude (gsd-verifier)_
