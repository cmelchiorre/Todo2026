---
status: testing
phase: 04-rich-contents-tags-filter
source: [04-VERIFICATION.md]
started: 2026-11-23T11:03:48.920Z
updated: 2026-11-23T11:03:48.920Z
---

## Current Test

number: 1
name: Contents editor look (04-01 Task 2). Debug build, open an ITEM. Under the Description an empty white editor shows the prompt 'Add content...' in secondary text; click into it
expected: |
  A 2-DIP accent focus border appears without moving anything; typed text and the bold word are Inter at body size in dark blue-gray (no black, no serif font)
awaiting: user response

## Tests

### 1. Contents editor look (04-01 Task 2). Debug build, open an ITEM. Under the Description an empty white editor shows the prompt 'Add content...' in secondary text; click into it
expected: A 2-DIP accent focus border appears without moving anything; typed text and the bold word are Inter at body size in dark blue-gray (no black, no serif font)
result: issue: works, but typing is very slow (reported 2026-11-23)

### 2. Paste and drop into the Contents (04-12 Task 3). Copy a formatted paragraph (bold, coloured, with an image) from Word or a web page and paste it into an ITEM's Contents; drag a file from Explorer onto the Contents
expected: Only the text arrives, in the editor's own font and colour; the dropped file inserts nothing
result: [pending]

### 3. SETTINGS TAG list look (04-05 Task 3). Debug build, SETTINGS PAGE: TAG list under the Data Path with a 'TAGs' subtitle and an accent 'New TAG' button on the right; open the TAG dialog
expected: Badges wrap, pastel badges have dark text and deep ones white text, pencil and x take the badge text colour; dialog is the 480-DIP panel with name field, round swatches (checked one ringed in accent), #RRGGBB field, Cancel / Create
result: issue: pencil and x show a white disc with black icons, expected the badge text colour

### 4. BACKLOG filter field and gating look (04-06 Task 2). BACKLOG with tagged ITEMs
expected: Filter field left of 'Default order', rounded white, prompt 'Filter by text or #tag', small x inside once text is typed, round search button after it; filtered results hide the grip handles and grey 'Default order'; 'No matching items.' for a nonsense query; card badges coloured with readable text
result: pass with spec correction: field background is grey (accepted by the USER), not white as the UAT text said

### 5. Suggestion popup look (04-14 Task 2). Type '#' in the BACKLOG filter field
expected: A soft popup under the field lists the TAG names, highlighted entry in pale blue; typing continues in the field; first Esc closes the popup and keeps the text, second clears the field
result: [pending]

### 6. ITEM PAGE tag bar look (04-07 Task 2). Debug build, ITEM PAGE
expected: Tag bar sits between Description and Contents; badges wrap; the empty entry shows '#tag'; typing '#' opens the suggestion popup under the entry; a new TAG gets a soft colour with readable text
result: [pending]

### 7. Badge x look and focus (04-13 Task 2). ITEM PAGE with three TAGs
expected: Each badge shows a small x in the badge's text colour; Tab from the Description reaches the badges' x buttons, then the entry; clicking an x removes the badge and the caret lands in the entry
result: issue: the x is black, expected the badge text colour

### 8. Contents toolbar and link dialog look (04-08 Task 3). ITEM PAGE Contents
expected: A calm row of round icon buttons (bold, italic, underline, text colour, background colour, link); colour popups show round swatches with a 'Default' / 'None' choice; Ctrl+K opens the 480-DIP 'Link' dialog with 'Caption' and 'File path or URL'; the link shows as an underlined caption; colours stay soft and readable
result: issue: colour popups show no recognisable Default / None choice, pastel swatches look disabled. The link is underlined but not clickable and the cursor does not change: expected, opening links is Phase 5

### 9. TAG badge drag look and click-in-Contents caret (04-09 Task 3). ITEM PAGE with three TAGs and two paragraphs of Contents; drag a badge to another place, including onto a second row; click in the middle of the Contents
expected: Dimmed source, ghost and accent line look like the BACKLOG card drag; the caret stays where clicked in the Contents
result: [pending]

### 10. USER confirms the Phase 4 spec write-back list (04-11-SUMMARY 'Phase spec write-back list': A1-A3, E1-E2, S1-S14, U1-U28, questions SC-10, SC-3 and the swatch-Enter proposal U6)
expected: Each item confirmed (then applied to .specs/ with version bumps: architectural-decisions 1.13 to 1.14, entity-model 1.4 to 1.5, system-use-cases 1.55 to 1.56, ui-ux-specs 1.20 to 1.21) or rejected
result: approved: the USER approved the whole write-back list (2026-11-23); the spec diffs are still to apply

## Summary

total: 10
passed: 0
issues: 0
pending: 10
skipped: 0
blocked: 0

## Gaps
