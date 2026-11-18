---
phase: 03-item-page-core
plan: 09
subsystem: testing
tags: [smoke, powershell, ui-automation, real-input, item-page, calendar]

requires:
  - phase: 03-item-page-core
    provides: the ITEM PAGE with Title, Description, Priority, Deadline and Reminder (03-01..03-08), final automation ids of 03-07 and 03-08
provides:
  - "scripts/smoke-phase1.ps1: scenario ItemEdit (fourteenth) and its helpers, with real keyboard and real mouse input"
  - "Assert-PointReachable accepts a window of the app under test (a popup), never a window of another process"
  - "Fix for F1: a real mouse click on a Deadline calendar day picks it (DateSelectorView)"
  - "Phase spec write-back list (D-01..D-12) with diffs, pending the USER's confirmation"
affects: [03-item-page-core verification, spec write-back]

actuals:
  tasks: 3
  commits: 3
  tests: "653 passed, 0 failed, 2 skipped (verify.ps1, VERIFY PASSED)"

requirements-completed: []   # ITEM-08 (mouse path) is now covered by the smoke; the verifier marks it complete

# Metrics
duration: ~2 h (executor 70 min, continuation 60 min)
completed: 2026-11-18
status: complete
---

# Phase 3 Plan 09: ITEM PAGE Smoke (ItemEdit) Summary

**The smoke script gains the real-keyboard and real-mouse scenario `ItemEdit`, which drives the whole ITEM PAGE on the real exe. Its first runs found one app defect (F1: a real mouse click on a Deadline calendar day did not pick it). F1 is fixed with tests, and `scripts/smoke-phase1.ps1 -Scenario All` passes on the published build.**

## Outcome

| Check | Result |
| --- | --- |
| `scripts/verify.ps1` | VERIFY PASSED: 653 passed, 0 failed, 2 skipped (651 before, plus 2 new F1 tests) |
| `scripts/smoke-phase1.ps1 -Scenario ItemEdit`, Debug build | `PASS ItemEdit`, `SMOKE PASSED` (after the F1 fix) |
| `scripts/publish.ps1` | PUBLISH PASSED |
| `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All`, second run | all 14 PASS (Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence, ItemEdit), `SMOKE PASSED` |

One run of `-Scenario All` on the published build, right after publishing, failed `CreateItem` with the focus on the window pane instead of `Capture.Title`. The same scenario passed alone on both builds, and the next full run passed all 14. It is recorded as an unexplained desktop-timing flake; it did not recur in the full run that followed or in the two solo runs.

## Commits (branch `gsd/phase-03-item-page-core`)

- `917a897` test(03-09): add ItemEdit smoke scenario for the ITEM PAGE
- `f5eecde` docs(03-09): draft summary and session continuity
- `48f7a63` fix(03-09): a real mouse click on a Deadline calendar day picks it (F1)

The executor could not commit on `main` (protected-branch guard, `git.allow_default_branch_commits` is off). Instead of changing config, the work went to a local feature branch.

## App finding F1 (fixed): a real click on a Deadline calendar day did not pick it

- **Observed:** a real left click on a day of the Deadline popup calendar selected the day visually but kept the popup open and left the Deadline empty. Enter on the same day worked.
- **Cause (verified by experiment in the executor's run and by the fix):** the WPF Calendar captures the mouse on press, so the day button never gets its own mouse-up and its `Click` is not raised. `DateSelectorView` picked days only on `Click`, so only the keyboard worked. The existing tests raised `Click` by hand, so they could not see this.
- **Fix (`src/Todo2026.App/Views/DateSelectorView.xaml.cs`):** the selector records the day button under the press, and on release picks that day if the release is over the same button (hit test by position). A new `ReportMouseClick` method holds the decision. A `_commitPending` flag makes one gesture report once, even when `Click` also fires. `ReportMouseClick` is `public` because the test project has no `InternalsVisibleTo`.
- **Tests (`tests/Todo2026.Tests/DateSelectorViewTests.cs`):** `MouseClickOnADay_PicksIt_ButAPressAndReleaseOnDifferentDaysPicksNothing` and `MouseClickThatAlsoRaisesClick_ReportsTheDayOnce`.
- **Residual risk:** the tests check the decision, not the real capture path. The real capture path is covered by the `ItemEdit` smoke, which now passes with a real click.
- The Reminder editor uses the same Calendar style and was not changed. The smoke's real click on a Reminder day and on Set reminder passes.

## Deviations from Plan

1. **[Blocking] `Assert-PointReachable` refused the app's own popup.** The covered-point guard accepted only the main window; the Deadline popup is a top-level window of the same process. The guard now also accepts a window of the app under test. A window of another process is still refused (T-3-24).
2. **[Process] A failing `ItemEdit` kills its own process** instead of calling `Stop-Todo2026`, so the real error is not hidden by a second error.
3. **[Process] Popup content lives under the main window in UI Automation**, so `Find-InProcess` searches every top-level window of the process.
4. **[Process] The Reminder confirm is a real click**, not `Invoke-Element`, as the 03-04 and 03-08 human-check notes require.
5. **[Process] The Task 3 checkpoint was run by the continuation, not by the USER.** It was run on the published build with an idle desktop. The end-of-phase human checks in the verifier's list (look and feel, D-13 UAT note) are still open for the USER.

## Decisions taken without the USER (CLAUDE.md: spec changes still need confirmation)

- **D-07 (popup selection by click) is now true of the build.** The spec text is correct after the F1 fix. Confirm D-07 with the batch below.
- **Redo in the ITEM PAGE top bar (open spec conflict from STATE.md).** Decision: keep Redo, because REQUIREMENTS ITEM-22 and `ui-ux-specs.md` §2.1 both include it, and only §1.11 omits it. Proposed diff: add "Redo" after "Undo" in the §1.11 ITEM PAGE top-bar list (this matches the order implemented in 03-08).
- **28-DIP small "×" against the 40-DIP minimum (§1.7).** Decision: accept the D-10 exception as written. The "×" is a small circular icon inside the top bar, as §2.4 says. Follow-up for the UI review: give the "×" a 40-DIP hit area around a 28-DIP visual. Not implemented here, to keep this plan to F1.

## Phase spec write-back list (pending the USER's confirmation)

No spec file was edited. If the USER accepts every item, `ui-ux-specs.md` goes from 1.19 to 1.20 and `system-use-cases.md` from 1.54 to 1.55, in one batch. Diffs are copied from the summaries of the plans that implemented each decision (03-03, 03-04, 03-05, 03-06, 03-07, 03-08).

### `ui-ux-specs.md` (1.19 to 1.20)

**D-01 (Title required message; 03-03)** - section 1.11, new bullet after "No field labels":

```diff
 - **No field labels.** A field's purpose is made clear by its position and formatting. ...
+- **Required fields.** While the ITEM PAGE Title is blank or whitespace-only, the message "A title is required to save." is shown directly under the Title field, in secondary text on a `Color.Pastel.Peach` pill (no saturated color); Save is disabled and its tooltip carries the same sentence. The unsaved-changes dialog states the same sentence while its Save is disabled. The message disappears as soon as the Title has a visible character.
```

**D-11 (initial focus and Ctrl+T; 03-03)** - section 2.4 Rules, two new bullets:

```diff
 - When focus enters Contents, the caret goes to its start.
+- When the ITEM PAGE opens, no field has focus; the first Tab stop is the close control.
+- `Ctrl+T` (`EditItem.EditTitle`) moves focus to the Title field and selects its text.
```

**Redo in the top bar (decision above; 1.11)** - ITEM PAGE bullet: add "Redo" after "Undo" in the list of top-bar controls.

**D-03 (page-history step names; 03-06)** - section 2.1 Rules, after "A step is named ...":

```diff
 - A step is named "<verb> '<Title>'" (Title cut to 39 characters plus an ellipsis beyond 40).
+- A step of the page history is named for the edit it reverts: "Edit title", "Edit description", "Set priority '<value>'" (the new value), "Set deadline", "Clear deadline", "Set reminder", "Clear reminder", "Refresh reminder".
```

**D-04 (text step granularity and native undo scope; 03-06)** - section 2.1 Rules, the ITEM PAGE bullet:

```diff
-- On the ITEM PAGE, while a text field has focus, `Ctrl+Z` and `Ctrl+Y` / `Ctrl+Shift+Z` perform the field's native text undo and redo. The page-history action applies when no text field has focus, and always when the button is clicked.
+- On the ITEM PAGE, while a text field has focus, `Ctrl+Z` and `Ctrl+Y` / `Ctrl+Shift+Z` perform only the field's native text undo and redo (nothing happens when the field has nothing to undo or redo). The page-history action applies when no text field has focus, and always when the button is clicked. All the typing of one focus visit of a text field is one page-history step, recorded when focus leaves the field or another action runs; the Undo button already offers it while the USER types. The native undo of a field covers only the current focus visit: it is empty when the page opens, when the field gains focus, and after a page-history Undo or Redo or a Save.
```

**D-05 / D-06 (unsaved-changes dialog and Reminder editor; 03-04)** - section 1.11 "Dialogs", appended to the bullet:

```diff
-... The Archive/Delete dialog has the heading "Archive or delete?", the ITEM Title, and the buttons Cancel, Delete (neutral), Archive (primary, rightmost, initial focus). `Tab` cycles only over the dialog's controls. ...
+... The Archive/Delete dialog has the heading "Archive or delete?", the ITEM Title, and the buttons Cancel, Delete (neutral), Archive (primary, rightmost, initial focus). The unsaved-changes dialog has the heading "Unsaved changes", the text "Save your changes before closing?" and the buttons Cancel (secondary), Discard (neutral) and Save (primary, rightmost); Save has the initial focus, or Cancel while Save is disabled because the Title is blank, in which case the dialog also states "A title is required to save." The Reminder editor has the heading "Reminder", a date selection (required), a recurring-interval field with the placeholder "Repeat every … days (optional)" that accepts a whole number from 1 to 2147483647, and the buttons Cancel, "Clear reminder" (neutral, only when a Reminder is set) and "Set reminder" (primary); while no date is chosen or the interval is not valid, "Set reminder" is disabled and a hint under the field says "Choose a date." or "Enter a whole number of days, 1 or more."; `Esc` cancels and `Enter` in the interval field confirms. `Tab` cycles only over the dialog's controls. ...
```

**D-06 (keys without registry rows; 03-04)** - section 2.1 Rules:

```diff
-- Keys that a rule of this section assigns to a dialog (e.g. `Esc` in the Undo/Redo confirmation) are bound in that dialog's view and need no Action Registry row.
+- Keys that a rule of this document assigns to a dialog (e.g. `Esc` in the Undo/Redo confirmation, `Esc` and `Enter` in the Reminder editor, §1.11) are bound in that dialog's view and need no Action Registry row.
```

**D-06 (Reminder control text; 03-04)** - section 1.11 "Compact properties in the top bar", appended: "The Reminder control shows its date, followed by ", every N days" for a recurring Reminder (", every day" for an interval of 1). Dates use the short date format of the USER's regional settings."

**D-07 (selectors open as popups; 03-07)** - section 2.4 Rules, new bullets:

```diff
+- The Priority selector and the Deadline date selection control open as popups anchored below their top-bar control. A click outside, or the first `Esc`, closes the popup without a change (that `Esc` does not close the ITEM PAGE); choosing a value closes it and returns focus to the control.
+- In the date selection control, the arrow keys move between days; a click, `Enter` or `Space` chooses the day. Its "Clear" button is shown only while a Deadline is set.
```

**D-10 (top bar details; 03-08)** - section 1.11, the ITEM PAGE bullet:

```diff
-- **ITEM PAGE (editable).** The top bar holds, in this order: close, Priority (icon), Deadline (icon, plus date when set), Reminder (icon, plus date when set), Undo, Redo, Save. The column below holds Title, Description, Tags, Contents and Links.
+- **ITEM PAGE (editable).** The top bar holds, in this order: close, Priority (icon), Deadline (icon, plus date when set), Reminder (icon, plus date when set), Undo, Redo, Save. Close and the properties are left-aligned; Undo, Redo and Save are right-aligned, with the free space between them. The Priority icon is `flag`. The Deadline and Reminder controls are followed by their small circular "×" (and, for an expired recurring Reminder, the `arrow-path` refresh icon before the "×"), 28 DIPs wide: an explicit exception to the 40-DIP button height of §1.7, as §2.4 calls them small. An expired Deadline or Reminder has no other special style on the ITEM PAGE. The column below holds Title, Description, Tags, Contents and Links.
```

### `system-use-cases.md` (1.54 to 1.55)

**D-02 (selectors show the draft, not the persisted value; 03-07)** - three diffs:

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

**D-06 (overflow-safe Refresh; 03-04)** - *Set ITEM Reminder* Additional Information, appended to the RefreshReminder bullet: "When the next occurrence would fall after the last representable date, Refresh is not exposed."

**D-08 (application close with unsaved changes; 03-05)** - *Close ITEM PAGE* Additional Information, a new bullet after the one on the hidden menu:

```diff
 * While the ITEM PAGE is open, the DASHBOARD navigation menu is hidden: this UC is the only way out of the ITEM PAGE (see *Open ITEM for Editing*, *Open ITEM for Viewing*).
+* Closing the application window while the ITEM PAGE has unsaved changes runs the same check and dialog (alternate flow 2b): Save or Discard then closes the application, Cancel (or a failed save) keeps it open with the draft. A dialog already open is cancelled first; while the unsaved-changes dialog is open, a further close request changes nothing. With no unsaved changes the application closes at once.
```

**D-09 (line breaks in Title and Description; 03-01)** - *Edit ITEM Title* and *Edit ITEM Description*, Additional Information:

```diff
-* Title is a single line of text.
+* Title is a single line of text. Line breaks in pasted text become single spaces when the edit is committed (the field loses focus or another action runs) and again at *Save ITEM*, as in *Create New ITEM*.
```

```diff
-* Description is a single line of text.
+* Description is a single line of text. Line breaks in pasted text become single spaces when the edit is committed and again at *Save ITEM*.
```

**D-12 (expiry evaluated without a timer; 03-08)** - *Set ITEM Reminder*, Additional Information:

```diff
-* Expiration and Refresh availability are evaluated on the current draft Reminder, so a Reminder changed to an expired date in the draft can be refreshed before saving.
+* Expiration and Refresh availability are evaluated on the current draft Reminder, so a Reminder changed to an expired date in the draft can be refreshed before saving. They are evaluated when the draft changes and when an action runs; the ITEM PAGE does not re-evaluate them by itself when the date changes while it is open.
```

### No spec change

D-13 (already specified: *Undo Last Change* Additional Information, Save empties the BACKLOG's Undo history as well), D-14, D-15 (this plan's smoke scenario) and D-16 are implementation decisions.

## Next Phase Readiness

- Plan 03-09 is complete. Phase 3 is ready for verification (`/gsd-verify-work 3`, or the verifier) and for the end-of-phase human checks.
- Open for the USER: confirm the spec batch above (one bump for each document), and the end-of-phase look-and-feel checks. Real Ctrl+Z in a Debug build is covered by the smoke's `UndoRedo` and `ItemEdit` scenarios.
- Open product item (not in this plan): the Phase 2 window placement issue at DPI 96 on a secondary monitor. The window opened off-screen in one run of this session and not in the next; the placement fix is still open.

## Self-Check

- `scripts/smoke-phase1.ps1` contains `$Scenarios['ItemEdit']`; 14 scenarios run in `-Scenario All`.
- `scripts/verify.ps1`: VERIFY PASSED (653 passed, 0 failed, 2 skipped).
- Commits `917a897`, `f5eecde`, `48f7a63` exist on `gsd/phase-03-item-page-core`.

---
*Phase: 03-item-page-core*
*Completed: 2026-11-18*
