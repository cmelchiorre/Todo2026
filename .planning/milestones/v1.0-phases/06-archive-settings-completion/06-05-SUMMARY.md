---
phase: 06-archive-settings-completion
plan: 05
subsystem: ui
tags: [wpf, mvvm, item-page, read-only, viewing-mode, keyboard, tab-order]

requires:
  - phase: 06-03
    provides: ItemPageMode Viewing, init-only ItemPageViewModel.IsReadOnly, BacklogFixture.NewViewPage, read-only Title/Description
provides:
  - ItemPageViewModel.CanModifyProperties, IsTagEntryEnabled, CanModifyContents (all !IsReadOnly)
  - Viewing gates on SetPriority, SetDeadline, ClearDeadline, EditReminder, RefreshReminder, ClearReminder, RemoveTag, SelectSuggestionOrCommit, CancelTagEntry, EditLink
  - Edit() returns at once in Viewing mode (one central guard for every draft edit)
  - Tag commit, paste and accepted suggestion add nothing and create no TAG in Viewing mode; no suggestion list; no badge drag
  - Contents never dirty or synced in Viewing mode; editor IsReadOnly and toolbar IsEnabled bound to the page mode
  - Up/Down skip a field that cannot take the focus (TagBarView.FocusEntry returns bool)
affects: [06-06, ui-07-keyboard-audit, tab-stop-tests, spec-write-back-06-26]

actuals:
  tokens: 11833
  tasks: 2
  commits: 4
plan_head_before: 03f6d34fb91d9c05c782930941e409b005c76de5
plan_head_after: 21836ddb39ed763444e65c24c6ed64e473009c09

tech-stack:
  added: []
  patterns:
    - "Viewing gate: one bool property per area (CanModifyProperties, IsTagEntryEnabled, CanModifyContents) bound OneTime in XAML and used as the RelayCommand CanExecute, combined with the existing condition through a private Can* method"
    - "Defence in depth: Edit() returns at once when IsReadOnly, so a command run past its CanExecute never changes the draft"
    - "Focus map skips a target whose Focus() returns false, instead of special-casing the mode"

key-files:
  created: []
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - src/Todo2026.App/Views/ItemPageView.xaml.cs
    - src/Todo2026.App/Views/TagBarView.xaml
    - src/Todo2026.App/Views/TagBarView.xaml.cs
    - src/Todo2026.App/Views/ContentsEditorView.xaml
    - tests/Todo2026.Tests/ItemPageViewingTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs
    - tests/Todo2026.Tests/TagBadgeRenderingTests.cs

key-decisions:
  - "The property gate is !IsReadOnly only, not also !_dialogs.IsOpen: adding the dialog check would grey the top-bar controls of an editable page while a dialog is open, a visible change the plan forbids. EditReminder keeps its existing dialog check in its body"
  - "Edit() returns at once in Viewing mode: one guard covers properties, tags, Contents links and Links even when a command is executed past its CanExecute"
  - "Tag commit, paste and accepted suggestion return before TagService.EnsureForItem in Viewing mode, otherwise a viewed page would create a TAG in the global store (a write path the Edit() guard does not reach)"
  - "A viewed page gets no TagReorderController: its badges cannot be dragged (the move would be a no-op anyway, but the drag feedback would suggest it is possible)"
  - "Up/Down skip a field whose Focus() fails, so the rule holds for any disabled field, not only for Viewing mode"
  - "MarkContentsDirty and SyncContents are no-ops in Viewing mode: a viewed page never marks itself dirty"

patterns-established:
  - "ViewHost in ItemPageViewingTests: a real ItemPageView over BacklogFixture.NewViewPage with TAGs, embedded link and LINKs, using the fixture's fake launcher (never the real browser)"

requirements-completed: [ARCH-02, ARCH-08]

coverage:
  - id: D1
    description: "On a viewed ITEM the Priority, Deadline and Reminder controls and the Deadline x, Reminder refresh and x show the stored values but are disabled, not focusable, refuse UI Automation Invoke, and their commands cannot execute; running them anyway changes nothing and opens no editor"
    requirement: ARCH-02
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#Tracer_ViewingPage_PropertyCommandsCannotExecute_AndTheStoredValuesAreShown"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewedPage_InTheWindow_PropertyControlsAreDisabled_AndShowTheStoredValues"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#EditablePage_PropertyCommandsStillExecute"
        status: pass
    human_judgment: false
  - id: D2
    description: "On a viewed ITEM the tag entry and every badge x are disabled; no tag command changes the draft, the history or the store (no TAG created); typing '#w' opens no suggestion list"
    requirement: ARCH-02
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewingPage_TagCommandsDoNothing_AndTypingOpensNoSuggestions"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewedPage_TagBarAndContents_AreReadOnly"
        status: pass
    human_judgment: false
  - id: D3
    description: "The Contents editor of a viewed ITEM is read-only, its toolbar is disabled, EditLink (Ctrl+K) cannot execute, typing and formatting commands change nothing, ContentsDirty stays false; a plain click on an embedded link opens it through the TargetOpener"
    requirement: ARCH-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewedPage_TagBarAndContents_AreReadOnly"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewingPage_ContentsNeverBecomeDirty"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewedPage_PlainClickOnAnEmbeddedLink_OpensIt"
        status: pass
    human_judgment: false
  - id: D4
    description: "Up and Down move between Title, Description and Contents on a viewed ITEM, skipping the disabled tag entry"
    requirement: ARCH-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewedPage_UpAndDown_MoveBetweenTheFields_SkippingTheDisabledTagEntry"
        status: pass
    human_judgment: false
  - id: D5
    description: "UI-07: the Tab cycle of a viewed ITEM PAGE with every property, two TAGs and two LINKs visits only enabled interactive controls (Close, read-only Title and Description, Contents, the two LINK captions) and none of the disabled ones"
    requirement: ARCH-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnAViewedItemPage_VisitsOnlyInteractiveControls"
        status: pass
    human_judgment: false
  - id: D6
    description: "ARCH-08, D-04: on the viewed ITEM PAGE a badge whose TAG name has no TAG renders on Brush.Pastel.Lavender; an existing TAG keeps its color"
    requirement: ARCH-08
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TagBadgeRenderingTests.cs#ViewedItemPage_BadgeOfAMissingTag_RendersTheNeutralLavenderBadge"
        status: pass
    human_judgment: false
  - id: D7
    description: "The muted look of the disabled controls, real typing in every field, real clicks on every top-bar control, and a real plain click on an embedded web link opening the browser on the Debug build"
    requirement: ARCH-02
    verification: []
    human_judgment: true
    rationale: "The plan's <human-check>: the visual result and real mouse and keyboard input on the running app need a human at the end of the phase"

duration: 10min
completed: 2026-11-30
status: complete
---

# Phase 6 Plan 05: Read-only ITEM PAGE field controls Summary

**On a viewed ITEM the Priority, Deadline and Reminder controls, the tag entry, the badge "x" buttons and the Contents toolbar are disabled, and the Contents editor is read-only. Every modifying command is gated on `!IsReadOnly`, and `Edit()` returns at once as a central backstop. A viewed page never creates a TAG and never marks its Contents dirty. Up/Down skip the disabled tag entry. The Tab cycle visits only enabled controls, and a missing TAG shows the neutral Lavender badge.**

## Performance

- **Duration:** 10 min
- **Started:** 2026-11-30T17:02:28Z
- **Completed:** 2026-11-30T17:12:54Z
- **Tasks:** 2 (both TDD: RED then GREEN; Task 1 is the tracer)
- **Files modified:** 11 (8 source, 3 test), all inside the plan's `files_modified`

## Accomplishments

- **Properties (Task 1, tracer).** `CanModifyProperties => !IsReadOnly` is the CanExecute of `SetPriority`, `SetDeadline` and `EditReminder`. `ClearDeadline`, `RefreshReminder` and `ClearReminder` combine it with their existing condition. The Priority and Deadline buttons have no command, so they bind `IsEnabled` to the gate (`Mode=OneTime`). The other four buttons are disabled by their commands. All six still show the stored values.
- **Central guard.** `Edit()` returns at once when `IsReadOnly`, so a command run past its CanExecute never changes the draft. `EditReminderAsync` also returns before it opens the editor.
- **Tags (Task 2).** `IsTagEntryEnabled` and a private `CanModifyTags()` gate `RemoveTag`, `SelectSuggestionOrCommit` and `CancelTagEntry`. Commit, paste and an accepted suggestion all return before `TagService.EnsureForItem`. Suggestions never open. `TagBarView` binds the entry's `IsEnabled`, ignores keys and pastes on a viewed page, and creates no badge drag controller.
- **Contents (Task 2).** `CanEditLink` adds `!IsReadOnly`, so the registry's Ctrl+K is inert. `MarkContentsDirty` and `SyncContents` do nothing in Viewing mode. `ContentsEditorView` binds the RichTextBox `IsReadOnly` to the page mode, so the Phase 5 plain-click link opening applies. It binds the toolbar's `IsEnabled` to `CanModifyContents`.
- **Focus (Task 2).** `TagBarView.FocusEntry()` now returns `bool`. Down from the Description and Up from the first line of the Contents fall through to the next field when the entry cannot take the focus.

## Task Commits

1. **Task 1 (tracer): a viewed ITEM shows its Priority, Deadline and Reminder but none of them can be changed.** RED `624822a` (test), GREEN `1264c09` (feat)
2. **Task 2: Tags and Contents read only, focus movement, Tab cycle and the neutral badge on the viewed page.** RED `c5d1d96` (test), GREEN `21836dd` (feat)

## TDD Gate Compliance

- **Task 1 RED (`624822a`).** Two target tests failed on their planned assertions:
  - `Tracer_ViewingPage_PropertyCommandsCannotExecute_AndTheStoredValuesAreShown` at `Assert.IsFalse(page.SetPriorityCommand.CanExecute(Priority.Low))`;
  - `ViewedPage_InTheWindow_PropertyControlsAreDisabled_AndShowTheStoredValues` at `Assert.IsFalse(button.IsEnabled)`.

  There were no build or load faults. `EditablePage_PropertyCommandsStillExecute` passed; it pins the editable page. **GREEN (`1264c09`):** 69 of 69 on the Task 1 filter.
- **Tracer gate:** interactive run, `human_verify_mode: end-of-phase`, automated-only `<verify>`. The verify was re-run after GREEN and passed, so the plan expanded to Task 2 without a checkpoint.
- **Task 2 RED (`c5d1d96`).** Six target tests failed on their planned assertions:
  - `RemoveTag` CanExecute;
  - "a viewed page never marks itself dirty";
  - "the tag entry is disabled";
  - "a plain click is the open gesture on a read-only editor";
  - Down from the Description landing on the tag entry instead of the Contents;
  - `ItemPage.TagEntry` in the viewed Tab cycle.

  `ViewedItemPage_BadgeOfAMissingTag_RendersTheNeutralLavenderBadge` already passed. It pins behavior rather than drives it: D-04 was wired in Phase 4 through the shared badge converters. **GREEN (`21836dd`):** 106 of 106 on the Task 2 filter, then `scripts/verify.ps1` printed `VERIFY PASSED`: 1954 passed, 0 failed, 2 ignored (skips that were already there).
- `gsd_run check tdd-red-evidence` was not run because the classifier does not support MSTest console output (same as 06-01..06-03). The semantic assessment above comes from the actual test output.

## Files Created/Modified

- `src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs`: `CanModifyProperties`, the combined CanExecute members, and the `Edit()` and `EditReminderAsync` guards.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs`: `IsTagEntryEnabled`, `CanModifyTags()`, gated commands, the commit, paste and suggestion guards, and no suggestions.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs`: `CanModifyContents`, `CanEditLink` with `!IsReadOnly`, and the dirty and sync no-ops.
- `src/Todo2026.App/Views/ItemPageView.xaml`: Priority and Deadline `IsEnabled` bound to the gate.
- `src/Todo2026.App/Views/ItemPageView.xaml.cs`: Up/Down skip a field that cannot take the focus.
- `src/Todo2026.App/Views/TagBarView.xaml(.cs)`: entry `IsEnabled`, `FocusEntry()` returning `bool`, read-only key and paste handling, no drag controller on a viewed page.
- `src/Todo2026.App/Views/ContentsEditorView.xaml`: editor `IsReadOnly` and toolbar `IsEnabled` bound to the page mode.
- `tests/Todo2026.Tests/ItemPageViewingTests.cs`: 9 new tests and a `ViewHost` (a real view over a viewed page, with the fake launcher).
- `tests/Todo2026.Tests/TabStopTests.cs`: `TabCycle_OnAViewedItemPage_VisitsOnlyInteractiveControls`.
- `tests/Todo2026.Tests/TagBadgeRenderingTests.cs`: a viewed-page row. `InsertArchivedWithTags` now returns the ITEM, and `BadgeTexts` takes the automation id.

## Decisions Made

- **The property gate is `!IsReadOnly` alone.** Adding `!_dialogs.IsOpen`, as `CanModifyLinks` does, would grey the top-bar controls of an editable page whenever a dialog is open. That is a visible change the plan rules out ("An editable ITEM PAGE behaves exactly as before"). The modal dialog already blocks those controls. `EditReminderAsync` keeps its own dialog check.
- **One central backstop.** `Edit()` returns at once in Viewing mode. A RelayCommand's `Execute` does not check `CanExecute`, so this covers every edit path (properties, tags, Contents links, Links), including a direct `Execute`.
- **No TAG creation from a viewed page.** `AddTag` calls `TagService.EnsureForItem` before `Edit()`, so the `Edit()` guard alone would still let a viewed page create a TAG in the global store. The guard therefore sits in `CommitTagText` and `OnSuggestionAccepted`.
- **No badge drag on a viewed page.** `TagBarView` creates no `TagReorderController` when the page is read only. The drop would change nothing, but the drag feedback would suggest it could.
- **Focus skipping is generic.** Up/Down skip any field whose `Focus()` fails, rather than testing the mode. They still move only between the four named fields (D-10).

## Decisions needing spec write-back

These need the USER's confirmation in the end-of-phase batch (plan 06-26). `.specs/` was not edited.

1. **`.specs/ui-ux-specs.md` §1.11, bullet "ITEM PAGE (read-only)"**, continued from 06-03 (D-10). Intended addition:
   > The disabled controls are: Priority, Deadline and Reminder, with the Deadline "×", the Reminder refresh and its "×"; Undo, Redo and Save; the tag entry and every badge "×"; the whole Contents toolbar; the Links grip, pencil, "×", "Add link" and "New document". They keep showing their values. The badges cannot be dragged. The Contents editor is read-only: a plain click on an embedded link opens it, and Ctrl+K and the formatting shortcuts do nothing. Up/Down move between Title, Description and Contents, skipping the disabled tag entry.
2. **`.specs/ui-ux-specs.md` §2.4 Rules, Up/Down between the ITEM PAGE fields.** Intended refinement:
   > A field that cannot take the focus (the disabled tag entry of a page opened for viewing) is skipped; the focus goes on to the next field in the order Title, Description, Tags, Contents.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] Guard before TAG creation in the tag commit path**
- **Found during:** Task 2 (test design).
- **Issue:** The plan gates the tag commands, but `CommitTagEntry`, `PasteTagText` and an accepted suggestion call `TagService.EnsureForItem` before the draft edit. Without a guard, a viewed page could write a new TAG to the store (T-06-11).
- **Fix:** `CommitTagText` and `OnSuggestionAccepted` return when the page is read only. The unit test asserts that the store snapshot is unchanged.
- **Files modified:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs`
- **Committed in:** `21836dd`

**2. [Rule 2 - Missing critical] Central guard in `Edit()`**
- **Found during:** Task 1.
- **Issue:** CommunityToolkit `RelayCommand.Execute` does not check `CanExecute`, so a gated command run directly would still edit the draft.
- **Fix:** `Edit()` returns at once when `IsReadOnly`. It is tested by running every property and tag command past its CanExecute.
- **Committed in:** `1264c09`

**3. [Rule 3 - Blocking] CA1861 analyzer error in the new Tab-cycle test**
- **Found during:** Task 2 RED build.
- **Fix:** The inline array became the static field `ViewedPageReadableStops`.
- **Committed in:** `c5d1d96`

---

**Total deviations:** 3 auto-fixed (2 missing critical, 1 blocking).
**Impact on plan:** none on scope. The two Rule 2 guards close write paths the plan's threat T-06-11 is about.

## Issues Encountered

- As in 06-03, the plan ledger and start time were kept in the session scratchpad. `commits: 4` was measured with `git rev-list --count 03f6d34..HEAD` before this SUMMARY commit.
- No WPF focus flake showed up. The Up/Down focus test, the viewed Tab cycle and the full `verify.ps1` suite all passed on their first run.

## Known Stubs

None.

## Threat Flags

None. No new network, file or trust-boundary surface. T-06-11 is mitigated and tested: every property, tag and Contents command is gated, `Edit()` has a backstop, the editor is read-only, the controls are disabled, the page never marks itself dirty, and no TAG is created. T-06-SC: no package added.

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- The read-only ITEM PAGE is complete together with the Phase 5 mode-aware Links: ROADMAP Phase 6 success criterion 1 (modifying actions disabled, Open LINK working, neutral badge) is covered by tests.
- The end-of-phase human check stays open. On the Debug build, open an archived ITEM and:
  - try to type in every field and click every top-bar control: nothing changes;
  - plain-click an embedded web link: it opens;
  - press Up/Down: the focus moves between Title, Description and Contents.

## Self-Check: PASSED

- FOUND: every file in key-files.modified.
- FOUND on this branch: `624822a`, `1264c09`, `c5d1d96`, `21836dd` (`git log 03f6d34..HEAD`).
- Acceptance criteria:
  - Task 1: `IsReadOnly` in `Properties.cs` 3 (≥1); the filtered run 69/69.
  - Task 2: `TabCycle_OnAViewedItemPage` 1; `IsReadOnly` in `Tags.cs` 1 (≥1); `scripts/verify.ps1` printed `VERIFY PASSED`.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-11-30*
