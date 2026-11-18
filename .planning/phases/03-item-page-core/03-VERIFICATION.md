---
phase: 03-item-page-core
verified: 2026-11-18T13:48:31Z
status: human_needed
score: "5/5 ROADMAP success criteria verified; ITEM requirements: 8 satisfied in Phase 3 scope, 2 partial (managed-file clauses of ITEM-19 and ITEM-20 belong to Phase 5)"
covered_files: [".planning/phases/03-item-page-core/03-01-PLAN.md",".planning/phases/03-item-page-core/03-01-SUMMARY.md",".planning/phases/03-item-page-core/03-02-PLAN.md",".planning/phases/03-item-page-core/03-02-SUMMARY.md",".planning/phases/03-item-page-core/03-03-PLAN.md",".planning/phases/03-item-page-core/03-03-SUMMARY.md",".planning/phases/03-item-page-core/03-04-PLAN.md",".planning/phases/03-item-page-core/03-04-SUMMARY.md",".planning/phases/03-item-page-core/03-05-PLAN.md",".planning/phases/03-item-page-core/03-05-SUMMARY.md",".planning/phases/03-item-page-core/03-06-PLAN.md",".planning/phases/03-item-page-core/03-06-SUMMARY.md",".planning/phases/03-item-page-core/03-07-PLAN.md",".planning/phases/03-item-page-core/03-07-SUMMARY.md",".planning/phases/03-item-page-core/03-08-PLAN.md",".planning/phases/03-item-page-core/03-08-SUMMARY.md",".planning/phases/03-item-page-core/03-09-PLAN.md",".planning/phases/03-item-page-core/03-09-SUMMARY.md","scripts/smoke-phase1.ps1","src/Todo2026.App/CompositionRoot.cs","src/Todo2026.App/Resources/Icons.README.md","src/Todo2026.App/Resources/Styles/Buttons.xaml","src/Todo2026.App/Resources/Styles/Calendar.xaml","src/Todo2026.App/Resources/Styles/Popup.xaml","src/Todo2026.App/Resources/Theme.xaml","src/Todo2026.App/Resources/Tokens/Icons.xaml","src/Todo2026.App/Resources/Tokens/Tokens.xaml","src/Todo2026.App/Services/DateText.cs","src/Todo2026.App/Services/SessionHistoryCommands.cs","src/Todo2026.App/ViewModels/BacklogCardViewModel.cs","src/Todo2026.App/ViewModels/DashboardViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/CaptureItemDialogViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/ReminderEditorDialogViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/UnsavedChangesDialogViewModel.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.cs","src/Todo2026.App/Views/DateSelectorView.xaml","src/Todo2026.App/Views/DateSelectorView.xaml.cs","src/Todo2026.App/Views/DialogOverlay.xaml","src/Todo2026.App/Views/Dialogs/ReminderEditorDialogView.xaml","src/Todo2026.App/Views/Dialogs/ReminderEditorDialogView.xaml.cs","src/Todo2026.App/Views/Dialogs/UnsavedChangesDialogView.xaml","src/Todo2026.App/Views/Dialogs/UnsavedChangesDialogView.xaml.cs","src/Todo2026.App/Views/ItemPageView.xaml","src/Todo2026.App/Views/ItemPageView.xaml.cs","src/Todo2026.App/Views/MainWindow.xaml.cs","src/Todo2026.App/Views/PopupAnchorToggle.cs","src/Todo2026.App/Views/PopupKeyboard.cs","src/Todo2026.Core/Actions/ActionRegistry.cs","src/Todo2026.Core/Backlog/ItemDraft.cs","src/Todo2026.Core/Backlog/ItemEditService.cs","src/Todo2026.Core/Backlog/ReminderRules.cs","tests/Todo2026.Tests/ActionKeyBindingsTests.cs","tests/Todo2026.Tests/ActionRegistryConformanceTests.cs","tests/Todo2026.Tests/BacklogPageViewModelTests.cs","tests/Todo2026.Tests/CompositionRootTests.cs","tests/Todo2026.Tests/CreateItemFlowTests.cs","tests/Todo2026.Tests/DashboardViewModelTests.cs","tests/Todo2026.Tests/DateSelectorViewTests.cs","tests/Todo2026.Tests/ItemDialogsViewTests.cs","tests/Todo2026.Tests/ItemDraftTests.cs","tests/Todo2026.Tests/ItemEditServiceTests.cs","tests/Todo2026.Tests/ItemPageCloseTests.cs","tests/Todo2026.Tests/ItemPageFlowTests.cs","tests/Todo2026.Tests/ItemPageHistoryTests.cs","tests/Todo2026.Tests/ItemPageViewModelTests.cs","tests/Todo2026.Tests/ItemPageViewTests.cs","tests/Todo2026.Tests/KeyboardFlowTests.cs","tests/Todo2026.Tests/ReminderEditorDialogViewModelTests.cs","tests/Todo2026.Tests/ReminderRulesTests.cs","tests/Todo2026.Tests/SessionHistoryCommandsTests.cs","tests/Todo2026.Tests/Support/BacklogFixture.cs","tests/Todo2026.Tests/Support/MainWindowHost.cs","tests/Todo2026.Tests/Support/WpfTestHost.cs","tests/Todo2026.Tests/TabStopTests.cs","tests/Todo2026.Tests/UnsavedChangesDialogViewModelTests.cs"]
covered_digest: "v4:sha256:4b4d2309b087b006c6a5069791cd5ad2c72991d2879ee5daf353a16b9f3f3b38"
behavior_unverified: 0
overrides_applied: 0
deferred:
  - truth: "Tags, Contents and Links on the ITEM PAGE (ITEM-03..06, ITEM-11..18, ITEM-23)"
    addressed_in: "Phase 4 and Phase 5"
    evidence: "ROADMAP.md Phase 4 and Phase 5 goals and success criteria"
  - truth: "Up and Down move focus between Title, Description, Tags and Contents (ui-ux-specs 2.4 Rules)"
    addressed_in: "Phase 4"
    evidence: "ROADMAP.md Phase 4 success criterion 2"
  - truth: "Save deletes staged managed files; Discard deletes managed files created since the last save (ITEM-19, ITEM-20 clauses)"
    addressed_in: "Phase 5"
    evidence: "ROADMAP.md Phase 5 success criterion 5; no LINK or managed-file code exists in Phase 3"
human_verification:
  - test: "Open an ITEM, check the top bar (close, flag Priority, calendar Deadline, bell Reminder, Undo, Redo, Save) and the column (placeholders Title and Add a description, no labels)"
    expected: "Spacing, icon sizes and alignment look right in the soft-modern style; Undo, Redo and Save are right-aligned"
    why_human: "Visual look and feel cannot be asserted by grep or unit tests"
  - test: "Clear the Title and look at the peach pill and the disabled Save"
    expected: "Pill reads 'A title is required to save.' in calm secondary text; Save looks disabled"
    why_human: "Colour and contrast judgement"
  - test: "Open the Priority popup, the Deadline calendar popup and the Reminder dialog"
    expected: "Anchored correctly, restyled calendar readable, dialog 480 DIPs wide over a scrim, one focus ring per tab stop and no dotted rectangle"
    why_human: "Layout and focus-ring look"
  - test: "Close with unsaved changes via the Close button, Esc and the window title bar x (also Alt+F4)"
    expected: "Unsaved-changes dialog with Cancel, Discard, Save in that order; Save focused; the window close is held until the USER answers"
    why_human: "Real window close is not exercised by the ItemEdit smoke scenario"
  - test: "In a focused Title, press Ctrl+Y and Ctrl+Shift+Z after an Undo of typing"
    expected: "Native text redo only; the page history is not touched"
    why_human: "Real Ctrl+Y path not exercised by the smoke scenario (03-09 flagged it as a human check)"
  - test: "USER runs scripts/smoke-phase1.ps1 -Scenario All on the published build"
    expected: "All 14 scenarios PASS"
    why_human: "03-09 Task 3 checkpoint was run by the continuation, not the USER; one unexplained CreateItem flake was seen and not reproduced"
  - test: "USER confirms the spec write-back batch (D-01..D-13), the spec conflicts C1 to C3 below, and the Deadline selector draft decision (C3)"
    expected: "Confirmations recorded as spec diffs with version bumps, or rejected"
    why_human: "CLAUDE.md requires USER confirmation before .specs/ is edited"
---

# Phase 3: ITEM Page Core Verification Report

**Phase Goal:** Edit Title, Description, Priority, Deadline and Reminder in an unsaved draft with Save, Close and page-level undo/redo.
**Verified:** 2026-11-18T13:48:31Z
**Status:** human_needed
**Re-verification:** No (initial verification)
**Commit verified:** 785ebb8 (branch main)

Scope note: `verify.ps1` (653 passed, 2 skipped) and the published-build `ItemEdit` smoke were taken from the brief. I did not re-run them.

## Goal Achievement: ROADMAP Success Criteria

| # | Success criterion | Status | Evidence (file:line) |
|---|---|---|---|
| 1 | Compact top bar above a full-width column with Title and Description, placeholders instead of labels; blank Title accepted but disables Save and signals the requirement; Description single-line, may be empty | VERIFIED | Top bar order: `Views/ItemPageView.xaml:20` (Close), `:30` (Priority), `:77` (Deadline), `:122` (Reminder), `:168` (HistoryButtonsView Undo/Redo), `:169` (Save). Column: `:183-192` TitleBox, `:195-204` pill, `:206-213` DescriptionBox (`AcceptsReturn=False`, `MaxLines=1`). Placeholders via `Tag`: `ItemPageView.xaml:186,209`, `Resources/Styles/Inputs.xaml:30-32`. Blank Title: `ViewModels/ItemPageViewModel.cs:55,65,70,90`; `Core/Backlog/ItemDraft.cs:24`. Tests: `ItemPageViewModelTests.BlankTitle_IsAcceptedInTheDraft_DisablesSave_AndShowsTheMessage`, `EmptyOrWhitespaceDescription_IsValid_AndEnablesSave`, `ItemPageViewTests.Column_IsFullWidth_WithPlaceholdersAndNoLabels`, `TopBar_HasTheSpecOrder_PropertiesLeft_ActionsRight` |
| 2 | Priority among four values; Deadline set or cleared by selector or "×"; Reminder with date plus optional interval in whole days (invalid rejected); refresh of an expired recurring Reminder; Deadline and Reminder independent | VERIFIED | Priority: `ViewModels/ItemPageViewModel.Properties.cs:76-82,86`. Deadline: `Properties.cs:66,70`; "×" `ItemPageView.xaml:95-105`. Reminder grammar: `Core/Backlog/ReminderRules.cs:12-29`; editor `ViewModels/Dialogs/ReminderEditorDialogViewModel.cs:58-71`; flow `Properties.cs:98-120,147`. Refresh: `ReminderRules.cs:33-47`, `Properties.cs:129-143`. Independence: `ItemEditServiceTests.ReminderAndDeadline_AreIndependent`, `ItemPageViewModelTests.PriorityAndDeadline_NeverAffectEachOther`. Refresh tests: `ReminderRulesTests.NextOccurrenceAfter_*`, `ItemPageViewModelTests.Refresh_*` |
| 3 | Ctrl+S saves all fields at once, sets LastModifiedDate, never changes Status or position; Save disabled when unchanged; failed save shows error and keeps draft; success empties both histories | VERIFIED | Transactional write: `Core/Backlog/ItemEditService.cs:32-48`; `LastModifiedDate` `:41`; no ordering write; session history cleared after commit `:51-54`. Save gating `ItemPageViewModel.cs:90`; Ctrl+S `Core/Actions/ActionRegistry.cs:189-194`; failed save `ItemPageViewModel.cs:104-108` (draft kept); page history cleared `:114`. Tests: `ItemEditServiceTests.Save_WritesTheDraftFields_SetsLastModifiedDate_AndKeepsTheRest`, `Save_EmptiesTheSessionHistory_AfterTheCommit`, `FailedSave_RollsBack_AndKeepsTheSessionHistory`; `ItemPageHistoryTests.SuccessfulSave_EmptiesBothHistories`, `FailedSave_KeepsBothHistories`; `ItemPageViewModelTests.Save_NeverReordersTheBacklog`. Spec basis: `.specs/system-use-cases.md:89` (Save empties both histories). |
| 4 | Close with unsaved changes offers Save, Discard, Cancel (Save disabled with Title-required message when blank); no changes closes silently; Discard leaves persisted ITEM untouched; return to BACKLOG shows updated card | VERIFIED | `ViewModels/ItemPageViewModel.Close.cs:12-18` (CloseAsync), `:24-27` (no changes closes), `:38-44` (Save/Discard/Cancel; Discard writes nothing). Dialog `ViewModels/Dialogs/UnsavedChangesDialogViewModel.cs:8-13,27-37`. Esc binding `ActionRegistry.cs:51-55`, proxy `ViewModels/DashboardViewModel.cs:85-88`. Window close guard `Views/MainWindow.xaml.cs:30-53`. Fresh BACKLOG page on close `DashboardViewModel.cs:210-227`. Tests: `ItemPageCloseTests.Discard_ClosesAndWritesNothing`, `NoChanges_ClosesAtOnce_WithoutADialog`, `BlankTitle_DialogHasSaveDisabled_DiscardAndCancelWork`; `ItemPageFlowTests.ClosingTheWindowWithChanges_*`, `EscWithChanges_AsksFirst_DiscardReturnsToTheBacklogWithThePersistedTitle` |
| 5 | Undo and Redo (buttons, Ctrl+Z, Ctrl+Y / Ctrl+Shift+Z) step through draft edits when no text field has focus; a focused text field uses native undo | VERIFIED | Page history: `ViewModels/ItemPageViewModel.History.cs:36-73` (one step per focus visit), `:81-86` (restore), `:114-137` (shortcut router). Dashboard routers `DashboardViewModel.cs:105-133`. Ctrl+Y and Ctrl+Shift+Z bound: `ActionRegistry.cs:230`. Native undo only: `Views/ItemPageView.xaml.cs:89-103`. Tests: `ItemPageHistoryTests.TextVisit_IsOneStep_UndoAndRedoRestoreTheDraft`, `ItemPageViewTests.CtrlZ_InTheFocusedTitle_IsNativeOnly_OutsideItIsThePageHistory`, `CtrlShiftZ_InTheFocusedTitle_IsNativeRedo`, `ActionKeyBindingsTests.WindowLevel_BindsCtrlZ_CtrlY_AndCtrlShiftZ_ToTheUndoAndRedoCommands` |

Behaviour-dependent truths (state transitions, cancel and discard paths, history emptying) each have a named passing test in the suite (see the table). No truth is PRESENT_BEHAVIOR_UNVERIFIED. The `ItemEdit` smoke scenario (`scripts/smoke-phase1.ps1:1283`) drives real keyboard and mouse input through Ctrl+T, typing, the blank-Title pill, Ctrl+S, Esc close, the Priority popup, the Deadline mouse pick (F1), the Reminder editor, Ctrl+Z routing, the Save/Discard dialog and the card reopen.

**Score:** 5/5 truths verified, 0 behavior-unverified.

## Requirements: ITEM-* mapped to Phase 3 (REQUIREMENTS.md)

| Requirement | Status | Evidence |
|---|---|---|
| ITEM-01 Edit Title, blank accepted, disables Save | SATISFIED | ItemPageViewModel.cs:55,65,90; ItemPageView.xaml:183-204 |
| ITEM-02 Edit single-line Description, may be empty | SATISFIED | ItemPageViewModel.cs:58-61; ItemPageView.xaml:206-213 |
| ITEM-07 Priority among four values | SATISFIED | Properties.cs:76-86; ItemPageView.xaml:30-73 |
| ITEM-08 Deadline by selector or "×" | SATISFIED | Properties.cs:53-70; ItemPageView.xaml:77-105; F1 fix DateSelectorView.xaml.cs:137 (`ReportMouseClick`), smoke Deadline click |
| ITEM-09 Reminder set, clear, edit, independent of Deadline | SATISFIED | ReminderRules.cs:12-29; ReminderEditorDialogViewModel.cs:58-71; Properties.cs:97-120,147 |
| ITEM-10 Refresh expired recurring Reminder | SATISFIED | ReminderRules.cs:33-47; Properties.cs:129-143; ReminderRulesTests.IsRefreshable_* |
| ITEM-19 Ctrl+S writes all fields and sets LastModifiedDate; failed save keeps draft | PARTIAL (WARNING) | Satisfied: ItemEditService.cs:32-48, 41; ItemPageViewModel.cs:104-108. The clause "deletes staged files" has no subject in Phase 3 (no LINKs yet). See W1. |
| ITEM-20 Close with Save, Discard, Cancel | PARTIAL (WARNING) | Satisfied: ItemPageViewModel.Close.cs:12-45. The clause "Discard deletes managed files created since last save" has no subject in Phase 3. See W1. |
| ITEM-21 Page-level undo and redo; native undo in focused field | SATISFIED | ItemPageViewModel.History.cs; ItemPageView.xaml.cs:89-103 |
| ITEM-22 Compact top bar and full-width column, no labels | SATISFIED (Phase 3 scope) | ItemPageView.xaml:14-213. Tags, Contents and Links join in Phases 4 and 5 (deferred). |

No ITEM-* requirement is missing or orphaned within Phase 3's scope. The ITEM-19 and ITEM-20 managed-file clauses are orphaned from every phase's requirement list: Phase 5's `ROADMAP.md` success criterion 5 describes the behaviour, but Phase 5's requirement list does not include ITEM-19 or ITEM-20 (see W1).

## Artifacts and Wiring

- `verify.artifacts` over all 9 PLANs: 8 of 9 plans pass fully. The one failure (03-07, "Missing pattern: SetDeadlineCommand" in `ItemPageViewModel.Properties.cs`) is a false positive. `[RelayCommand] private void SetDeadline` generates `SetDeadlineCommand`, which is consumed at `Views/ItemPageView.xaml.cs:57`. The project builds and `verify.ps1` passes.
- `verify.key-links` over all 9 PLANs: all links verified (23 of 23).
- Level-4 data flow: the draft is seeded from the stored ITEM (`ItemDraft.From`, `ItemPageViewModel.cs:38`), and Save writes through `ItemEditService`. The BACKLOG card reads the stored ITEM on return. Flowing, not static.
- Debt markers (TBD, FIXME, XXX, TODO, HACK, PLACEHOLDER) in `src`, `tests` and `scripts`: none.
- Stubs: none found in the phase's files. Empty handlers and hardcoded data were not found.

## Spec Conflicts and Divergences (flagged, not resolved)

- **C1. Redo in the ITEM PAGE top bar: appears already resolved, the brief's "known conflict" is stale.** `.specs/ui-ux-specs.md:122` (v1.19, §1.11) lists "Undo, Redo, Save", matching §2.1 and ITEM-22. `.planning/STATE.md:109` records the USER's "apply" decision on 2026-11-15. The 03-09-SUMMARY write-back diff that adds Redo to §1.11 is obsolete and should be dropped. USER to confirm.
- **C2. Close "×" at 28 DIPs against the 40-DIP minimum: open.** `ui-ux-specs.md:93` (§1.7, buttons at least 40 DIPs); `Resources/Tokens/Tokens.xaml:80` (`Size.IconButtonSmall` = 28); `Resources/Styles/Buttons.xaml:67-69`. Accepted as an exception in 03-09 and proposed for §1.11. USER decision needed.
- **C3. Deadline selector shows the draft, the spec says the persisted value: open.** `system-use-cases.md`, Set ITEM Deadline main flow step 2 says "persisted Deadline". The code shows the draft (`ViewModels/ItemPageViewModel.Properties.cs:58-59`, decision D-02). The spec change is in the 03-09 write-back list, pending USER confirmation.
- **C4. Phase 3 decisions D-01 to D-13 are not yet in `.specs/`.** `ui-ux-specs.md` is still 1.19 and `system-use-cases.md` is still 1.54. CLAUDE.md requires USER confirmation first. This is a process item, not a code defect.

## Anti-Patterns

| File | Finding | Severity | Notes |
|---|---|---|---|
| `Core/Backlog/ItemEditService.cs` | none | - | Single transaction, no `.Delete(` (ArchitectureTests covers) |
| `Views/DateSelectorView.xaml.cs:137` | `ReportMouseClick` is public for testability | Info | Documented in 03-09; the tests check the decision, the smoke checks the real capture path |
| `ViewModels/ItemPageViewModel.Close.cs` | `_dialogs.Current?.CancelCommand.Execute` before the unsaved dialog | Info | Intended (D-08) |

## Warnings and Items for Decision

- **W1. ITEM-19 and ITEM-20 managed-file clauses have no owning phase requirement.** Mapped to Phase 3 in REQUIREMENTS.md, but the "deletes staged files" and "Discard deletes managed files" clauses need LINKs, which arrive in Phase 5. Phase 5's requirement list omits both IDs. Recommend splitting the clauses into a Phase 5 requirement, or re-mapping ITEM-19 and ITEM-20 to Phase 5 with a note. USER decision.
- **W2.** The Phase 3 decisions (D-01 to D-13) and the spec conflicts C2 and C3 need USER confirmation before `.specs/` changes (CLAUDE.md).
- **W3. Bookkeeping is stale.** REQUIREMENTS.md still lists every ITEM-* row as Pending and unchecked. ROADMAP.md shows Phase 3 at 8/9 "In Progress" with 03-09 unchecked, while 03-09-SUMMARY says "complete". Once the USER's smoke run passes, tick ITEM-01, 02, 07, 08, 09, 10, 21 and 22; ITEM-19 and ITEM-20 after W1. I did not edit these files.

## Gaps Summary

No BLOCKER. No must-have is FAILED, no artifact is missing or a stub, and no key link is broken. The status is `human_needed`, not `passed`, because human items remain (visual checks, the USER-run smoke, and the spec confirmations). The open items are W1 (requirement traceability for ITEM-19 and ITEM-20), W2 and W3, and C2 and C3.

## Human Verification Required

1. Top-bar look and feel: icon set, spacing, right alignment of Undo, Redo and Save (ui-ux-specs §1.11).
2. Title-required peach pill and disabled Save (contrast).
3. Popup and dialog layout: Priority popup, Deadline calendar popup, Reminder dialog (480 DIPs, scrim), one focus ring per tab stop.
4. Real window close (title-bar x, Alt+F4) with unsaved changes; not covered by the smoke.
5. Real Ctrl+Y and Ctrl+Shift+Z in a focused text field; not covered by the smoke.
6. USER-run `scripts/smoke-phase1.ps1 -Scenario All` on the published build (03-09 checkpoint was not run by the USER; one unexplained CreateItem flake was seen and not reproduced).
7. USER decisions on W1, W2, C2 and C3, and confirmation of the spec write-back batch.

---

_Verified: 2026-11-18T13:48:31Z_
_Verifier: Claude (gsd-verifier)_
