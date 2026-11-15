---
status: complete
phase: 02-backlog-core
source: [02-VERIFICATION.md]
started: 2026-11-12T18:00:00Z
updated: 2026-11-12T20:30:00Z
---

## Current Test

[testing complete]

## Tests

### 1. Capture dialog look (02-01): click "New item"
expected: Dimmed scrim, centred white rounded panel, grey placeholders "Title" and "Add a description..." with no labels, caret already in Title, Create muted until a visible character is typed, Cancel adds no card
result: pass

### 2. Real keyboard flow (02-02): Ctrl+N, Tab, Ctrl+2, click on dimmed menu, Esc, Ctrl+N + Title + Enter, Esc on ITEM PAGE
expected: Dialog opens with caret in Title; Tab cycles Title, Description, Cancel, Create and never reaches the menu; Ctrl+2 and menu clicks do nothing; Esc closes the dialog and focus returns to "New item"; Enter creates and opens the ITEM PAGE without the menu; Esc returns to the BACKLOG with the ITEM first
result: issue
reported: |
  Step 2: Tab x6 gave Title, Description, Cancel, then the whole "New item" panel, then Title, Description, Cancel (Create never focused).
  Step 5: after Esc the focus is on the whole main area, not on the "New item" button.
  Steps 1, 3, 4, 6, 7 not reported as problems (assumed pass).
severity: major

### 3. Undo/Redo (02-03): create three ITEMs, hover Undo, Ctrl+Z x3, Ctrl+Y, Ctrl+3 then Ctrl+Z, open an ITEM then Ctrl+Z
expected: Circular arrows left of "New item" with tooltip "Undo: Create '...'"; cards disappear one by one with no toast; Undo muted when empty; Redo brings the card back with a soft glow; same arrows and working Ctrl+Z on Settings; Ctrl+Z does nothing on the ITEM PAGE
result: pass
note: |
  Only step 7 was commented on; other steps assumed pass. The comment led to an approved behaviour change (see Gaps, "Undo confirmation").

### 4. Card look (02-04): several ITEMs, one with a long Title and Description, one SCHEDULED, one with an expired Deadline
expected: White rounded softly shadowed cards 16 DIPs apart; SCHEDULED pale yellow with clock icon; one-line Title ellipsis; two-line Description ellipsis with full-text tooltip; shadow lifts on hover in about 150 ms; expiry shown as a calm peach pill
result: pass
note: |
  Expiry pill not testable in the UI until Phase 3 (no way to set Deadline/Reminder); covered by unit tests only.

### 5. Real double-click (02-04): double-click a card's text; double-click the Status icon
expected: ITEM PAGE opens with the menu hidden and Esc returns; double-click on the Status icon flips Status twice and never opens the ITEM PAGE
result: pass

### 6. Archive/Delete (02-05): three ITEMs, click the archive-box icon on one
expected: Dialog names the ITEM and explains Archive vs Delete in one line; Cancel, Delete (plain) and Archive (accent, focused); Esc changes nothing; Archive on the middle card removes it with no toast and the others keep order, Ctrl+Z restores it in the middle; Delete removes at once with no second question and Undo is muted
result: pass

### 7. Default order (02-06): three ITEMs, one SCHEDULED and not first; press "Default order" twice
expected: Sort-icon button on the right under the title; SCHEDULED card moves to top; Undo tooltip "Undo: Default order"; second press moves nothing and Undo still names the same step
result: pass

### 8. Manual drag (02-07): about 15 ITEMs; drag by the grip, drop, Esc during a drag, drop on the start slot, double-click the grip, relaunch the app
expected: Grip faint, brightens on hover with move cursor; dragged card dims, translucent copy follows the pointer, thin accent line shows the slot, list auto-scrolls near the edge; drop lands on the line and Ctrl+Z restores; Esc snaps back with no step; same-slot drop does nothing; double-click on the grip does not open the ITEM PAGE; the dragged order survives relaunch
result: pass

### 9. Published-build smoke (VALIDATION): run scripts/publish.ps1 then scripts/smoke-phase1.ps1 -Scenario All
expected: Green. NOTE: no Phase 2 scenario exists in the smoke script (the plans refer to a plan "02-08" that was never created), so this only re-checks Phase 1 on the published exe; the Phase 2 flow on the self-contained build (create, archive, delete, reorder, relaunch) must be exercised by hand
result: pass

### 10. Window closed with a dialog open (backstop, 02-01/02-02)
expected: Closing the main window while the capture dialog is open exits with code 0 and creates nothing
result: pass

### 11. Rapid mixed operations (backstop, 02-03)
expected: Create, toggle, archive, move and Ctrl+Z/Ctrl+Y quickly in a row in the Debug build: no LiteDB threading error, no card list showing uncommitted or stale state
result: pass

### 12. Failed Create notice (backstop, 02-01)
expected: With the store made unwritable (e.g. read-only store file), Create in the capture dialog shows the notice "The ITEM could not be created" with a plain cause and "Your data is unchanged."; BACKLOG unchanged; no ITEM page opens
result: pass
note: |
  Provoked by denying file creation (icacls WD,AD) in the Data folder while the app ran; restored afterwards (verified no explicit ACE left, Todo2026.db unchanged at 81920 bytes). Banner at the top of the BACKLOG page: "The ITEM could not be created" + "Todo2026 has no permission to read and write this folder or its data file." + "Your data is unchanged." Card count unchanged.

## Summary

total: 12
passed: 11
issues: 1
pending: 0
skipped: 0
blocked: 0

## Gaps

- truth: "Tab inside a dialog cycles only over its controls (Title, Description, Cancel, Create)"
  status: failed
  reason: "User reported: the whole dialog panel takes a Tab stop between Cancel and Title. Create is skipped while the Title is empty; that part is expected (CanCreate is false, a disabled button is not a tab stop), so the UAT expectation needs the Title filled in."
  severity: major
  test: 2
  root_cause: "DialogOverlay.xaml hosts the dialog view in a bare <ContentControl>, which is focusable and a tab stop by default (suspected; fix = Focusable=False)."
- truth: "After a dialog closes with Esc, focus returns to the invoking button (New item)"
  status: failed
  reason: "User reported: focus lands on the whole main area."
  severity: major
  test: 2
  root_cause: "Suspected two causes: (1) DashboardView.xaml hosts ActivePage in a bare <ContentControl> that takes focus as the fallback; (2) the New item button is still disabled while its async command finishes, and the 3 Input-priority retries in DialogOverlay.RestoreFocus run before the command state is requeried (CommandManager requery runs at Background). Fix idea: Focusable=False on both ContentControls, and restore focus when the invoker becomes enabled. In-process tests passed, so they do not reproduce it."
- truth: "The active DASHBOARD menu entry is highlighted with Color.Accent (ui-ux-specs menu section)"
  status: failed
  reason: "User reported: the blue highlight hugs the icon and text with no padding. After a mouse click a second blue outline with more padding appears around the entry while the tight background stays. Same for Ctrl+2 and Ctrl+3."
  severity: cosmetic
  test: 2
  root_cause: "DashboardView.xaml styles the entries as RadioButton; background has no padding and the default focus visual draws around the full bounds. Phase 1 UI, found during Phase 2 UAT."
- truth: "Undo confirmation (APPROVED BY USER 2026-11-12, behaviour change, not a defect; spec diff still to be presented and confirmed)"
  status: approved-change
  reason: "User found it confusing that Ctrl+Z on the ARCHIVE page undoes a BACKLOG step. Decision: keep the shared session history, no reset on page change. Add a confirmation dialog (Cancel / Undo) shown for Undo AND Redo when (a) the step was made on a page other than the active one, or (b) the Undo/Redo removes an ITEM or TAG (Undo Create ITEM, Undo Create TAG, Redo Delete TAG). One dialog, text adapts, e.g. 'Undo \"Create 'Task C'\"? The ITEM 'Task C' will be removed. Redo can bring it back until your next change.' Primary button focused, Esc cancels."
  severity: minor
  test: 3
  implementation_notes: "Each HistoryStep needs an origin-page stamp and a removes-entity flag; reuse DialogHost and the Archive/Delete dialog pattern. Spec impact: system-use-cases.md Undo Last Change and Redo Last Undone Change (new alternate flow 1b, version bump), ui-ux-specs.md Action Registry rows and dialog text. Phase 3 Save ITEM must empty the session history (spec rule, add a test)."

## Visual checks at the end of the gap run (2026-11-15, USER, Debug build)

Source: the 3 `human_verification` items of `02-VERIFICATION.md` (status `human_needed`).

| Check | Result |
| --- | --- |
| 1. Menu highlight and keyboard focus ring (steps 1, 2, 4: click, Ctrl+1/2/3, dialog field focus) | pass |
| 1. Step 3 (Tab to a menu entry and onward) | **issue (cosmetic):** a slight dotted square border appears, and while tabbing, before reaching the item, the dotted square lands on the whole main area ("not nice to see") |
| 2. BACKLOG and ARCHIVE at 100 / 150 / 200 % scaling | pass |
| 3. Dragging a card (feedback, drop, Ctrl+Z, Esc) | pass |

Gap: the default WPF dotted focus rectangle and container Tab stops (pages, cards). Closed by plan 02-15 (see `02-15-PLAN.md`); after it, the USER repeats Check 1 step 3 only.

### Re-check after plan 02-15 (2026-11-15, USER)

Check 1 step 3 (Tab through the BACKLOG on the rebuilt Debug app): **pass** ("looks fine"). All three visual checks now pass; the cosmetic gap is closed.
