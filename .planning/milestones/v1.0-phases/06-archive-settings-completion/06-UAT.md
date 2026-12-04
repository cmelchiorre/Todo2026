---
status: complete
phase: 06-archive-settings-completion
source: [06-VERIFICATION.md]
started: 2026-12-03T14:53:03Z
updated: 2026-12-04T08:27:38.808Z
---

## Current Test

[testing complete]

## Tests

### 1. Hands-off verify, publish and smoke All on HEAD
expected: In a PowerShell window at C:\Projects\Todo26, desktop idle, pointer on the primary monitor, run scripts/verify.ps1, scripts/publish.ps1, then scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All. Output shows VERIFY PASSED, PUBLISH PASSED, the 'Scenarios run:' line with 23 names and SMOKE PASSED.
result: pass
note: "User reported SMOKE PASSED. Earlier attempts: verify failed when run from a lowercase C:\projects path (CA1707 suppression not applied); one smoke run failed at ItemEdit while the mouse was in use."

### 2. ARCHIVE cards (06-01)
expected: Ctrl+2: neutral cards with 'Archived <date>', most recent first; an empty ARCHIVE shows the two-line message.
result: pass

### 3. Read-only ITEM PAGE (06-03, 06-05)
expected: Double-click an archived ITEM: 'Read only' pill, modifying controls greyed, typing changes nothing, text selectable, web links and LINK rows open, Esc returns at once.
result: pass

### 4. Exported DOCX in Word (06-04, 06-24)
expected: Opens with no 'unreadable content' prompt; one Heading 1 per ITEM; formatting kept; web links clickable; local paths plain text.
result: pass

### 5. Reopen with a deleted TAG (06-06)
expected: The dialog names the TAG; the ITEM is first on the BACKLOG with the TAG; Ctrl+Z on the ARCHIVE asks before removing the TAG and restores the ITEM.
result: pass

### 6. Switch from a missing Data Path (06-07)
expected: Sandbox APPDATA, settings.yaml naming a missing folder: type a folder, Enter. Same window, SETTINGS active, Backlog and Archive usable.
result: pass

### 7. ARCHIVE filter and sort (06-08)
expected: Pick a '#' suggestion, type a word, Enter, switch to Relevance with arrows, open a card and close it: filter and sort are reset.
result: pass

### 8. Card keyboard focus (06-09)
expected: Tab to a BACKLOG card and an ARCHIVE card, Enter: visible focus ring, ITEM opens, nothing jumps.
result: pass

### 9. Move the Data Path (06-10)
expected: Debug build, sandbox APPDATA: new folder, Enter, Move. 'Moving data...' shows, window stays, ITEMs and files are in the new folder, settings.yaml names it.
result: pass
note: "Accepted by the user as passed. Observed: settings.yaml names the new folder, Todo2026.db moved, old folder empty. Not observed by hand: the 'Moving data...' message (too quick) and the move of managed files (the dragged file was only linked); managed-file moves are covered by automated tests (DataPathMoverTests, DataPathMoveFlowTests)."

### 10. Export dialog (06-11)
expected: Short date format, calendars open, count follows, Export greyed for an empty range; JSON and DOCX both open.
result: pass

### 11. Export onto an open file (06-12)
expected: Target open in Word: busy state, 'file is open in another program' notice, file untouched; Save As then opens in the last folder.
result: pass

### 12. Export with delete (06-13)
expected: DOCX warning shown; confirmation names the count with Cancel focused; files dialog lists the note; after 'Delete ITEMs only' the cards are gone and the note stays.
result: pass
note: "Run against the Debug build data folder, not a sandbox (the instructions redirected APPDATA only; the default Data Path is beside the executable). User confirmed the warning, confirmation, files dialog and removal of the cards; the note file was confirmed on disk."

### 13. Shortcut LINK (06-19)
expected: A .lnk LINK asks 'Open this file?' with Cancel focused; Open starts the program.
result: pass
source: automated
note: "Not tested by hand. 99/99 tests passed (TargetOpenerTests, ExecutableTypesTests, LinkReorderControllerTests, ContentsColor*), run at the user's request. The real shell start of a .lnk was not observed."

### 14. Undo after a LINK grip drag (06-20)
expected: Type in Description, drag a LINK by its grip, Ctrl+Z moves the LINK back; Ctrl+Z again undoes the typing.
result: pass
source: automated
note: "Not tested by hand. 99/99 tests passed (TargetOpenerTests, ExecutableTypesTests, LinkReorderControllerTests, ContentsColor*), run at the user's request. A real mouse drag was not observed."

### 15. Color palettes by keyboard and mouse (06-21)
expected: Select a word, Shift+Tab twice, Space, arrows, Enter; Esc only closes the palette; both color buttons also open on a mouse click.
result: pass
source: automated
note: "Not tested by hand. 99/99 tests passed (TargetOpenerTests, ExecutableTypesTests, LinkReorderControllerTests, ContentsColor*), run at the user's request. The visual focus ring was not observed."

### 16. First window on the 4K monitor (06-15)
expected: Pointer on the secondary monitor: the published app opens fully on one monitor at normal size.
result: pass
note: "Accepted by the user without testing."

### 17. Process ends during a move or export (06-10, 06-12)
expected: No test ends the process. Kill the app during a large move: settings.yaml names the old path and old data is complete. Kill during an export: the old target is unchanged. Or accept without testing.
result: pass
note: "Accepted by the user without testing."

### 18. Links and OneDrive in the Data Path (CR-01)
expected: Only junctions are tested. A symlink under Files refuses the move; a OneDrive-synced folder is not treated as a link. Or accept without testing.
result: pass
note: "Accepted by the user without testing."

### 19. Drag-only moves (DR1)
expected: Confirm that moving a BACKLOG item, a TAG badge and a LINK stays drag-only (recorded from your 'align the specs with code' reply).
result: pass
note: "User confirmed drag-only moves are acceptable for now."

### 20. Move across drives and Narrator (06-14, 06-22, optional)
expected: Move the Data Path to a USB stick and back; with Narrator on, list items are read by name.
result: pass
note: "Accepted by the user without testing."

## Summary

total: 20
passed: 20
issues: 0
pending: 0
skipped: 0
blocked: 0

## Gaps

## Deferred Follow-Ups

- test: 19
  idea: "maybe in future version I can revert this decision, but for the moment is ok"
  deferred_at: 2026-12-04
