---
phase: 03-item-page-core
plan: 08
subsystem: ui
tags: [wpf, reminder, refresh, top-bar, tab-stops, tdd]

requires:
  - phase: 03-item-page-core
    provides: ReminderRules and ReminderDraft (03-01); ReminderEditorDialogViewModel and its view (03-04); page history and PushStep (03-06); Edit(stepName, change), the Priority and Deadline top bar, Style.IconButton.CircularSmall, TabStopTests with 13 states (03-07)
provides:
  - ITEM PAGE Reminder control (ItemPage.Reminder, bell icon plus "date, every N days") opening the Reminder editor on the DRAFT Reminder
  - EditReminderCommand, ClearReminderCommand, RefreshReminderCommand, HasReminder, ReminderText, IsRefreshAvailable on ItemPageViewModel
  - DateText.FormatReminder(ReminderDraft)
  - ItemPage.Reminder.Refresh (Icon.Refresh, Heroicons arrow-path) and ItemPage.Reminder.Clear small circular buttons
  - Tests that pin the whole top bar order, the full-width label-free column and the Tab order; TabStopTests audits 14 states
affects: [03-09 smoke and end-of-phase look]

requirements-completed: [ITEM-09, ITEM-10, ITEM-22]

actuals:
  tokens: 14000
  tasks: 3
  commits: 4
plan_head_before: d6b44098ccd91074fccbae69b465238faa085936
plan_head_after: d7bdff22f860f6e223e45baa869665dc737da14d

tech-stack:
  added: []
  patterns:
    - "Every Reminder change (Set, Clear, Refresh) goes through Edit(stepName, change): one named page step, an equal draft is a no-op, nothing is written before Save"
    - "A control that disappears with what it acts on moves the focus to its parent control in a Click handler (Deadline x, Reminder refresh, Reminder x)"
    - "Expiry and Refresh availability are plain computed properties read against ItemEditService.Today(), re-notified when the draft changes; no timer"

key-files:
  created: []
  modified:
    - src/Todo2026.App/Services/DateText.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - src/Todo2026.App/Views/ItemPageView.xaml.cs
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Icons.README.md
    - tests/Todo2026.Tests/ItemPageViewModelTests.cs
    - tests/Todo2026.Tests/ItemPageViewTests.cs
    - tests/Todo2026.Tests/ItemPageFlowTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs

key-decisions:
  - "The Reminder editor is awaited before Edit runs; a dialog already open makes the command a no-op instead of letting DialogHost.ShowAsync throw"
  - "Refresh re-checks ReminderRules.IsRefreshable when the command runs (the day may have moved, D-12) and does nothing when it no longer holds"
  - "The Refresh icon and the Reminder x keep the keyboard focus on the Reminder control when they collapse, as the Deadline x already does"
  - "No change was needed to the top-bar layout of 03-07 (two-panel Grid, star spacer, full-width StackPanel): Task 3 only pins it with tests"

patterns-established:
  - "Top-bar order test: every visible button on the row of Close, sorted by left edge, must equal the planned id list"

coverage:
  - id: D1
    description: "The USER sets a recurring Reminder from the top bar through the editor, the control reads the date plus ', every 7 days', Save writes it and the BACKLOG card carries it"
    requirement: ITEM-09
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageFlowTests.cs#ReminderSetInTheEditor_IsSaved_AndTheCardCarriesIt"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#SettingAReminder_ChangesOnlyTheDraftReminder_AndAddsOneStep, #EditReminder_OpensTheEditorOnTheDraftReminder, #ReminderText_IsDateThenTheRecurrence"
        status: pass
    human_judgment: false
  - id: D2
    description: "Confirming the same Reminder changes nothing and adds no step, Clear in the editor and the small x clear date and interval, Cancel changes nothing, the Deadline never changes"
    requirement: ITEM-09
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#ConfirmingTheSameReminder_ChangesNothing, #ClearInTheEditor_ClearsTheReminder, #CancelInTheEditor_ChangesNothing, #ClearReminderX_OnlyWithAReminder_ClearsDateAndInterval"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#RefreshAndClear_AreShownOnlyWhenTheyApply"
        status: pass
    human_judgment: false
  - id: D3
    description: "Refresh exists only for an expired, recurring DRAFT Reminder with a next occurrence; it moves the draft date to the next occurrence after today, keeps the interval, writes nothing before Save, and is evaluated on the draft and again when it runs"
    requirement: ITEM-10
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#Refresh_IsAvailableOnlyForAnExpiredRecurringDraftReminder (5 rows), #Refresh_AdvancesTheDraftDate_KeepsTheInterval_WritesNothing, #Refresh_IsEvaluatedOnTheDraft, #Refresh_WhenTodayMovedAndTheReminderIsNoLongerExpired_DoesNothing"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#RefreshAndClear_AreShownOnlyWhenTheyApply"
        status: pass
    human_judgment: false
  - id: D4
    description: "Top bar order close, Priority, Deadline x, Reminder refresh x, free space, Undo Redo Save at the page edge; full-width column with placeholders and no label; Tab order top bar then Title then Description; one focus indicator per Tab stop with an expired recurring Reminder"
    requirement: ITEM-22
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#TopBar_HasTheSpecOrder_PropertiesLeft_ActionsRight, #Column_IsFullWidth_WithPlaceholdersAndNoLabels, #TabOrder_FollowsTheTopBarThenTheColumn"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#NoFocusableElement_KeepsTheDefaultFocusVisual and #EveryTabStop_StillShowsAnIndicator (14 audited states)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Look of the finished top bar and column (soft pastel surfaces, one indigo ring when tabbing, no dotted rectangle, date format equal to the BACKLOG card, a long Title or Description scrolling on one line without truncating the stored text, top bar on one row at the minimum window size)"
    verification: []
    human_judgment: true
    rationale: "Visual match, real keyboard focus rings, text scrolling of an over-long single line and the minimum-window behaviour are judged by eye in the end-of-phase check; the stored text itself is never altered by the layout"

duration: 11min
completed: 2026-11-17
status: complete
---

# Phase 3 Plan 08: ITEM PAGE Reminder Summary

**The ITEM PAGE top bar gets its Reminder control (bell plus "date, every N days") that opens the Reminder editor on the draft, a small "x" and an arrow-path Refresh icon for an expired recurring Reminder, all through the single `Edit` path, and the finished top bar, full-width column and Tab order are pinned by tests.**

## Performance

- **Duration:** about 11 min
- **Started:** 2026-11-17T15:16:54Z
- **Completed:** 2026-11-17T15:28Z
- **Tasks:** 3 (1 tracer, 2 TDD)
- **Files modified:** 10 (no file created), plus this SUMMARY
- **Tests at the end:** 651 passed, 2 skipped (pre-existing), `VERIFY PASSED`

## Accomplishments

- Tracer: `ItemPage.Reminder` button (bell icon, text from `DateText.FormatReminder`, empty when there is no Reminder) -> `EditReminderCommand` awaits `ReminderEditorDialogViewModel(Draft.Reminder, Today())` -> null changes nothing, a null Reminder is step "Clear reminder", otherwise step "Set reminder" (an equal draft is no step) -> Save -> a fresh BACKLOG card with `HasExpiredReminder`. Verified end to end before expansion (`verify.ps1`: 638 passed, `VERIFY PASSED`).
- `ItemPage.Reminder.Clear` (tooltip "Clear reminder") shown only with a Reminder; `ItemPage.Reminder.Refresh` (tooltip "Refresh reminder", `Icon.Refresh` = Heroicons v2.2.0 `arrow-path`, README row) shown only while the draft Reminder is expired, recurring and has a next occurrence. Both use `Style.IconButton.CircularSmall`; neither opens anything; the focus stays on the Reminder control when they collapse.
- `IsRefreshAvailable` is `ReminderRules.IsRefreshable(Draft.Reminder, _editService.Today())` read on demand and re-notified when the draft changes; `RefreshReminder` re-checks it when it runs and then moves only the draft date with `ReminderRules.NextOccurrenceAfter`, keeping the interval, as step "Refresh reminder". No timer exists (grep 0).
- Top bar, column and Tab order are asserted against ui-ux-specs 1.11 (order, right-aligned actions at the page edge and the Inset.Page plus Inset.Panel from the window, the free space as the widest gap, full-width fields, placeholders, no label, Tab order). `TabStopTests` audits a 14th state, "ITEM PAGE, Reminder expired and recurring", and asserts the Reminder, refresh and "x" are among its stops.

## Task Commits

1. **Task 1 (tracer): Reminder control through the editor** - `6d77e3e` (feat)
2. **Task 2 RED: refresh and "x" tests with a compiling skeleton** - `fe583ca` (test); **GREEN** - `54a463c` (feat)
3. **Task 3: top bar, column and Tab-order pins, 14th audited state** - `d7bdff2` (test; no GREEN commit, see below)

**Plan metadata:** the `docs(03-08)` commit that adds this SUMMARY (not counted in `commits`).

## TDD Evidence

**Tracer (Task 1):** tests and implementation together (69/69 in the task filter), then the tracer gate re-ran `scripts/verify.ps1` end to end (638 passed, 2 skipped, `VERIFY PASSED`): tracer verified end to end, expansion continued.

**Task 2 RED** (`fe583ca`, filter `ItemPageViewModelTests|ItemPageViewTests|ReminderRulesTests|IconTests|DesignTokenTests`): 10 failed, 94 passed, 1 skipped, 105 total. A skeleton (`IsRefreshAvailable` never true, `RefreshReminder` and `ClearReminder` no-ops with default enablement) was committed with the tests so they compile.
- The five `Refresh_IsAvailableOnlyForAnExpiredRecurringDraftReminder` rows failed on `Assert.IsFalse(page.RefreshReminderCommand.CanExecute(null))` (no Reminder yet, so the command must be disabled; the skeleton command is always enabled).
- `Refresh_AdvancesTheDraftDate_...`, `Refresh_IsEvaluatedOnTheDraft`, `Refresh_WhenTodayMoved...` failed on `Assert.IsTrue(page.IsRefreshAvailable)` (an expired recurring Reminder must be refreshable).
- `ClearReminderX_OnlyWithAReminder_ClearsDateAndInterval` failed on `Assert.IsFalse(page.ClearReminderCommand.CanExecute(null))` (nothing to clear must disable it).
- `RefreshAndClear_AreShownOnlyWhenTheyApply` failed on `Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.Reminder.Clear"))` (no such control yet).
- Semantic assessment: every failing target executed and failed on a planned assertion for the planned reason; none failed on compile, setup or discovery. Honest note: the first assertion that trips in the five DataRow rows is the enablement check (before the interesting row values), so the rows prove the enablement contract in RED and the row values only in GREEN. `gsd check tdd-red-evidence` was not run: `workflow.tdd_mode` is off and the localised (Italian) MSTest console output is none of its supported formats; the assessment is manual.

**Task 2 GREEN** (`54a463c`): filter plus `TabStopTests` 108/108 passed; `verify.ps1` 648 passed, 2 skipped, `VERIFY PASSED`.

**Task 3 RED:** there was none. The three layout tests and the new `TabStopTests` state passed on arrival (45/45 in the filter `ItemPageViewTests|TabStopTests|DesignTokenTests|KeyboardFlowTests`), because plan 03-07 had already built the two-panel top bar with the star column and the full-width label-free column, and Task 2 added the last controls in the right order. They are regression pins, not RED, and were committed as one `test(03-08)` commit with no GREEN commit (nothing to implement). To show that the pins have teeth, a temporary mutation (left top-bar column `*` -> `Auto`, so Save no longer sits at the page edge) made `TopBar_HasTheSpecOrder_PropertiesLeft_ActionsRight` fail on "Save is at the right edge of the page"; the mutation was reverted before the commit (the XAML diff of that commit is empty). `verify.ps1` after Task 3: 651 passed, 2 skipped, `VERIFY PASSED`.

## Files Created/Modified

- `src/Todo2026.App/Services/DateText.cs` - `FormatReminder(ReminderDraft)`
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs` - Reminder members, `EditReminderAsync`, `RefreshReminder`, `ClearReminder`, notifications in `RaisePropertiesChanged`
- `src/Todo2026.App/Views/ItemPageView.xaml(.cs)` - Reminder, refresh and "x" buttons after the Deadline group; focus handlers
- `src/Todo2026.App/Resources/Tokens/Icons.xaml`, `Icons.README.md` - `Icon.Refresh`
- `tests/Todo2026.Tests/ItemPageViewModelTests.cs` - 6 Reminder editor cases and 5 refresh/clear tests (9 test methods, 5 DataRow rows)
- `tests/Todo2026.Tests/ItemPageViewTests.cs` - refresh/clear visibility, top-bar order, full width, Tab order, `SetReminderThroughTheEditor` helper
- `tests/Todo2026.Tests/ItemPageFlowTests.cs` - the tracer flow
- `tests/Todo2026.Tests/TabStopTests.cs` - 14th state and the assertion that its Reminder controls are audited

## Decisions Made

- `EditReminderAsync` returns without doing anything when a dialog is already open, because `DialogHost.ShowAsync` throws; the Reminder button is not reachable behind the dialog scrim, so this only guards a direct call.
- `ReminderText` formats N with `CultureInfo.CurrentCulture` and no group separator ("every 7 days"); the date goes through `DateText.Format`, so it equals the card.
- The refresh edit is written as one lambda over the draft (`reminder with { Date = next }`), so it can change nothing but the date.

## Decisions needing a spec write-back

No spec file was edited. The orchestrator writes these back after the USER confirms.

**D-10 (top bar details; gap G10)** - `ui-ux-specs.md` (v1.19 -> 1.20; take the next version if the diffs of 03-04, 03-06 and 03-07 are applied first) section 1.11, the ITEM PAGE bullet:

```diff
-- **ITEM PAGE (editable).** The top bar holds, in this order: close, Priority (icon), Deadline (icon, plus date when set), Reminder (icon, plus date when set), Undo, Redo, Save. The column below holds Title, Description, Tags, Contents and Links.
+- **ITEM PAGE (editable).** The top bar holds, in this order: close, Priority (icon), Deadline (icon, plus date when set), Reminder (icon, plus date when set), Undo, Redo, Save. Close and the properties are left-aligned; Undo, Redo and Save are right-aligned, with the free space between them. The Priority icon is `flag`. The Deadline and Reminder controls are followed by their small circular "×" (and, for an expired recurring Reminder, the `arrow-path` refresh icon before the "×"), 28 DIPs wide: an explicit exception to the 40-DIP button height of §1.7, as §2.4 calls them small. An expired Deadline or Reminder has no other special style on the ITEM PAGE. The column below holds Title, Description, Tags, Contents and Links.
```

Flag for the USER (cross-section tension, not a conflict between documents): §1.7 "Buttons: generous height (at least 40 DIPs)" and §2.4 "Small circular '×'"; the diff records the exception explicitly.

**D-12 (expiry evaluated without a timer; gap G12)** - `system-use-cases.md` (v1.54 -> 1.55) *Set ITEM Reminder*, Additional Information:

```diff
-* Expiration and Refresh availability are evaluated on the current draft Reminder, so a Reminder changed to an expired date in the draft can be refreshed before saving.
+* Expiration and Refresh availability are evaluated on the current draft Reminder, so a Reminder changed to an expired date in the draft can be refreshed before saving. They are evaluated when the draft changes and when an action runs; the ITEM PAGE does not re-evaluate them by itself when the date changes while it is open.
```

D-06 (control text) is in plan 03-04's diff; D-03 (Reminder step names "Set reminder", "Clear reminder", "Refresh reminder") in plan 03-06's; D-02 (editor seeded with the draft) in plan 03-07's.

## Probe coverage (ITEM-22)

- **Encoding (backstop truth):** a long Title or Description stays on one line and scrolls inside its full-width field; the stored text is never truncated. The single-line, full-width field is asserted (`Column_IsFullWidth_...`: widths equal the column, `MaxLines="1"`, `AcceptsReturn="False"` in the XAML); the scrolling of an over-long line is not asserted in-process and is left to the end-of-phase human check (D5 above).
- **Concurrency (assumption, flagged):** the layout is static; at the minimum window size the top bar is expected to stay on one row. Not tested here; check by eye at the end of the phase (the widest bar is Deadline set plus an expired recurring Reminder, whose text "date, every 7 days" is the longest control).
- Adjacency, empty, ordering and idempotency: covered by `TopBar_HasTheSpecOrder_...` (each "x" and the refresh icon right after their control, and in Tab order by `TabOrder_FollowsTheTopBarThenTheColumn`), `ReminderText_IsDateThenTheRecurrence` and `RefreshAndClear_...` (icon only when unset), and by the unchanged D-11 rule (no popup or dialog open, no field focused on opening).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] Focus after the refresh icon and the Reminder "x" collapse**
- **Found during:** Task 2
- **Issue:** both controls collapse after acting (the refresh once the Reminder is no longer expired, the "x" with the Reminder), which would drop the keyboard focus to nothing, the same hole 03-07 closed for the Deadline "x".
- **Fix:** `Click` handlers in the page view constructor move the focus to the Reminder control; asserted by `RefreshAndClear_AreShownOnlyWhenTheyApply`.
- **Files modified:** `src/Todo2026.App/Views/ItemPageView.xaml.cs` (not in the plan's `files_modified`)
- **Committed in:** `54a463c`

**2. [Process] `ItemPageViewModel.cs` was not modified**
- The plan asks to notify `HasReminder`, `ReminderText`, `IsRefreshAvailable` and the commands when `Draft` changes in `ItemPageViewModel.cs`. Since 03-07 `RaiseDraftChanged` already calls `RaisePropertiesChanged` (in `ItemPageViewModel.Properties.cs`), which is where the notifications were added; one place, no duplicate.

**3. [Process] Task 3 had no RED and no GREEN commit** - see TDD Evidence; the layout was already as specified, so Task 3 is one test commit of regression pins (with a mutation check). Nothing fabricated.

**4. [Process] The Task 2 RED commit carries a skeleton** of `IsRefreshAvailable`, `RefreshReminder` and `ClearReminder`, replaced in the GREEN commit.

---

**Total deviations:** 1 auto-fixed (missing critical), 3 process notes. **Impact on plan:** none on scope; the one extra file is a three-line focus handler.

## Issues Encountered

- The machine locale is Italian: `dotnet test` prints `Superato!`/`Non superato`, so the plan's `fails_when` text "Passed!" cannot match literally; `VERIFY PASSED` and the numeric summary were used.
- The worktree guard refuses git commands joined with `&&`/`;` or with `$(...)`, so git calls were issued as separate plain commands; the plan ledger `gsd-plan-head-before-03-08` in the worktree git dir was written with the verified spawn HEAD (`d6b4409`).
- No WPF focus flake occurred in the three full `verify.ps1` runs. `.claude/settings.local.json` shows modified (line-ending artifact) and was never staged.

## Known Stubs

None. The Task 2 skeleton was replaced by the real members in the GREEN commit.

## Threat Flags

None new. T-3-22 (Refresh only when `ReminderRules.IsRefreshable` on the draft, re-checked when it runs, overflow gives no refresh, draft only) is mitigated and covered by the five `Refresh_IsAvailable...` rows (including interval 2147483647), `Refresh_AdvancesTheDraftDate_...` and `Refresh_WhenTodayMoved...`; T-3-23 (a Reminder edit never changes the Deadline) by `SettingAReminder_...`, `ClearInTheEditor_...`, `ClearReminderX_...` and `Refresh_AdvancesTheDraftDate_...`, which assert the Deadline unchanged; T-3-SC: no package added, `Icon.Refresh` comes from the pinned Heroicons v2.2.0 tag (`arrow-path`).

## User Setup Required

None - no external service configuration required.

## Human check (end of phase)

Debug build, an ITEM with a past recurring Reminder and a Deadline: the top bar reads close, flag "Medium", calendar date "x", bell "date, every 7 days", refresh, "x" on the left and Undo, Redo, Save on the right; soft pastel surfaces, no saturated color, one indigo ring when tabbing, no dotted rectangle; Title in the large font and Description below, both full width with only their placeholders; the date format matches the BACKLOG card. Also: a very long Title and Description scroll on one line without losing text; shrink the window to its minimum and check the top bar stays on one row; with a real mouse, one click on a day then ONE click on "Set reminder" in the Reminder editor confirms (mouse capture, carried from 03-04).

## Next Phase Readiness

The ITEM PAGE of Phase 3 is complete: Title, Description, Priority, Deadline and Reminder edit one draft with one history and one Save. Plan 03-09 (smoke and end-of-phase look) can drive `ItemPage.Reminder`, `ItemPage.Reminder.Refresh` and `ItemPage.Reminder.Clear` by automation id and read the value from `ItemStatus` of `ItemPage.Reminder`. No blockers.

## Self-Check: PASSED

- Modified files exist (no file was created by this plan besides this SUMMARY); `Icon.Refresh` is in `Icons.xaml` and the README.
- Commits `6d77e3e`, `fe583ca`, `54a463c`, `d7bdff2` are in the history of HEAD (`git rev-list --count d6b4409..HEAD` = 4 before this SUMMARY).
- Acceptance greps returned the planned counts (Task 1: 1, 1, 2, 1, 1; Task 2: 1, 1, 3, 1, 0 and 0, 2, 5, 1; Task 3: 3, 14, 0); `scripts/verify.ps1` printed `VERIFY PASSED` (651 passed, 0 failed, 2 pre-existing skips).

---
*Phase: 03-item-page-core*
*Completed: 2026-11-17*
