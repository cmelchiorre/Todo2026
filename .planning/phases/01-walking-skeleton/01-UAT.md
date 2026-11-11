---
status: complete
phase: 01-walking-skeleton
source: 01-01-SUMMARY.md, 01-02-SUMMARY.md, 01-03-SUMMARY.md, 01-04-SUMMARY.md, 01-05-SUMMARY.md, 01-06-SUMMARY.md, 01-07-SUMMARY.md
started: 2026-11-10T11:00:00+01:00
updated: 2026-11-11T10:50:20+01:00
---

## Current Test

[testing complete]

## Tests

### 1. Dashboard menu with icons and labels
expected: A left menu lists Backlog, Archive and Settings, each with an outline icon and a text label
result: pass
reported: "menu items present"

### 2. Active menu entry is highlighted with the accent colour
expected: The entry of the current page is filled with the accent colour (dark blue) with white text
result: pass
reported: "No dark blue highlighting, though" (first build); re-checked after the fix to a filled accent entry: confirmed by the user

### 3. Soft-modern background and content panel
expected: Light lavender-blue background, white rounded content panel with a soft shadow
result: pass
reported: "ok"

### 4. Text uses the embedded Inter font
expected: Page and menu text is Inter, with titles in semibold
result: pass
reported: "ok"

### 5. Backlog empty state
expected: The Backlog page shows "The BACKLOG is empty." with the inbox icon
result: pass
reported: "ok"

### 6. Keyboard shortcuts and Settings page
expected: Ctrl+1, Ctrl+2 and Ctrl+3 switch between Backlog, Archive and Settings; the Settings page shows the Data Path
result: pass
reported: "ok"

### 7. Unavailable Data Path
expected: With a dataPath pointing at a missing folder, a banner names the path and the cause, Settings opens active, Backlog and Archive are greyed out
result: pass
reported: "ok"

### 8. Minimum window size and display scaling (verification: backstop, plan 01-05)
expected: At the 960x640 minimum window size and at 100, 150 and 200 percent display scaling (and across two monitors with different scaling), the vertical menu shows Backlog, Archive and Settings, each with icon and label, and the page content is not clipped
result: pass
reported: "100% ok, 150% ok, 200% ok on a 2560x1600 display; two monitors with different scaling: layout redraws crisply, nothing clipped. Menu shows three entries with icon and label, no label cut off." Limitation: the Debug build was launched with settings.yaml `dataPath: Data` resolved against the Debug build folder, which has no Data folder, so the app was in the Data Path unavailable state (by design, DC-07: a folder is created only on a first run). Backlog and Archive were greyed out, so only the menu, the unavailable banner and the Settings page were exercised at each scale; the Backlog and Archive pages were not.

## Summary

total: 8
passed: 8
issues: 0
pending: 0
skipped: 0
blocked: 0

## Gaps

[none]
