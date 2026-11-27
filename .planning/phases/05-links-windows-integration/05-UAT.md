---
status: testing
phase: 05-links-windows-integration
source: [05-VERIFICATION.md]
started: 2026-11-27T13:44:32.783Z
updated: 2026-11-27T13:44:32.783Z
---

## Current Test

number: 1
name: Real drops
expected: |
  Each single item shows the accent border and pale blue fill, opens the link dialog with a read-only Target (full path or URL) and the Caption pre-filled, and becomes a LINK on Set link. Two files show the copy cursor without highlight and, on drop, the notice 'That item cannot be added as a LINK'.
awaiting: user response

## Tests

### 1. Real drops (05-07, ITEM-12, INTEG-02). In the Debug build (.\run), drag one file and one folder from Explorer and one link from Edge or Chrome onto the Links control; then drag two files at once.
expected: Each single item shows the accent border and pale blue fill, opens the link dialog with a read-only Target (full path or URL) and the Caption pre-filled, and becomes a LINK on Set link. Two files show the copy cursor without highlight and, on drop, the notice 'That item cannot be added as a LINK'.
result: [pending]

### 2. Real launches (05-04, ITEM-18, INTEG-01). Click LINK captions whose targets are an https URL, a folder, a .txt or .pdf file, and a file with an unhandled extension (x.zzz9).
expected: The URL opens in the default browser, the folder in Explorer, the file in its application; x.zzz9 shows 'The link could not be opened' / 'No application is associated with .zzz9 files.' and no 'Open with' window appears. The page shows no unsaved change afterwards.
result: [pending]

### 3. mailto with a packaged default mail app (code review CR-01). On a machine whose default mail app is the new Outlook or Mail, click a LINK with target mailto:someone@example.com.
expected: The new message window opens; no 'No application is set up for mailto addresses.' notice.
result: [pending]

### 4. Files that run code (05-16, D-17). Click a LINK to an existing .cmd file.
expected: 'Open this file?' names the file, Cancel has the focus; Enter or Esc on the fresh dialog starts nothing; Open runs it.
result: [pending]

### 5. Ctrl+Click on embedded links (05-05, D-03, D-25). In the Contents, rest the pointer on an embedded link, hold Ctrl over it, Ctrl+Click it, then plain-click it.
expected: Resting shows the tooltip 'Ctrl+Click to open'; with Ctrl held the pointer is a hand; Ctrl+Click opens the target; a plain click places the caret in the caption and opens nothing; releasing Ctrl restores the I-beam.
result: [pending]

### 6. Grip drag look (05-06). Drag a LINK by its grip with the real mouse; press Esc in the middle of a second drag.
expected: Dimmed source row, translucent copy, 2 DIP accent line between rows; Esc cancels without closing the page.
result: [pending]

### 7. New document (05-12, ITEM-14). Click 'New document', keep 'Note', click Create.
expected: The note opens in Word (or the associated word processor) with no 'Compatibility Mode' in the title bar; a LINK 'Note' appears with the document-text icon; Undo has nothing to undo.
result: [pending]

### 8. Discard and Save with files held open (05-18 ITEM-20, 05-09 ITEM-19). (a) New document, then close the ITEM and choose Discard. (b) Repeat with the document still open in Word. (c) On a saved ITEM, remove a managed LINK with 'Delete file and remove link' while Word holds the file, then Ctrl+S.
expected: (a) The .docx disappears from <DataPath>\Files\<YYYY>\<MM>\. (b) The page closes and the notice 'A file was left on disk' names the file and ends 'Your changes were discarded.' (c) The ITEM is saved and 'A file was left on disk' names the file, ending 'The ITEM was saved.'
result: [pending]

### 9. Links control look (05-03, 05-15, D-05, D-06). Open an ITEM with a URL, a folder and a file LINK, then add LINKs until the list exceeds its height.
expected: The list sits under the Contents; each row shows grip, the right kind icon, the underlined accent caption with the target as tooltip, the pencil and the 'x'; 'Add link' and 'New document' sit under the list; the list scrolls beyond 240 DIP.
result: [pending]

### 10. Managed-files dialog (05-11, BKLG-08). On the BACKLOG, Delete an ITEM that has a saved email copy or new document.
expected: After Delete, 'Delete ITEM and its files?' lists '<file name> - <caption>' with 'Delete ITEM only' focused; 'Delete ITEM and files' removes the card and the file; layout matches the Archive/Delete dialog.
result: [pending]

### 11. Re-run the real-input smoke on the current HEAD (05-14 backstop truth). scripts\publish.ps1, then scripts\smoke-phase1.ps1 -ExeDir artifacts\publish\win-x64 -Scenario All on an idle desktop.
expected: The output ends with the nineteen scenario names (Launch ... Links) and SMOKE PASSED, with no FAIL line.
result: [pending]

### 12. Confirm the Phase 5 spec write-back and have it applied (CLAUDE.md). Review the 05-14-SUMMARY 'Phase spec write-back list' (A1-A5, S1-S24, U1-U25, questions Q1-Q7) together with the spec follow-ups of 05-REVIEW-FIX.md (CR-02 Edit LINK kept-file rule, WR-05 temporary mail folders, WR-06 2048-character target limit, WR-07 shared-reference rule: Remove LINK 2a.0, Save ITEM 3, Delete or Archive ITEM Additional Information, section 3).
expected: The USER confirms or amends each item; the orchestrator applies them and bumps architectural-decisions 1.15->1.16, system-use-cases 1.57->1.58, ui-ux-specs 1.22->1.23. Points to settle while doing so: (1) the three normative conflicts U1 (link-dialog hint), U3 (39 vs 40 characters), U12 (Cancel-first focus) are resolved; (2) WR-07 reverses the Q1 recommendation, so Q1's optional line must NOT be added; (3) S12 must name the three temporary folders of WR-05, not only the USER's temp folder; (4) optionally state that a folder inside Files\ is not a managed LINK file (IN-05 behaviour; see Anti-Patterns/Info).
result: [pending]

### 13. Judgment-tier prohibitions (8 items, listed under prohibitions above). Read the LLM-judge verdicts.
expected: The USER accepts each verdict or asks for a check.
result: pass (reviewed by the assistant under the USER's 2026-11-27 delegation: a source spot-check found no network API, no SetAttributes/ACL call, and every Phase 5 File.Delete inside ManagedFileStore)

### 14. OPTIONAL, new Outlook (05-13, D-21). With the new Outlook signed in, run powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts\drop-format-logger.ps1, drag one mail onto its window and keep %TEMP%\Todo2026.DropFormats.log; also drag the same mail onto the Links control.
expected: The log records the drag formats; on the Links control the mail either becomes a LINK or shows 'The email could not be added' (never a crash, never a partial .eml).
result: [pending]

## Summary

total: 14
passed: 1
issues: 0
pending: 13
skipped: 0
blocked: 0

## Gaps
