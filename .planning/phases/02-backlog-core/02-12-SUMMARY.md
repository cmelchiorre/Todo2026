---
phase: 02-backlog-core
plan: 12
subsystem: history
tags: [undo, redo, confirmation, dialog, wpf, core]
requires: [02-08, 02-10]
provides:
  - HistoryStep.OriginPage / UndoRemoves / RedoRemoves and SessionPage, RemovedEntityKind, RemovedEntity (Core)
  - HistoryConfirmation.IsRequired (pure rule of flows 1b, both clauses)
  - ConfirmationDialogViewModel / ConfirmationDialogView (reusable two-button confirmation on the D-08 host)
  - async UndoCommand / RedoCommand that ask before a step that removes an ITEM or TAG
affects: [02-13, phase-04-tags, phase-06-reopen]
tech-stack:
  added: []
  patterns: [await the dialog before ChangeHistory.Undo/Redo so no transaction spans an await, dialog-local Esc binding]
key-files:
  created:
    - src/Todo2026.Core/History/HistoryConfirmation.cs
    - src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml.cs
    - tests/Todo2026.Tests/HistoryConfirmationTests.cs
  modified:
    - src/Todo2026.Core/History/HistoryStep.cs
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.App/Services/SessionHistoryCommands.cs
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
    - tests/Todo2026.Tests/UndoRedoFlowTests.cs
key-decisions:
  - 'Confirmation text: {Verb} "{step}"? The {ITEM|TAG} ''{name}'' will be removed. {Other verb} can bring it back until your next change.'
  - 'Esc of the confirmation is bound in the dialog view (ui-ux-specs 1.16: no Action Registry row needed)'
requirements-completed: [APP-05, APP-06, APP-08, STORE-05]
duration: 40 min
completed: 2026-11-15
status: complete
commits: 3
plan_head_before: 569ccf8e70cf664f7ba7710345f107b75298b8df
plan_head_after: af78e0977dcc92d25795631734bb36d356e665ec
actuals:
  tokens: 9300
  tasks: 3
  commits: 3
---

# Phase 2 Plan 12: Undo/Redo removal confirmation Summary

Undo of Create ITEM, Undo of Create TAG and Redo of Delete TAG now ask for confirmation through one reusable `ConfirmationDialogViewModel` on the D-08 host, for the circular buttons and for Ctrl+Z, Ctrl+Y, Ctrl+Shift+Z; Cancel, Esc and dismissal change nothing.

## What was built

- **Core:** `SessionPage`, `RemovedEntityKind`, `RemovedEntity`; init-only `OriginPage`, `UndoRemoves`, `RedoRemoves` on `HistoryStep` (the positional record is unchanged); `HistoryConfirmation.IsRequired(step, isUndo, activePage)` with both clauses of flows 1b (page clause waits for plan 02-13, removal clause live); `BacklogService.Create` records `UndoRemoves` (Item, shortened Title via the new private `Shorten`).
- **App:** `UndoCommand` and `RedoCommand` are `AsyncRelayCommand` (property type `IRelayCommand` unchanged); each reads `NextUndo`/`NextRedo`, awaits the confirmation before `ChangeHistory.Undo/Redo`, then runs the existing try/catch with the unchanged "Undo failed"/"Redo failed ... Your data is unchanged." notices. `ConfirmationDialogView` has Cancel and the primary confirm button with initial focus and a dialog-local `Esc` binding; typed template added to `DialogOverlay.xaml` (the `Focusable="False"` of 02-08 and the per-subscriber `Applied` forwarding of 02-10 are kept).
- **Tests:** `HistoryConfirmationTests` (rule table); `BacklogFixture.AnswerConfirmation` / `ConfirmationDialog`; Wpf tracer and flow tests; unit tests for ITEM, synthetic TAG, retry and shortcut cases.

## Tasks and commits

| Task | Commit | Notes |
| ---- | ------ | ----- |
| 1 Tracer: step that removes an ITEM asks first in the real window | 65d810d | no existing test changed; verify.ps1 VERIFY PASSED |
| 2 Undo of a created ITEM asks first | 675e609 | RED then GREEN, see below |
| 3 Redo that removes a TAG asks too, rule table, retry, shortcuts | af78e09 | RED then GREEN, see below |

Tracer gate: the tracer `<verify>` carries no human check, so it was re-run end to end (filter + `verify.ps1`, green) before expanding.

## TDD record

**Task 2 RED** (tests added and existing ones given the confirm step, production unchanged for Create): 10 failures out of 122 in the Task 2 filter: `UndoOfCreate_AsksFirst_AndCancelChangesNothing`, `UndoOfCreate_Confirmed_RemovesTheItem`, `UndoOfACreatedItem_AsksFirst_EscKeepsIt_ConfirmRemovesIt`, and the adapted `UndoThenRedo_RunTheStep_AndRaiseApplied`, `FailedUndo_ShowsOneCalmNotice`, `SuccessfulUndoAndRedo_ShowNoNotice`, `UndoOfCreate_RemovesTheCard_RedoBringsItBack`, `UndoOfCreate_RequestsNoReveal`, `DisposedPage_DoesNotReactToUndo`, `UndoAndRedoButtons_RemoveAndRestoreTheCreatedItem` (no dialog opened). **GREEN:** the same filter and the full suite (410 passed, 2 skipped, 0 failed).

Tests that gained a confirm step (assertions untouched): `SessionHistoryCommandsTests.UndoThenRedo_RunTheStep_AndRaiseApplied`, `FailedUndo_ShowsOneCalmNotice`, `SuccessfulUndoAndRedo_ShowNoNotice`; `BacklogPageViewModelTests.UndoOfCreate_RemovesTheCard_RedoBringsItBack`, `UndoOfCreate_RequestsNoReveal`, `DisposedPage_DoesNotReactToUndo`; `UndoRedoFlowTests.UndoAndRedoButtons_RemoveAndRestoreTheCreatedItem`. The full suite showed no other test that needed the confirm step.

**Task 3 RED:** 3 of 47 failed in the Task 3 filter: `RedoOfADeleteTag_AsksAndNamesTheTag`, `CancelOfARedo_LeavesStoreAndStacksUnchanged` (Redo ran at once) and `ShortcutBindings_OpenTheSameConfirmation`. As the plan predicted, the rule table, `UndoOfACreateTag_AsksAndNamesTheTag`, `UndoOfAnEditTag_DoesNotAsk`, `RedoOfACreate_DoesNotAsk` and `FailedConfirmedUndo_ShowsUndoFailed_AndARetryAsksAgain` already passed because the rule and the Undo path are generic since Tasks 1 and 2. **GREEN** after `RedoCommand` became async: 47 of 47, then `verify.ps1` VERIFY PASSED (423 passed, 2 skipped).

## Deviations from Plan

**1. [Rule 1 - Test setup] ShortcutBindings test needed an entry per Dashboard action**
- **Found during:** Task 3, first GREEN run
- **Issue:** the first version copied the one-entry `DashboardViewModel` setup of `Commands_AreUnavailable_WhileTheItemPageIsOpen`; `ActionKeyBindings.Create(WindowLevel, ...)` throws "No command is registered for 'Dashboard.ShowArchive'" for it. So that test's first RED reason was the setup, not the missing Redo confirmation; the Redo part of it is proven RED by `RedoOfADeleteTag_AsksAndNamesTheTag`.
- **Fix:** build one `NavigationEntry` per `ActionRegistry.Dashboard` action. File: `tests/Todo2026.Tests/SessionHistoryCommandsTests.cs`. Included in the Task 3 commit.

**Total deviations:** 1 (test setup). No file outside the plan's `files_modified` was touched. `ActionRegistry.cs` and `.specs/` are unchanged.

## Decisions needing spec update

Not applied: `.specs/` was not edited.

1. **Confirmation texts** (proposed example list under `ui-ux-specs.md` §2.1 Confirmation): Heading "Undo?" / "Redo?"; buttons Cancel and Undo/Redo; message `{Verb} "{step description}"? The {ITEM|TAG} '{name}' will be removed. {Other verb} can bring it back until your next change.` Examples: `Undo "Create 'Pay rent'"? The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change.` and `Redo "Delete TAG 'work'"? The TAG 'work' will be removed. Undo can bring it back until your next change.` Plan 02-13 inserts ` This change was made on the {PAGE} page.` after the question.
2. Resolved by the USER on 2026-11-15 (ui-ux-specs 1.16 §2.1 Rules): the dialog-local `Esc` of the confirmation needs no Action Registry row; the step-verb conflict was resolved the same way (system-use-cases 1.53). Nothing to record.
3. `ConfirmationDialogViewModel` / `ConfirmationDialogView` are the reusable confirmation for later dialogs (Reopen ITEM, Delete TAG); worth one line in `architectural-decisions.md` or `ui-ux-specs.md` §1.11 "Dialogs".

## Carried forward to Phase 4

TAG steps do not exist yet: the TAG branch is proven here with synthetic steps only. The real Create TAG and Delete TAG steps of Phase 4 must set `UndoRemoves` / `RedoRemoves` (Kind Tag) and `OriginPage` (the page they are made on, Settings) so this confirmation applies to them. Plan 02-13 stamps `OriginPage` on BACKLOG steps and passes the active page (`activePage: null` today).

## Human checks (end of phase)

Not performed here (collected by the verifier; plan 02-14 re-runs it on the published build): in a Debug build create an ITEM, close it, click Undo: a centered "Undo?" dialog names the ITEM, the Undo button is focused, Esc keeps the ITEM, Ctrl+Z then Enter removes it, Ctrl+Y brings it back without asking.

## Known Stubs

None.

## Threat Flags

None. T-2-34 mitigated: removal by Undo/Redo always passes through the confirmation for buttons and shortcuts (`UndoOfCreate_AsksFirst_AndCancelChangesNothing`, `RedoOfADeleteTag_AsksAndNamesTheTag`, `CancelOfARedo_LeavesStoreAndStacksUnchanged`, `ShortcutBindings_OpenTheSameConfirmation`).

## Verification

- `scripts/verify.ps1` in the worktree: `VERIFY PASSED` (423 passed, 2 skipped, 0 failed), with `ActionRegistryConformanceTests` and `ActionKeyBindingsTests.NoXamlFile_DeclaresAKeyBinding` green and `ActionRegistry.cs` unchanged.
- No keyboard-test flake occurred in the final runs.

## Self-Check: PASSED

All created files exist; commits 65d810d, 675e609 and af78e09 are on the branch.
