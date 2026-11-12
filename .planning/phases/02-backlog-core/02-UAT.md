---
status: testing
phase: 02-backlog-core
source: [02-VERIFICATION.md]
started: 2026-11-12T18:00:00Z
updated: 2026-11-12T18:00:00Z
---

## Current Test

number: 1
name: Capture dialog look (02-01): click "New item"
expected: |
  Dimmed scrim, centred white rounded panel, grey placeholders "Title" and "Add a description..."
  with no labels, caret already in Title, Create looks muted until a visible character is typed,
  Cancel adds no card
awaiting: user response

## Tests

### 1. Capture dialog look (02-01): click "New item"
expected: Dimmed scrim, centred white rounded panel, grey placeholders "Title" and "Add a description..." with no labels, caret already in Title, Create muted until a visible character is typed, Cancel adds no card
result: [pending]

### 2. Real keyboard flow (02-02): Ctrl+N, Tab, Ctrl+2, click on dimmed menu, Esc, Ctrl+N + Title + Enter, Esc on ITEM PAGE
expected: Dialog opens with caret in Title; Tab cycles Title, Description, Cancel, Create and never reaches the menu; Ctrl+2 and menu clicks do nothing; Esc closes the dialog and focus returns to "New item"; Enter creates and opens the ITEM PAGE without the menu; Esc returns to the BACKLOG with the ITEM first
result: [pending]

### 3. Undo/Redo (02-03): create three ITEMs, hover Undo, Ctrl+Z x3, Ctrl+Y, Ctrl+3 then Ctrl+Z, open an ITEM then Ctrl+Z
expected: Circular arrows left of "New item" with tooltip "Undo: Create '...'"; cards disappear one by one with no toast; Undo muted when empty; Redo brings the card back with a soft glow; same arrows and working Ctrl+Z on Settings; Ctrl+Z does nothing on the ITEM PAGE
result: [pending]

### 4. Card look (02-04): several ITEMs, one with a long Title and Description, one SCHEDULED, one with an expired Deadline
expected: White rounded softly shadowed cards 16 DIPs apart; SCHEDULED pale yellow with clock icon; one-line Title ellipsis; two-line Description ellipsis with full-text tooltip; shadow lifts on hover in about 150 ms; expiry shown as a calm peach pill
result: [pending]

### 5. Real double-click (02-04): double-click a card's text; double-click the Status icon
expected: ITEM PAGE opens with the menu hidden and Esc returns; double-click on the Status icon flips Status twice and never opens the ITEM PAGE
result: [pending]

### 6. Archive/Delete (02-05): three ITEMs, click the archive-box icon on one
expected: Dialog names the ITEM and explains Archive vs Delete in one line; Cancel, Delete (plain) and Archive (accent, focused); Esc changes nothing; Archive on the middle card removes it with no toast and the others keep order, Ctrl+Z restores it in the middle; Delete removes at once with no second question and Undo is muted
result: [pending]

### 7. Default order (02-06): three ITEMs, one SCHEDULED and not first; press "Default order" twice
expected: Sort-icon button on the right under the title; SCHEDULED card moves to top; Undo tooltip "Undo: Default order"; second press moves nothing and Undo still names the same step
result: [pending]

### 8. Manual drag (02-07): about 15 ITEMs; drag by the grip, drop, Esc during a drag, drop on the start slot, double-click the grip, relaunch the app
expected: Grip faint, brightens on hover with move cursor; dragged card dims, translucent copy follows the pointer, thin accent line shows the slot, list auto-scrolls near the edge; drop lands on the line and Ctrl+Z restores; Esc snaps back with no step; same-slot drop does nothing; double-click on the grip does not open the ITEM PAGE; the dragged order survives relaunch
result: [pending]

### 9. Published-build smoke (VALIDATION): run scripts/publish.ps1 then scripts/smoke-phase1.ps1 -Scenario All
expected: Green. NOTE: no Phase 2 scenario exists in the smoke script (the plans refer to a plan "02-08" that was never created), so this only re-checks Phase 1 on the published exe; the Phase 2 flow on the self-contained build (create, archive, delete, reorder, relaunch) must be exercised by hand
result: [pending]

### 10. Window closed with a dialog open (backstop, 02-01/02-02)
expected: Closing the main window while the capture dialog is open exits with code 0 and creates nothing
result: [pending]

### 11. Rapid mixed operations (backstop, 02-03)
expected: Create, toggle, archive, move and Ctrl+Z/Ctrl+Y quickly in a row in the Debug build: no LiteDB threading error, no card list showing uncommitted or stale state
result: [pending]

### 12. Failed Create notice (backstop, 02-01)
expected: With the store made unwritable (e.g. read-only store file), Create in the capture dialog shows the notice "The ITEM could not be created" with a plain cause and "Your data is unchanged."; BACKLOG unchanged; no ITEM page opens
result: [pending]

## Summary

total: 12
passed: 0
issues: 0
pending: 12
skipped: 0
blocked: 0

## Gaps
