---
status: complete
phase: 03-item-page-core
source: [03-VERIFICATION.md, 03-REVIEW.md]
started: 2026-12-04T09:00:00Z
updated: 2026-12-04T09:17:41.225Z
---

## Current Test

[testing complete]

## Tests

### 1. Top bar and column look
expected: Close, Priority, Deadline, Reminder left; Undo, Redo, Save right; full-width column with placeholders
result: pass
source: automated
note: "Assistant inspected screenshots of the published build."

### 2. Blank Title signal
expected: Peach pill 'A title is required to save.' and muted Save
result: pass
source: automated
note: "Screenshot inspected."

### 3. Priority popup, Deadline calendar, Reminder dialog
expected: Anchored popups, restyled calendar, 480 DIP dialog over a scrim
result: pass
source: automated
note: "Screenshots inspected."

### 4. Close with unsaved changes
expected: Close button, Esc and window close ask Cancel / Discard / Save
result: pass
source: automated
note: "Smoke ItemEdit and ItemPageFlowTests. Alt+F4 not sent separately (same Closing path)."

### 5. Native redo in a focused Title
expected: Ctrl+Y and Ctrl+Shift+Z redo typing only
result: pass
source: automated
note: "CtrlShiftZ_InTheFocusedTitle_IsNativeRedo and shortcut routing tests. No real keystroke."

### 6. Smoke All on the published build
expected: Every scenario passes
result: pass
source: automated
note: "23/23 on 285e817, run by the assistant."

### 7. Spec confirmations for Phase 3 decisions
expected: Recorded in .specs with version bumps
result: pass
source: automated
note: "Commit 1b2a7a3."

### 8. Deadline by mouse click
expected: One real click on a calendar day sets the Deadline and closes the popup
result: pass
source: automated
note: "Failed first: a defect, fixed in 285e817. Smoke ItemEdit and EveryDayOfTheGrid_IsFoundUnderItsOwnCenter."

### 9. Paste multi-line text (review CR-01)
expected: Line breaks become spaces
result: pass
source: automated
note: "Phase3ReviewFixTests raise the pasting event. No real clipboard paste."

### 10. Windows logoff with an unsaved draft (review CR-02)
expected: The session end is refused and the dialog appears
result: skipped
reason: "Not exercised: needs a real logoff, which would end this session."

## Summary

total: 10
passed: 9
issues: 0
pending: 0
skipped: 1
blocked: 0

## Gaps

[none]
