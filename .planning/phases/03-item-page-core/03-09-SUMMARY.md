---
phase: 03-item-page-core
plan: 09
subsystem: testing
tags: [smoke, powershell, ui-automation, real-input, item-page]

requires:
  - phase: 03-item-page-core
    provides: the ITEM PAGE with Title, Description, Priority, Deadline and Reminder (03-01..03-08), final automation ids of 03-07 and 03-08
provides:
  - "scripts/smoke-phase1.ps1: scenario ItemEdit (fourteenth) and the helpers Find-InProcess, Wait-AbsentInProcess, Get-ItemStatus, Wait-ItemStatus, Wait-FocusOnDay, Set-ElementFocus, Invoke-MouseDoubleClick, Open-CardByDoubleClick, Wait-Shown, Assert-FocusNot"
  - "Assert-PointReachable now also accepts a window of the app under test (a popup), never a window of another process"
  - "Phase spec write-back list (D-01..D-12) for the USER"
  - "APP FINDING F1: a real mouse click on a day of the Deadline popup calendar does not commit it (ITEM-08 with the mouse)"
affects: [03-item-page-core verification, gap closure for F1, spec write-back]

actuals:
  tokens: 9000
  tasks: 2
  commits: 0
plan_head_before: 95d7b7d89cdde9b4bd05c38706a63c95276c8a08
plan_head_after: 95d7b7d89cdde9b4bd05c38706a63c95276c8a08

requirements-completed: []   # DRAFT: filled in by the continuation once the USER smoke run exists

# Metrics
duration: 70min
completed: 2026-11-17
status: awaiting-user-checkpoint   # DRAFT. Not complete: Task 3 (USER smoke run) is open, and finding F1 is open.
---

# Phase 3 Plan 09: ITEM PAGE Smoke (ItemEdit) Summary (DRAFT, awaiting the USER checkpoint)

**The smoke script gains the real-keyboard and real-mouse scenario `ItemEdit` that drives the whole ITEM PAGE on the real exe (create, Ctrl+T, Title required, Ctrl+S, Priority popup, Deadline calendar, Reminder editor, Ctrl+Z routing, close flow, window close), and its first runs found one genuine app defect: a real mouse click on a calendar day of the Deadline popup selects the day but never commits it.**

> STATUS OF THIS DRAFT. Tasks 1 and 2 are written and were run by the executor. Task 3 (the USER's `verify`, `publish` and `smoke ... -Scenario All` on an idle desktop) has NOT happened. Two things are open besides it: (1) finding F1 makes `ItemEdit` FAIL on the Deadline click until the app is fixed, so the USER's `All` run will end in `FAIL ItemEdit` until then; (2) NOTHING of this plan is committed yet, because the Step 0 commit guard refused to commit on `main` (see "Commit blocker").

## Commit blocker (read first)

The executor was dispatched sequentially on `main` ("SEQUENTIAL=true"). The Step 0 guard of the executor (`gsd_run query git.base-branch --is-protected main` returns `true`) refuses any commit on the protected default branch unless `git.allow_default_branch_commits` is `true` in `.planning/config.json`. `SEQUENTIAL=true` only relaxes the per-agent-branch allow-list of a linked worktree, not this check, and the executor must not change configuration or self-recover with `git update-ref`. So the executor HALTED the commits and left everything below as UNCOMMITTED working-tree changes:

- `scripts/smoke-phase1.ps1` (modified)
- `.planning/phases/03-item-page-core/03-09-SUMMARY.md` (this draft, new)
- `artifacts/publish/win-x64` was rebuilt by `publish.ps1` (untracked, git-ignored area, must stay out of commits)

The orchestrator (or the USER) must either set `git.allow_default_branch_commits: true` or choose a branch, then commit. Suggested commits to keep the plan's one-commit-per-task rule: Task 1 is the version of the script saved at `C:/Users/chris/AppData/Local/Temp/claude/3264a922e07c5f74/26e264ac-1891-43cb-ba8e-b8971898b76e/scratchpad/smoke-phase1.task1.ps1` (tracer only: helpers `Wait-Shown`, `Assert-FocusNot` and the first half of `ItemEdit`; a passing run on the Debug build); Task 2 is the current script. If that scratch copy is gone, commit the current script once as `test(03-09): ...` and say so.

## Performance

- **Duration:** about 70 min (the sandbox runs of the whole smoke take about 6 min each)
- **Started:** 2026-11-17T14:35Z (approx., first read) **Draft written:** 2026-11-17T15:45Z
- **Tasks:** 2 of 3 written (Task 3 is the USER's checkpoint)
- **Files modified:** 1 (`scripts/smoke-phase1.ps1`), plus this SUMMARY

## Accomplishments

- **Task 1 (tracer), as the plan describes:** `$Scenarios['ItemEdit']` after `Persistence`. Real keyboard on the real exe: `Ctrl+N`, `Pay rent`, `Enter` opens the ITEM PAGE with no field focused; `Ctrl+T` focuses and selects the Title; typing enables `ItemPage.Save`; `Ctrl+A`, `Del` shows `ItemPage.TitleRequired` and disables Save; retyping hides it; `Ctrl+S` disables Save and `History.Undo` reads `Nothing to undo`; `Esc` returns to the BACKLOG with the card `Pay the rent`. It printed `PASS ItemEdit` on the Debug build at the first run.
- **Task 2:** the scenario continues on the same sandbox with: card reopened by a real double click; **Priority** with the keyboard (focus the control, `Enter`, popup option `ItemPage.Priority.Highest` exists and has focus, `Down` then `Enter`, `ItemPage.Priority` ItemStatus `High`, reopen and `Esc` closes only the popup, `Page.Item` stays, no `UnsavedDialog.Heading`); **Deadline** by one real mouse click on the calendar day that has focus, then one real click on `ItemPage.Title` with focus within 2 s; **Reminder** editor (`ReminderDialog.Heading` = `Reminder`, real click on the focused day, interval `7`, one real click on `ReminderDialog.Confirm`, `ItemPage.Reminder` ItemStatus ends with `, every 7 days`, `ItemPage.Reminder.Clear` shown); **undo routing** (`Ctrl+Z` in the Title undoes only the typing and `History.Undo` still reads `Undo: Set reminder`; `Ctrl+Z` with focus on `ItemPage.Close` undoes the page step "Set reminder"); **close flow** (`Esc` shows `Unsaved changes` with Save focused, `Esc` cancels and keeps `High`, `Esc` + Discard returns with `Pay the rent`, reopen, `Ctrl+T`, `Pay all rents`, `Esc` + Save returns with `Pay all rents`); **window close (D-08)** (`CloseMainWindow()` with a dirty page shows the dialog, the process still runs after 2 s, Discard exits with code 0 within 15 s, a restart on the same sandbox shows `Pay all rents`).
- New helpers (all `Verb-Noun`, one comment line each): `Find-InProcess`, `Wait-AbsentInProcess`, `Get-ItemStatus`, `Wait-ItemStatus`, `Wait-FocusOnDay`, `Set-ElementFocus`, `Invoke-MouseDoubleClick`, `Open-CardByDoubleClick`, `Wait-Shown`, `Assert-FocusNot`.
- On failure `ItemEdit` kills its own process (and waits for it) in its `finally` instead of calling `Stop-Todo2026`: a failed step can leave a dirty page that holds the window open for 15 s, and `Stop-Todo2026` would then throw a second error that hides the real one.

## Task Commits

**None.** Blocked by the protected-branch guard, see "Commit blocker". Nothing was committed by this plan. `plan_head_before` = `plan_head_after` = `95d7b7d`.

## Executor runs

| Run | Build | Result |
| --- | --- | --- |
| Task 1 tracer, `-Scenario ItemEdit` | Debug | `PASS ItemEdit` |
| Full scenario (Task 2), real mouse click on the calendar day | Debug | `FAIL ItemEdit: one real mouse click on the calendar day did not choose it and close the popup` (finding F1) |
| `scripts/publish.ps1` | Release, self-contained | `PUBLISH PASSED` |
| Full scenario, `-Scenario ItemEdit` | published exe | same `FAIL` as Debug (F1) |
| Full scenario with ONE substitution in a scratch copy of the script: the real click on the day replaced by `Enter` (diagnostic only, never committed, not a pass of the plan) | Debug and published exe | `PASS ItemEdit` on both. Everything after the Deadline step works with real input: the real click on `ItemPage.Title` right after the popup, the real clicks in the Reminder editor (day, then ONE click on Set reminder), the `Ctrl+Z` routing, the close flow and the D-08 window close |
| `-Scenario All` | published exe | thirteen `PASS` (Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence), then `FAIL ItemEdit` (F1), exit code 1. No foreground-guard failure occurred: the desktop was idle |

`scripts/verify.ps1` was not re-run by this plan (no production code was touched; the last full result is 651 passed, 2 skipped, `VERIFY PASSED`, from 03-08).

## App finding F1: a real click on a Deadline calendar day does not commit it (ITEM-08)

- **Observed (Debug and published):** open `ItemPage.Deadline` with a real click, the popup calendar opens with the focus on today's day (`CalendarDayButton`). One real left click (50 ms or 200 ms hold, with or without a prior pointer move, and a second click) on that day: the calendar marks it selected (UI Automation `SelectionItem.IsSelected` is `True`) but the popup stays open and `ItemPage.Deadline` keeps an empty `ItemStatus`. Pressing `Enter` on the same day commits it at once (status `17/11/2026`, popup closed).
- **Why (verified by experiment):** `DateSelectorView` commits on `ButtonBase.Click` of a day button (`OnClick`), and the WPF `Calendar` does not raise `Click` for a real mouse press (it handles the mouse itself and takes the capture); Click only arrives from the keyboard. The in-process tests of 03-02 and 03-07 raise `Click` by hand (`RaiseClick`), so they never saw it. Research assumption A3 ("real mouse capture on a real click is not proven in-process") was the open risk, and this is it.
- **Impact:** with the mouse, the primary input, a USER cannot set a Deadline from the popup calendar; only the keyboard works. The Reminder editor is NOT affected (its Calendar is bound TwoWay to the dialog's working date and the confirm button is separate; the smoke clicked a day and then Set reminder with the real mouse and it worked).
- **Verified fix (a temporary experiment, reverted, `src/` is untouched):** adding, in the `DateSelectorView` constructor, a handler for the left mouse-up that commits the day under the pointer:

```diff
         AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnClick), handledEventsToo: true);
+        AddHandler(UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler(OnMouseUp), handledEventsToo: true);
 ...
+    private void OnMouseUp(object sender, MouseButtonEventArgs e)
+    {
+        var node = e.OriginalSource as DependencyObject;
+        while (node is not null && node is not CalendarDayButton)
+        {
+            node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
+        }
+
+        if (node is CalendarDayButton { DataContext: DateTime date })
+        {
+            Commit(date);
+        }
+    }
```

  With it, the same real click set `17/11/2026` and closed the popup (probe run on a Debug build). It needs a proper TDD cycle (a test that drives a real `MouseLeftButtonUpEvent`, a check that a keyboard `Enter` or a `Click` plus a mouse-up does not double-commit; a double commit is harmless today because an equal draft is a no-op and the popup closes twice, but it should be pinned) and the Reminder editor, which shares the Calendar style, should be re-checked. This executor did not apply it: the plan's only modified file is the script and the plan says an app failure is a finding, never a reason to weaken a check. The next step is a gap-closure plan or a `/gsd-verify-work` fix, then re-run `ItemEdit`.
- **Sandbox of the failing runs:** the runner prints it and keeps it (the five failing sandboxes of this executor were deleted after the diagnosis; a new failing run prints a fresh path).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] `Assert-PointReachable` refused the app's own popup**
- **Found during:** Task 2 (the real click on a calendar day)
- **Issue:** the covered-point guard accepted only the main window as the topmost window at the click point; the Deadline calendar is a Popup, a top-level window of the SAME process, so a click on it would always be refused.
- **Fix:** the guard also accepts a window whose process is the app under test; a window of any other process still refuses the input (T-3-24 is kept).
- **Files modified:** `scripts/smoke-phase1.ps1`
- **Committed in:** not committed (commit blocker)

**2. [Process] A failing ItemEdit kills its own process instead of calling `Stop-Todo2026`** (see Accomplishments). No assertion was touched.

**3. [Process] Popup content is under the main window in UI Automation**, not in a separate top-level window as the plan assumed (a dump of the app's top-level windows showed only `Todo2026`). `Find-InProcess` is therefore built to look in every top-level window of the process (and finds popup content either way), which is a superset of the plan's helper.

**4. [Process] Real click on `ReminderDialog.Confirm`** instead of `Invoke-Element`: the plan names `Invoke-Element`, but 03-04 and 03-08 carry a human-check note for exactly this real click (one click on a day then ONE click on Set reminder), so the smoke performs it with the mouse. It passed.

**Total deviations:** 1 auto-fixed (blocking), 3 process notes. **Impact on plan:** none on scope.

## Issues Encountered

- The Step 0 protected-branch guard blocked every commit (see "Commit blocker").
- The machine locale is Italian (`Superato!`, day names like `martedì`); the smoke reads dates from `ItemStatus` and never formats them in PowerShell, so it is locale independent.
- `smoke-phase1.ps1` is CRLF in the working tree (index LF); the edits kept it CRLF.
- The runner's `catch` kills leftover processes with `$_.Kill()`; with the process already ended it raised "Accesso negato" once and aborted the script before its `exit 1`. Fixed by waiting for the process to end in the scenario's `finally` (Deviation 2).

## Known Stubs

None.

## Threat Flags

None new. T-3-24 (input only to the Todo2026 window under test): every input helper (`Send-Keys`, `Send-Text`, `Invoke-MouseClick`, `Invoke-MouseDoubleClick`) calls `Assert-Foreground` first and refuses a covered point, and the relaxed `Assert-PointReachable` still refuses another process. T-3-25 (sandbox): `ItemEdit` runs in `New-Sandbox` like every scenario, APPDATA inside `%TEMP%`, the copied `Data` folder removed. T-3-26 (window close): the D-08 step answers Discard and asserts exit code 0 within 15 s; every other step ends on a page that closes at once. T-3-SC: no package added.

## Phase spec write-back list

No spec file was edited (CLAUDE.md: decisions are recorded in the specs only after the USER confirms, and a diff is shown first). Spec versions today: `ui-ux-specs.md` 1.19 (consolidated), `system-use-cases.md` 1.54 (consolidated). If every item below is accepted: `ui-ux-specs.md` 1.19 to 1.20 and `system-use-cases.md` 1.54 to 1.55 (one bump for the whole batch). The diffs are copied from the SUMMARY of the plan that implemented each decision.

### `ui-ux-specs.md` (1.19 to 1.20)

**D-01 (Title required message; plan 03-03)** - section 1.11, new bullet after "No field labels":

```diff
 - **No field labels.** A field's purpose is made clear by its position and formatting. ...
+- **Required fields.** While the ITEM PAGE Title is blank or whitespace-only, the message "A title is required to save." is shown directly under the Title field, in secondary text on a `Color.Pastel.Peach` pill (no saturated color); Save is disabled and its tooltip carries the same sentence. The unsaved-changes dialog states the same sentence while its Save is disabled. The message disappears as soon as the Title has a visible character.
```

**D-11 (initial focus and Ctrl+T; plan 03-03)** - section 2.4 Rules, two new bullets:

```diff
 - When focus enters Contents, the caret goes to its start.
+- When the ITEM PAGE opens, no field has focus; the first Tab stop is the close control.
+- `Ctrl+T` (`EditItem.EditTitle`) moves focus to the Title field and selects its text.
```

**D-03 (page-history step names; plan 03-06)** - section 2.1 Rules, after "A step is named ...":

```diff
 - A step is named "<verb> '<Title>'" (Title cut to 39 characters plus an ellipsis beyond 40).
+- A step of the page history is named for the edit it reverts: "Edit title", "Edit description", "Set priority '<value>'" (the new value), "Set deadline", "Clear deadline", "Set reminder", "Clear reminder", "Refresh reminder".
```

**D-04 (text step granularity and native undo scope; plan 03-06)** - section 2.1 Rules, the ITEM PAGE bullet:

```diff
-- On the ITEM PAGE, while a text field has focus, `Ctrl+Z` and `Ctrl+Y` / `Ctrl+Shift+Z` perform the field's native text undo and redo. The page-history action applies when no text field has focus, and always when the button is clicked.
+- On the ITEM PAGE, while a text field has focus, `Ctrl+Z` and `Ctrl+Y` / `Ctrl+Shift+Z` perform only the field's native text undo and redo (nothing happens when the field has nothing to undo or redo). The page-history action applies when no text field has focus, and always when the button is clicked. All the typing of one focus visit of a text field is one page-history step, recorded when focus leaves the field or another action runs; the Undo button already offers it while the USER types. The native undo of a field covers only the current focus visit: it is empty when the page opens, when the field gains focus, and after a page-history Undo or Redo or a Save.
```

**D-05 / D-06 (unsaved-changes dialog and Reminder editor; plan 03-04)** - section 1.11 "Dialogs", appended to the bullet:

```diff
-... The Archive/Delete dialog has the heading "Archive or delete?", the ITEM Title, and the buttons Cancel, Delete (neutral), Archive (primary, rightmost, initial focus). `Tab` cycles only over the dialog's controls. ...
+... The Archive/Delete dialog has the heading "Archive or delete?", the ITEM Title, and the buttons Cancel, Delete (neutral), Archive (primary, rightmost, initial focus). The unsaved-changes dialog has the heading "Unsaved changes", the text "Save your changes before closing?" and the buttons Cancel (secondary), Discard (neutral) and Save (primary, rightmost); Save has the initial focus, or Cancel while Save is disabled because the Title is blank, in which case the dialog also states "A title is required to save." The Reminder editor has the heading "Reminder", a date selection (required), a recurring-interval field with the placeholder "Repeat every … days (optional)" that accepts a whole number from 1 to 2147483647, and the buttons Cancel, "Clear reminder" (neutral, only when a Reminder is set) and "Set reminder" (primary); while no date is chosen or the interval is not valid, "Set reminder" is disabled and a hint under the field says "Choose a date." or "Enter a whole number of days, 1 or more."; `Esc` cancels and `Enter` in the interval field confirms. `Tab` cycles only over the dialog's controls. ...
```

**D-06 (keys without registry rows; plan 03-04)** - section 2.1 Rules:

```diff
-- Keys that a rule of this section assigns to a dialog (e.g. `Esc` in the Undo/Redo confirmation) are bound in that dialog's view and need no Action Registry row.
+- Keys that a rule of this document assigns to a dialog (e.g. `Esc` in the Undo/Redo confirmation, `Esc` and `Enter` in the Reminder editor, §1.11) are bound in that dialog's view and need no Action Registry row.
```

**D-06 (Reminder control text; plan 03-04)** - section 1.11 "Compact properties in the top bar", appended: "The Reminder control shows its date, followed by ", every N days" for a recurring Reminder (", every day" for an interval of 1). Dates use the short date format of the USER's regional settings."

**D-07 (selectors open as popups; first Esc closes only the popup; plan 03-07)** - section 2.4 Rules, new bullets:

```diff
+- The Priority selector and the Deadline date selection control open as popups anchored below their top-bar control. A click outside, or the first `Esc`, closes the popup without a change (that `Esc` does not close the ITEM PAGE); choosing a value closes it and returns focus to the control.
+- In the date selection control, the arrow keys move between days; a click, `Enter` or `Space` chooses the day. Its "Clear" button is shown only while a Deadline is set.
```

NOTE for D-07 given finding F1: "a click ... chooses the day" is the intended behavior and the spec text stays correct, but it is NOT true of the build until F1 is fixed. Confirm D-07 only together with the F1 fix, or after it.

**D-10 (top bar details; plan 03-08)** - section 1.11, the ITEM PAGE bullet:

```diff
-- **ITEM PAGE (editable).** The top bar holds, in this order: close, Priority (icon), Deadline (icon, plus date when set), Reminder (icon, plus date when set), Undo, Redo, Save. The column below holds Title, Description, Tags, Contents and Links.
+- **ITEM PAGE (editable).** The top bar holds, in this order: close, Priority (icon), Deadline (icon, plus date when set), Reminder (icon, plus date when set), Undo, Redo, Save. Close and the properties are left-aligned; Undo, Redo and Save are right-aligned, with the free space between them. The Priority icon is `flag`. The Deadline and Reminder controls are followed by their small circular "×" (and, for an expired recurring Reminder, the `arrow-path` refresh icon before the "×"), 28 DIPs wide: an explicit exception to the 40-DIP button height of §1.7, as §2.4 calls them small. An expired Deadline or Reminder has no other special style on the ITEM PAGE. The column below holds Title, Description, Tags, Contents and Links.
```

Flag for the USER (cross-section tension, not a conflict between documents): §1.7 "Buttons: generous height (at least 40 DIPs)" and §2.4 "Small circular '×'"; the D-10 diff records the exception explicitly.

### `system-use-cases.md` (1.54 to 1.55)

**D-02 (selectors show the draft, not the persisted value; plan 03-07)** - three diffs:

```diff
-2. The SYSTEM opens a date selection control, showing the ITEM's persisted Deadline as the current selection if one is set, or the not-set state otherwise.
+2. The SYSTEM opens a date selection control, showing the Deadline of the ITEM PAGE's draft as the current selection if one is set, or the not-set state otherwise.
```

```diff
-2. The SYSTEM makes the Priority selector editable and displays the ITEM's persisted Priority as the selected value.
+2. The SYSTEM makes the Priority selector editable and displays the Priority of the ITEM PAGE's draft as the selected value.
```

```diff
-2. The SYSTEM opens the Reminder editor dialog showing the ITEM's current Reminder date, or the not-set state, and its current recurring interval, or an empty interval.
+2. The SYSTEM opens the Reminder editor dialog showing the Reminder date of the ITEM PAGE's draft, or the not-set state, and its recurring interval, or an empty interval.
```

(For the USER to decide whether to include: step 2 of *Edit ITEM Title* and *Edit ITEM Description* also say "persisted"; the field always shows the draft, which equals the persisted value until the first edit.)

**D-06 (overflow-safe Refresh; plan 03-04)** - *Set ITEM Reminder* Additional Information, appended to the RefreshReminder bullet: "When the next occurrence would fall after the last representable date, Refresh is not exposed."

**D-08 (application close with unsaved changes; plan 03-05)** - *Close ITEM PAGE* Additional Information, a new bullet after the one on the hidden menu:

```diff
 * While the ITEM PAGE is open, the DASHBOARD navigation menu is hidden: this UC is the only way out of the ITEM PAGE (see *Open ITEM for Editing*, *Open ITEM for Viewing*).
+* Closing the application window while the ITEM PAGE has unsaved changes runs the same check and dialog (alternate flow 2b): Save or Discard then closes the application, Cancel (or a failed save) keeps it open with the draft. A dialog already open is cancelled first; while the unsaved-changes dialog is open, a further close request changes nothing. With no unsaved changes the application closes at once.
```

**D-09 (line breaks in Title and Description; plan 03-01)** - *Edit ITEM Title* and *Edit ITEM Description*, Additional Information:

```diff
-* Title is a single line of text.
+* Title is a single line of text. Line breaks in pasted text become single spaces when the edit is committed (the field loses focus or another action runs) and again at *Save ITEM*, as in *Create New ITEM*.
```

```diff
-* Description is a single line of text.
+* Description is a single line of text. Line breaks in pasted text become single spaces when the edit is committed and again at *Save ITEM*.
```

**D-12 (expiry evaluated without a timer; plan 03-08)** - *Set ITEM Reminder*, Additional Information:

```diff
-* Expiration and Refresh availability are evaluated on the current draft Reminder, so a Reminder changed to an expired date in the draft can be refreshed before saving.
+* Expiration and Refresh availability are evaluated on the current draft Reminder, so a Reminder changed to an expired date in the draft can be refreshed before saving. They are evaluated when the draft changes and when an action runs; the ITEM PAGE does not re-evaluate them by itself when the date changes while it is open.
```

### No spec change

D-13 (already specified: *Undo Last Change* Additional Information, Save empties the BACKLOG's Undo history as well), D-14, D-15 (this plan's smoke scenario) and D-16 are implementation decisions.

Coverage check against the plan: D-01, D-02, D-03, D-04, D-05, D-06, D-07, D-08, D-09, D-10, D-11 and D-12 each have a spec file, a section and a diff above.

## USER smoke run

NOT YET RUN. Task 3 is open; the continuation adds here, verbatim, the last 20 lines of the USER's `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All` output, with the `Scenarios run:` line of the fourteen names, `SMOKE PASSED`, and no `FAIL` line. Until F1 is fixed that run ends with `FAIL ItemEdit: one real mouse click on the calendar day did not choose it and close the popup`.

## Next Phase Readiness

- Blocked on: (1) the commit decision (config flag or branch), (2) F1 (a fix and its re-run), (3) the USER's Task 3 run. The thirteen earlier scenarios are green on the published exe.
- End-of-phase human checks for the verifier are listed in the plan (03-02 to 03-08 look, D-13 UAT note); the real-mouse items of 03-02, 03-04 and 03-07 are now covered by the smoke except F1.

## Self-Check: PENDING

Not run: nothing is committed, and the SUMMARY is a draft. The continuation must verify, after committing: `scripts/smoke-phase1.ps1` exists and holds `$Scenarios['ItemEdit']` (14 scenarios), the acceptance greps (3, 2, 3, 1 measured at the draft), and the commits.

---
*Phase: 03-item-page-core*
*Draft written: 2026-11-17*
