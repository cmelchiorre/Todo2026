---
phase: 05-links-windows-integration
plan: 14
subsystem: testing
tags: [smoke, ui-automation, powershell, links, real-input, spec-write-back]

requires:
  - phase: 05-links-windows-integration
    provides: Links control rows and Add/Edit link (05-03, 05-15), safe opener (05-04, 05-16), grip drag (05-06), remove "x" and dialogs (05-08, 05-17), Save and Discard file handling (05-09, 05-18), drops and email copies (05-07, 05-10, 05-13), New document (05-12), Delete ITEM and files (05-11), Contents allowlist (05-01), target rules (05-02), Ctrl+Click (05-05)
provides:
  - Smoke scenario Links in scripts/smoke-phase1.ps1 (19 scenarios in total)
  - Helpers Get-LinkCaptions, Wait-LinkCaptions, Get-LinkRowPoint, Get-LinkOpenPoint, Invoke-MouseClickAt, Add-LinkViaDialog
  - The phase spec write-back list, the edge-coverage ledger and the end-of-phase human checks (below), for the USER
affects: [phase 5 verification, spec write-back after the USER confirms]

key-files:
  created: []
  modified:
    - scripts/smoke-phase1.ps1

key-decisions:
  - "A grip drag is aimed through the rectangle of the LINK row (the parent of the grip in the UI Automation tree), with the grip's place inside its row read from a row whose grip peer is current: after the rows are rebuilt the grip of an earlier row reports an empty rectangle (stale child peer, the 04-10/04-11 class)"
  - "The caption click takes its Y from the current row rectangle and its X from the caption text: after a row above it was removed, the caption button's peer kept the rectangle of its old place and the published run clicked empty space"
  - "Edit link opens with the focus in the Target (the caption is already there, FocusTargetFirst): the scenario goes back with Shift+Tab, Ctrl+A, then types the new caption"

requirements-completed: []
requirements-proven-by-smoke: [ITEM-11, ITEM-15, ITEM-16, ITEM-17, ITEM-18, ITEM-19]

actuals:
  tokens: 16000
  tasks: 2
  commits: 2
commits: 2
plan_head_before: c8bc983c121e9d006888d3fd36767fd7e3136a64
plan_head_after: 6bea2a8
# commits counts the two task commits (measured before this SUMMARY's own commit); the continuation agent re-measures after Task 3.

coverage:
  - id: D1
    description: "Smoke scenario Links: add, edit, real grip drag ('Undo: Move LINK ''Site'''), Esc mid-drag, remove, a refused open of a missing file with the notice, save, restart, reopen; nothing external launched"
    requirement: ITEM-17
    verification:
      - kind: automated_ui
        ref: "scripts/smoke-phase1.ps1 -ExeDir src/Todo2026.App/bin/Debug/net10.0-windows -Scenario Links"
        status: pass
      - kind: automated_ui
        ref: "scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario Links"
        status: pass
    human_judgment: false
  - id: D2
    description: "Nineteen scenarios on the published exe (-Scenario All), the authoritative run by the USER hands-off"
    verification: []
    human_judgment: true
    rationale: "Task 3: authoritative hands-off run on an idle desktop (D-16), 2026-11-27: SMOKE PASSED, 19 scenarios, no FAIL"
  - id: D3
    description: "Phase spec write-back list (architectural-decisions 1.15 -> 1.16, system-use-cases 1.57 -> 1.58, ui-ux-specs 1.22 -> 1.23; entity-model unchanged)"
    verification: []
    human_judgment: true
    rationale: "CLAUDE.md: spec decisions are recorded only after the USER confirms them"
  - id: D4
    description: "Edge-coverage ledger (41 probe rows = 38 authored truths + 3 flagged assumptions) and end-of-phase human checks"
    verification: []
    human_judgment: true
    rationale: "A mapping document for the verifier; it proves nothing by itself"

duration: "2 sessions (2026-11-26 tasks 1-2; 2026-11-27 merge, verify, hands-off run 11:33:44-11:37:46)"
completed: 2026-11-27
status: complete
---

# Phase 5 Plan 14: Links smoke, USER run, phase spec write-back list

**A real-input smoke scenario, Links, proves the Links control on the Debug build and the self-contained published exe (add through the dialog, edit through the pencil, a real grip drag that becomes the step "Move LINK 'Site'", an Esc that cancels a second drag without closing the page, removal through the "x" and "Remove link?", a click on a missing file that shows "The link could not be opened" and launches nothing, save, restart, reopen). This SUMMARY also holds the phase spec write-back list, the 41-row edge ledger and the end-of-phase human checks for the USER. Task 3 (the USER's hands-off run) is open.**

## Status of the tasks

| Task | Name | Status | Commit |
|------|------|--------|--------|
| 1 | Tracer: scenario Links | done | `d3fbaa4` |
| 2 | Published runs, `-Scenario All`, SUMMARY sections | done | `6bea2a8` (script fix) and this SUMMARY's commit |
| 3 | USER runs verify, publish and the smoke on the published build, hands off the desktop (checkpoint:human-action, blocking-human) | done: SMOKE PASSED, 19 scenarios | this close-out commit |

## Accomplishments

- `Links` (one ITEM "Collect links"): "Add link" opens the dialog "Link" with the focus in the Caption; `Docs`, Tab, `C:\Todo2026-smoke-missing\nothing.txt`, Enter adds the row `Docs` (ITEM-11). The pencil "Edit LINK 'Docs'" opens "Edit link" with the Target filled and focused; Shift+Tab, Ctrl+A, `Docs 2`, Enter renames it, Undo reads "Undo: Edit LINK 'Docs 2'" (ITEM-15). A second LINK `Site` -> `https://example.invalid/` is added (never clicked). A real-mouse drag of the grip of `Site` onto the upper fifth of the row `Docs 2` gives `Site, Docs 2` and "Undo: Move LINK 'Site'". A second real drag with Esc pressed while the button is held leaves `Site, Docs 2`, keeps `Page.Item` open, shows no unsaved-changes dialog and adds no step (ITEM-17). The "x" "Remove LINK 'Site'" asks "Remove link?"; "Remove link" leaves `Docs 2` and "Undo: Remove LINK 'Site'" (ITEM-16). A real click on the caption `Docs 2` shows the notice "The link could not be opened" whose detail names `nothing.txt` and ends "Your data is unchanged." (Open LINK 2a, ITEM-18); Dismiss removes it and the page stays. Ctrl+S, Esc; after a restart on the same sandbox the reopened ITEM lists `Docs 2` and Esc closes it at once with no question (ITEM-19, Start APPLICATION).
- Nothing external is launched: the only opened target is a missing file, refused before any launch (D-16, T-5-40). Every input goes through `Send-Keys`, `Send-Text` or the mouse helpers, which call `Assert-Foreground`, `Assert-PointInWindow` and `Assert-PointReachable`; no clipboard use; a fresh %TEMP% sandbox with its own APPDATA and an exe copy without its Data folder (T-5-39).
- Nothing under `.specs/` was touched (`git diff --name-only c8bc983 HEAD -- .specs` prints nothing).

## Task Commits

1. **Task 1 (tracer): scenario Links** - `d3fbaa4` (test)
2. **Task 2: caption click through the current row rectangle** - `6bea2a8` (fix)

## Smoke runs (exact outputs)

Debug build (`dotnet build Todo2026.slnx -c Debug --nologo`: 0 warnings, 0 errors), after each script commit:

```
PASS Links
Scenarios run: Links
SMOKE PASSED
```

Publish (`scripts/publish.ps1`): `PUBLISH PASSED`.

Published exe (`artifacts/publish/win-x64`), `-Scenario Links`:

```
PASS Links
Scenarios run: Links
SMOKE PASSED
```

Published exe, `-Scenario All`:

Folded into the Task 3 hands-off run (same command, same published build, on merged main; see "USER smoke run").

## USER smoke run (Task 3)

2026-11-27, on main after the merge (`28e837a`). The USER chose to keep the desktop idle (pointer on the primary monitor, hands off) and let the orchestrator run the three commands; the USER confirmed with "ok, go".

1. `scripts/verify.ps1` (post-merge gate): `VERIFY PASSED` (1751 passed, 0 failed, 2 ignored).
2. `scripts/publish.ps1`: `PUBLISH PASSED` (11:33:49).
3. `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All` (11:33:49-11:37:46), last lines:

```
PASS Contents
Scenarios run: Contents
SMOKE PASSED
PASS Links
Scenarios run: Links
SMOKE PASSED
Scenarios run: Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence, ItemEdit, SettingsTags, Filter, Tags, Contents, Links
SMOKE PASSED
```

No line starts with `FAIL`. This also clears the Phase 5 GATE note (smoke All not re-run since the Phase 4 UAT fixes): all 18 earlier scenarios pass on the Phase 5 build.

## Deviations from Plan

**1. [Rule 3 - Blocking] The grip of an earlier LINK row reports no rectangle after the rows were rebuilt.** After `Site` was added, the grip peer of `Docs 2` answered an empty rectangle (`grip=Empty row=129,1158,2302,72`) while its row (the parent item peer) had the right one. Same stale-child-peer class as the TAG badges (04-10, 04-11). `Get-LinkRowPoint` reads the grip's place inside its row from a row whose grip is current (all rows share one layout) and applies it to the row with the caption. Commit `d3fbaa4`.

**2. [Rule 1 - Script defect] The caption click missed on the published exe.** After `Site` (the first row) was removed, `Docs 2` moved up one row, but its caption button peer kept the rectangle of its old place: the click landed on the empty area under the list and no notice came (`automation element 'Banner.Title' not found within 2 seconds`). `Get-LinkOpenPoint` takes Y from the row and X from the caption text; `Invoke-MouseClickAt` clicks a point with the same guards as `Invoke-MouseClick`; the banner is awaited with `Wait-Shown` (10 s) before its texts are read. No assertion was weakened. Commit `6bea2a8`.

**3. [Plan wording] Edit link focus.** The plan says "select all in the caption". The dialog opens an existing LINK with the focus in the Target (`FocusTargetFirst`, the Phase 4 dialog rule: the caption is already there). The scenario waits for that focus, goes back with Shift+Tab, presses Ctrl+A, types `Docs 2` and checks the field value. Commit `d3fbaa4`.

**4. [Addition] More assertions than planned.** The help text "Undo: Edit LINK 'Docs 2'" after the edit, "Undo: Remove LINK 'Site'" after the removal, the Target value in the edit dialog, `Page.Item` still shown after Dismiss, and no unsaved-changes dialog after the restart. Helpers `Wait-LinkCaptions` and `Add-LinkViaDialog` keep the scenario readable. Commit `d3fbaa4`.

**5. [Process] Task 2 `-Scenario All` folded into Task 3.** The executor stopped before its own All run (desktop in use). The orchestrator merged first and ran the single authoritative hands-off run on main (same command, same build), so the USER gave one idle-desktop session instead of two.

**Total deviations:** 5 (1 blocking tooling issue, 1 script defect, 1 wording, 1 addition). **Impact:** none on the plan's assertions; no assertion weakened, more added.

## Foreground-guard failures (environment, not the app)

The desktop was in use while the executor ran the scenario. Three runs were refused or disturbed and each passed when rerun:

- Debug, first run after the grip fix: "real input refused: the Todo2026 window is not in the foreground" (in `New-ItemViaKeys`).
- Published, first run: "the Todo2026 window opened outside the primary monitor (window 4480,-568,9600,2632; primary 0,0,2560,1600): real input refused" (the pointer was moved between the launch and the window; the guard of Phase 2).
- Published, third run: the edit dialog held `Docs ` after `Docs 2` was typed (one keystroke lost while the desktop was in use). The same step passed on the Debug runs before and after, and on the next published run. This is not a foreground-guard refusal, so it is stated here; if the USER's idle run shows it, it is a finding.

This is why Task 3 is the USER's.

## App findings and observations (no app code changed)

1. **Stale child peers on LINK rows (third observation of the 04-10 finding).** After the rows are rebuilt (an add, a removal), the grip and the caption button of a row that moved keep an empty or outdated rectangle, while the row's item peer is current. Not a keyboard or visible defect; a tool that clicks an element's rectangle (UI test frameworks, some assistive tools) misses it. Same Phase 6 hardening item (UI-07).
2. **Probable: the LINK row item is announced with the view model's record text.** `LinkRowViewModel` is a `record`, like `TagBadgeViewModel`, whose list item was announced as its `ToString()` (04-11 finding 1). Not checked in this run; same Phase 6 item (UI-07): set `AutomationProperties.Name` on the item container or give the record `ToString() => Caption`.

## Known Stubs

None.

## Threat Flags

None. T-5-39 (every input through `Assert-Foreground`, covered points refused, the release of a held button the only unguarded input, no clipboard) and T-5-40 (the only opened target is a missing file; the URL LINK is never clicked) hold. T-5-SC: no package added.

---

## Phase spec write-back list

For the USER's confirmation. Nothing under `.specs/` was edited (CLAUDE.md: a decision made during implementation is recorded in the spec only after the USER confirms; all five documents are `consolidated`, none `frozen`). After confirmation the orchestrator applies the items per file in one pass and bumps the version of each touched document. Each item: id, section, proposed text (the exact diffs are in the cited plan SUMMARY), plan that implemented it. Spec versions read: architectural-decisions 1.15, entity-model 1.6, system-use-cases 1.57, ui-ux-specs 1.22 (requirements.md 1.2 is not touched).

**`entity-model.md` stays 1.6:** no item changes it. 05-07 item 2 only cites its 2.3 scheme rule (http, https, mailto), which the code follows.

### `architectural-decisions.md` 1.15 -> 1.16

| # | Id | Section | Proposed text | Plan |
|---|----|---------|---------------|------|
| A1 | D-15 | 1.4 Storage (ITEM Contents format), append | The allowlist also fixes, per element, which attributes may appear and the shape of their values: colours as #RGB, #ARGB, #RRGGBB, #AARRGGBB or one colour name; closed lists for font weights, font styles, typography variants, text alignment, list markers, decoration locations and the FlowDocument's AllowDrop and number-substitution source; plain numbers for font size, list start index and page padding; xml:space and a language tag in xml:lang; a Hyperlink carries only NavigateUri (at most 2048 characters). Any other attribute (FontFamily, Command, TargetName, ToolTip, Style, Margin, ...) is refused. Save checks a changed Contents against the same allowlist; unchanged stored Contents are written back as they are. | 05-01 |
| A2 | D-20 | 1.2 Technology stack, new row; remove "Outlook email conversion" from the "to be selected" sentence | "Outlook email conversion: MsgReader 6.2.1 (MIT) reads the dragged .msg; MimeKitLite 4.18.1 (MIT) writes the .eml. Their dependencies OpenMcdf 3.4.0 (MPL-2.0), UTF.Unknown 2.8.0 (MPL-1.1) and RtfPipe 2.0.7677.4303 (MIT per its repository; the package carries no licence) are shipped unmodified; all licence texts and source links are in THIRD-PARTY-LICENSES.txt next to the executable." The USER approved these packages and licences on 2026-11-26 ("Approved (Recommended)", 05-07 Task 3, quoted in 05-07-SUMMARY "Package confirmation (D-20)"; also Microsoft.IO.RecyclableMemoryStream 4.0.1 and Microsoft.Maui.Graphics 10.0.120, transitive). | 05-07 (approval), 05-10 |
| A3 | D-20 | 1.5 System integration | "The .eml copy is rebuilt from the message (headers, bodies, attachments); it is not byte-identical to what the mail server delivered (transport headers other than the Message-Id are dropped)." As built only the Message-Id is kept, not In-Reply-To or References: see question Q3. | 05-10 |
| A4 | 05-10 | 1.5 System integration (privacy note) | "A generated Message-Id uses the reserved domain todo2026.invalid; the copy never contains this computer's name, and attachments that only reference a file elsewhere are left out, never read." | 05-10 |
| A5 | D-21 | 1.5 System integration | "Classic Outlook is supported through its virtual .msg files; the new Outlook's drag data is undocumented and is reported as 5a until a format log shows otherwise. The real classic-Outlook drag was not verified on the development machine (no Outlook licence)." | 05-13 |

### `system-use-cases.md` 1.57 -> 1.58

| # | Id | Use case, section | Proposed text | Plan |
|---|----|-------------------|---------------|------|
| S1 | D-17 | *Open LINK*, Additional Information (alternatively architectural-decisions 1.5; recommended here, it describes behaviour) | "The list of file types that run code is kept in one place in the code; it extends the examples of 3d with the widely published high-risk types; macro-enabled Office files are not in it." | 05-02 |
| S2 | 05-02 | §3 "Managed LINK files" | "The slug is the lower-case ASCII form of the Caption or subject (accents removed, other characters as single hyphens, at most 40 characters, "untitled" when empty); a name collision adds -2, -3." | 05-02 |
| S3 | D-01 | *Open LINK* 3c (precision) | "Device paths (\\?\, \\.\), drive-relative paths (C:x) and rooted paths without a drive (\x) are refused like other targets that are not complete paths; a relative Target is accepted by the link dialog only inside the managed files folder." | 05-02 |
| S4 | D-01 | *Open LINK* 3c | "A mailto address without a recipient is refused." (`mailto:` and `mailto:?subject=x`) | 05-02 |
| S5 | D-17 | *Open LINK* 3a | 3a also covers a mailto address with no associated application and a file with no extension; "The SYSTEM checks the association before launching any file or non-web address; it never relies on the launch to report a missing application. Folders, http and https addresses are launched without this check." | 05-04 |
| S6 | D-04 | *Open LINK*, Additional Information | "A relative Target is resolved against the Data Path and must stay inside its `Files` folder, also after following junctions and links on the way (its real location is checked, not only its text)." | 05-04 |
| S7 | D-17 | *Open LINK* 3d (wording) | The confirmation reads "Open this file?" / "<file name> can run programs on this computer. Open it only if you trust it." / buttons Cancel and Open (focus: see U12). | 05-16 |
| S8 | D-18 | *Add LINK to ITEM (Drag and Drop)* 1a/1b | "While a recognisable item is dragged over the Links control the copy cursor is shown, with the accent highlight only when the drop would be accepted; an unacceptable drop is refused at the drop with the message, never silently." | 05-07 |
| S9 | D-09, D-10, D-18 | same use case, Additional Information | "A dropped URL must use the scheme http, https or mailto (entity-model 2.3); the page title is taken only from what the drag source supplies, never fetched." (Resolves "the SYSTEM does not validate" against the entity-model scheme rule.) | 05-07 |
| S10 | 05-07 | same use case, Additional Information | "A dropped file or folder must have a complete local path; plain text is accepted only when the whole text is one http or https address (no spaces, at most 2048 characters). The page title comes from the browser's link data (text/x-moz-url) or, failing that, from the name of the internet-shortcut file the browser offers." | 05-07 |
| S11 | 05-10 | same use case, flow 5a, Additional Information | "Only emails convert. Appointments, contacts, tasks and notes, and encrypted or digitally signed (S/MIME) emails, are refused with flow 5a, as is an email larger than 100 MB. An Outlook item attached to the email that is not itself an email is kept inside the copy as an Outlook (.msg) file." | 05-10 |
| S12 | D-21 | same use case, Additional Information | "An .eml or .msg file whose path is inside the USER's temporary folder (where mail clients put dragged messages) is handled as an email: it is copied into the managed storage, never linked in place." | 05-13 |
| S13 | D-22 | same use case, step 3 and 5a | "For an email the dialog shows the Target as "Email (saved as an .eml copy)"; the message is read when it is dropped, so a message that cannot be read is reported at once (5a) and no dialog opens." | 05-13 |
| S14 | D-24 | *Remove LINK from ITEM*, new 2a.0 | "When another LINK of the same ITEM references the same managed LINK file (the same file, however its relative path is spelled), the file is still in use: the two-choice confirmation of step 2 is shown and nothing is marked for deletion." | 05-17 |
| S15 | 05-09 | *Save ITEM* 3a (wording) | "A staged file cannot be deleted (it is open in another program, read-only, or not inside the managed files folder): the Save is not failed or rolled back. One notice names each file left on disk with its cause and says the ITEM was saved. A staged file that no longer exists, or whose folder is gone, is ignored." | 05-09 |
| S16 | 05-09 | *Save ITEM* 3 (precision) | "A staged file that a LINK of the saved ITEM still references (the same file, however its relative path is spelled) is kept." | 05-09 |
| S17 | 05-17 | *Save ITEM* 3 (precision) | "Staged file deletions do not count as a change to the ITEM's own data." (A draft whose only change is a staged deletion writes no ITEM record and keeps LastModifiedDate; the file is still deleted.) | 05-17 |
| S18 | wave-11 integration fix (orchestrator, `36921a7` RED, `fa8ba76` GREEN) | *Save ITEM* and *Close ITEM PAGE*, postcondition on created files | "A file created on the ITEM PAGE (New document, an email copy) that no LINK references at Save, or at a leave without changes (for example its "Add LINK" was undone), is deleted after the commit, best effort, like a staged file. "Remove link only" of such a file is the USER's choice to keep it: it is then never deleted." | orchestrator, wave 11 |
| S19 | 05-18 orchestrator decision, extended by the wave-11 fix | *Close ITEM PAGE*, new 1a | "If the SYSTEM is still creating a file for the ITEM (New document: the file is being written or opened; a dropped email: its .eml copy is being written), it finishes that first. The file is then linked in the draft and counts as created since the last save; if creating it failed, nothing was added. The flow then continues with the check for unsaved changes." (05-18 wrote the New document half; the orchestrator fix added the .eml copy as a tracked pending operation.) | 05-18, orchestrator wave 11 |
| S20 | 05-18 | *Close ITEM PAGE* 2b.3 (precision) | "Discard: the SYSTEM deletes the managed files created on the ITEM PAGE since the last save (a file already gone is ignored), then closes the page without saving. Files marked for deletion with "Delete file and remove link" are not deleted: the marking is discarded with the other changes." | 05-18 |
| S21 | BKLG-08 | *Delete or Archive ITEM* 3a.3 and 3a.3a | 3a.3: "the SYSTEM permanently deletes the ITEM and all its data, then the listed files from disk. When the ITEM cannot be deleted (3c), no file is deleted." 3a.3a: "A listed file cannot be deleted from disk: the ITEM is deleted anyway; the SYSTEM shows one notice naming each file left on disk with its cause and saying that the ITEM was deleted. A file that no longer exists is ignored." | 05-11 |
| S22 | BKLG-08 | *Delete or Archive ITEM*, Additional Information | "A LINK whose Target is a complete path is the USER's own file, even when it points into the managed files folder: it is never listed and never deleted with the ITEM." | 05-11 |
| S23 | D-12 | *Create FILE and add LINK* step 5 | "The empty document carries the settings that make Word open it in its current mode, not in Compatibility Mode." | 05-12 |
| S24 | 05-12 | *Create FILE and add LINK* 6a | "The launch fails: the SYSTEM deletes the new file, adds no LINK and shows the cause. If the file cannot be deleted (another program holds it), the notice names it as left on disk." | 05-12 |

### `ui-ux-specs.md` 1.22 -> 1.23

| # | Id | Section | Proposed text | Plan |
|---|----|---------|---------------|------|
| U1 | D-02 (FLAG: conflict with system-use-cases *Add LINK (Manual)* / *Edit LINK*) | 1.11 Dialogs, link dialog | Replace "... or the target is neither a path nor a URL, "Set link" is disabled and a hint says "Enter a caption and a target." or "Enter a file path or a URL."" with "... or the target is neither a complete local path, a path inside the managed files folder, nor an http, https or mailto URL, "Set link" is disabled and a hint says "Enter a caption and a target." or "Enter a file path or an http, https or mailto address."" The code follows D-02 (USER-confirmed 2026-11-23, recorded in system-use-cases); ui-ux-specs 1.11 contradicts it until updated. | 05-02 |
| U2 | D-05, D-06 (+ D-10 layout) | 1.11 ITEM PAGE (editable), new bullet after the Contents editor | "**Links control.** The Links control closes the column. Each row shows, in this order, a grip handle (the card grip's look: rests at the grip opacity, brightens on hover; never a Tab stop; disabled on a page opened for viewing), an outline icon for the kind of target (globe-alt for a web address, envelope for a mail address or a saved email, document-text for a note, folder for a folder, document for any other file, the link icon when the target cannot be opened), the caption as an accent-coloured underlined clickable text whose tooltip is the target, and the circular small pencil and "×" (28 DIP). The caption, the pencil and the "×" are Tab stops. The kind is read from the target text only, never from the disk: a path that ends with a separator or whose last part has no extension counts as a folder; a saved email and a note are the managed files named email-... and note-.... Under the list the secondary buttons "Add link" and "New document" sit on one line, in that order. The list scrolls when it is taller than 240 DIP. The control reserves the 2 DIP drop-highlight border at all times (transparent when not highlighted)." | 05-03, 05-15, 05-06, 05-08, 05-12, 05-07 |
| U3 | D-08 (+ conflict 39 vs 40) | 2.1 page-history step names | Add "Add LINK '<caption>'", "Edit LINK '<caption>'" (the caption after the edit), "Remove LINK '<caption>'" (one step for the removal and, for a managed file, the staging of its deletion) and "Move LINK '<caption>'". Rephrase the shortening rule for all names: "names longer than 40 characters are shortened to their first 39 characters followed by "…"". (FLAG: 2.1 now says "longer than 39 characters are shortened to 39 + '...'"; the code since Phase 4 keeps a 40-character name whole. The alternative is to change `ShortTagName` once for all steps.) | 05-03, 05-06, 05-08, 05-17 |
| U4 | D-07 | 1.10, new bullet after the TAG-badge bullet | "Dragging a LINK row by its grip uses the card feedback (dimmed source, translucent copy, a 2 DIP accent line between rows, scrolling inside the Links list); the line is hidden while the pointer is outside the list. `Esc` cancels and is consumed; a release outside the list, a dialog that opens, an Undo or a Redo cancel with no change. On a page opened for viewing the grip is disabled." | 05-06 |
| U5 | D-10 | 1.10, new bullet | "Dragging one file, folder, URL or email over the Links control shows a 2 DIP accent border and a pale blue fill; an unacceptable drag shows the copy cursor without highlight." | 05-07 |
| U6 | 05-13 | 1.10 (Links drop feedback) | "While a dropped email is read from the application it was dragged from, the pointer shows the wait cursor." | 05-13 |
| U7 | 05-08 | 1.11 Dialogs | "Remove link?": heading "Remove link?"; message "The link '<caption>' will be removed from this ITEM."; buttons Cancel and "Remove link" (primary); Esc = Cancel. Shown by EditItem.RemoveLink for a LINK whose Target is not a managed file. | 05-08 |
| U8 | D-24 | 1.11 Dialogs | "The remove-link dialog of a LINK to a managed file has the heading "Remove link?", the text "'<caption>' points to a file the app manages: <file name>." and the buttons Cancel, "Delete file and remove link" (neutral) and "Remove link only" (primary, rightmost, initial focus); `Esc` cancels." (Button order as built, like the other three-choice dialogs; 05-17's plan text had "Cancel, Remove link only, Delete file": see Q5.) | 05-17 |
| U9 | BKLG-08 | 1.11 Dialogs | "The managed-files dialog of Delete ITEM has the heading "Delete ITEM and its files?", the line "'<ITEM title>' has files the app manages:", and one row per file, "<file name> - <LINK caption>", each file once, in the order of its first LINK. The list is not a Tab stop and scrolls beyond 240 DIP. The buttons read Cancel, "Delete ITEM and files" (neutral), "Delete ITEM only" (primary, rightmost, initial focus), the order of the other three-choice dialogs. Esc is Cancel." | 05-11 |
| U10 | ITEM-14 | 1.11 Dialogs | "The New document dialog is the link dialog with only the Caption field (pre-filled "Note", selected), the heading "New document" and the buttons Cancel and "Create"." | 05-12 |
| U11 | D-10 | 1.11 Dialogs, link dialog | "In the dialog of a drop the Target field is read-only but can still be focused and selected, so the path can be copied; only the Caption is editable and takes the first focus." | 05-07 |
| U12 | D-17 (FLAG: conflict with 2.1 Confirmation) | 1.11 Dialogs and 2.1 Confirmation | 1.11: "The "Open this file?" confirmation (Open LINK 3d) names the file, has the buttons Cancel and Open, and gives the initial focus to Cancel, so Enter on an unread dialog opens nothing; Esc and every dismissal are Cancel." 2.1: "The primary button has the initial focus, except in a confirmation whose safe answer is Cancel ("Open this file?", Open LINK 3d), where Cancel has it." (Check the exact wording of the existing 2.1 sentence when applying.) | 05-16 |
| U13 | 05-04 | 1.11 Failure notices (examples) | Open LINK: title "The link could not be opened"; detail one of "Only http, https and mailto addresses can be opened.", "The path is not a complete file or folder path.", "The path points outside the managed files folder.", "The link has no target.", "The file or folder does not exist: <full path>.", "No application is associated with <ext> files.", "No application is associated with files without an extension.", "No application is set up for mailto addresses.", or the system's message for a launch failure; each followed by "Your data is unchanged." (proven again by the Links smoke). | 05-04 |
| U14 | D-09 | 1.11 Failure notices | Drop refused: "That item cannot be added as a LINK" / "Drop one file, folder, web address or email at a time." / "Your data is unchanged." | 05-07 |
| U15 | 05-09 | 1.11 Failure notices | "A file left on disk after a Save: the title "A file was left on disk" ("Files were left on disk" for more than one), the text "<file name>: <cause>" for each file in the order they were marked, then "The ITEM was saved." The causes are "The file is open in another program.", "The file is read-only.", "Todo2026 has no permission to delete the file." and "It is outside the managed files folder."" (Confirm the four cause texts: Q6.) | 05-09 |
| U16 | BKLG-08 | 1.11 Failure notices | "A file left on disk after Delete ITEM: the title "A file was left on disk" ("Files were left on disk" for more than one), the text "<file name>: <cause>" for each file in the order of its LINK, then "The ITEM was deleted." The causes are those of a file left on disk after a Save." | 05-11 |
| U17 | ITEM-14 | 1.11 Failure notices | "Creating a document fails: the title "The document could not be created", the cause, then "Your data is unchanged.". Causes: "No application is associated with .docx files." (4a); "The folder could not be created.", "Todo2026 has no permission to create a file in the managed files folder.", "Every name for this file is already taken in the managed files folder." (5a); the system's message for a failed launch (6a). When the new file cannot be removed after a failed launch, the notice adds "The new file was left on disk: <file name>: <cause>"." (Confirm the three 5a causes: Q6.) | 05-12 |
| U18 | 05-13 | 1.11 Failure notices | "Adding a dropped email fails: the title "The email could not be added", the cause, then "Your data is unchanged.". Causes: "The message format cannot be converted." (a drag that carries no readable mail, including the new Outlook's description of a mail), "The email is larger than 100 MB.", the converter's causes (not an email, encrypted or signed, too deeply nested), the managed-files causes of Create FILE and add LINK, and "The ITEM PAGE was closed before the copy was saved."" | 05-13 |
| U19 | 05-18 | 1.11 Failure notices | "A created file left on disk after Discard: the title "A file was left on disk" ("Files were left on disk" for more than one), the text "<file name>: <cause>" for each file in the order they were created, then "Your changes were discarded." It appears after the ITEM PAGE has closed, on the page the USER returns to. The causes are those of the Save notice." | 05-18 |
| U20 | 05-15 | 2 Rules, new bullet after the Phase 4 field-scoped-keys bullet | "The Links actions (`EditItem.AddLink:Manual` to `EditItem.OpenLink`) form the surface of the Links control. `Esc` of `EditItem.MoveLink` cancels a drag on that control only and is consumed there, so it never clashes with `EditItem.Close` (`Esc`). None of these actions is bound at window level." | 05-15 |
| U21 | D-05 | 2.4 `EditItem.OpenLink` (trigger cell or note) | "The caption of a LINK is an accent-coloured, underlined button. It is a Tab stop, Space and Enter open it, and its tooltip shows the target. A Ctrl+Click on the row (the caption included) edits the LINK instead." | 05-04 |
| U22 | D-03, D-25 | 2.4 `EditItem.OpenLink`, embedded links | "... Ctrl+Click while the Contents are editable (a plain click places the caret; the pointer is a hand while Ctrl is held over the link, and resting on the link shows the tooltip "Ctrl+Click to open", which any key or mouse button dismisses); a plain click in read-only mode (the pointer is a hand over the link and no tooltip is shown)." (Manual ToolTip variant shipped, 05-05 "Tooltip variant (D-25)".) | 05-05 |
| U23 | 05-08 | 2.4 `EditItem.EditLink` (refinement) | "Also, Ctrl-click on the row of the link list (not on its "×")." | 05-08 |
| U24 | ITEM-14 (observation 05-15) | 2.4 `EditItem.AddLink:CreateAndLink` trigger cell, which ends in ";" | Complete it: "Button "New document" on the Links control; asks for a caption, creates a new Word note in the managed files folder, opens it and adds a LINK to it." | 05-12, 05-15 |
| U25 | USER decision 2026-11-25 | 2.4 Contents editor, append | "The editor's other built-in RichTextBox shortcuts (lists Ctrl+Shift+L/N, alignment Ctrl+E/J/L/R, font size Ctrl+]/Ctrl+[, subscript and superscript Ctrl+=/Ctrl+Shift+=) stay available; what they write is part of the stored Contents format." (The 05-01 allowlist admits what they write; recorded in STATE.md Phase 5 log.) | 05-01 |

### Questions, no change proposed

| Id | Question | Recommendation | Plan |
|----|----------|----------------|------|
| Q1 | "Delete ITEM and files" also deletes a managed file that another ITEM links to (a relative managed target can be typed into another ITEM's link dialog); that LINK then points to a missing file. The spec is silent. | Keep as built for v1: managed files are created per ITEM, and sharing one needs a deliberate typed path. If the USER agrees, one optional line in *Delete or Archive ITEM* Additional Information: "A managed file is deleted with its ITEM even when another ITEM links to it." The alternative (leave such files out and say so) needs a store-wide read of LINKs. | 05-11 |
| Q2 | The whole application is closed with Discard while Word holds a created file: the file stays on disk and no notice is shown, because the window is gone. | Accept, and add one sentence to *Close ITEM PAGE* 2b.3a: "When the application is closing, a file that cannot be deleted is left on disk without a notice." Keeping the window open to show the notice would contradict the USER's close request. | 05-18 |
| Q3 | The .eml copy keeps the Message-Id but not In-Reply-To or References, while COVERAGE.md marks `msg:message-ids (Message-Id, In-Reply-To, References)` as INTEGRATE. | Accept A3's wording ("transport headers other than the Message-Id are dropped") for v1 and mark that COVERAGE row as partial: the copy opens and replies correctly; only the thread chain of a reply is shorter. The alternative is a small later plan that copies the two reply ids. A gap for the verifier either way. | 05-10 |
| Q4 | The three known conflicts between normative documents: ui-ux-specs 1.11 link hint vs D-02 (system-use-cases); 2.1 step-name shortening 39 vs the code's 40; 2.1 "the primary button has the initial focus" vs D-17 Cancel-first for "Open this file?". | Covered by items U1, U3 and U12 above, each with a proposed resolution; listed here only for traceability. | 05-02, 05-03, 05-16 |
| Q5 | Button order of the managed-file "Remove link?" dialog: built Cancel / "Delete file and remove link" / "Remove link only" (primary, rightmost, initial focus), like the other three-choice dialogs; 05-17's plan text listed "Cancel, Remove link only, Delete file". | Keep as built (U8), consistent with the Archive/Delete and managed-files dialogs. | 05-17 |
| Q6 | Cause texts chosen during execution: the four "left on disk" causes (U15) and the three 5a causes of New document (U17). | Confirm as written; they are plain, specific and shared by the Save, Delete ITEM and Discard notices. | 05-09, 05-12 |
| Q7 | Save validates every LINK of the draft, unchanged ones too (like TAGs): a tampered store holding a blank-caption LINK makes that ITEM unsaveable until the LINK is edited or removed. | Observation only; consistent with the TAG rule. | 05-03 |
| UIA | Stale child peers on LINK rows and the probable record-text announcement of a row (findings 1 and 2 above). | A Phase 6 hardening item (UI-07), not a spec change. | 05-14 |

## Edge-coverage ledger

The spec-less edge probe of the planner listed 41 rows (ITEM-11 x3, ITEM-12 x5, ITEM-13 x4, ITEM-14 x2, ITEM-15 x1, ITEM-16 x5, ITEM-17 x1, ITEM-18 x1, ITEM-19 x5, ITEM-20 x5, BKLG-08 x7, INTEG-01 x1, INTEG-02 x1). Each row maps to the plan and the `must_haves` truth that covers it. "Assumption" rows are the three the probe could not classify; the planner flagged them, and the verifier should treat them as assumptions, not as evidence.

| # | Requirement | Edge class | Plan | Covering truth (`must_haves`) | Kind |
|---|-------------|-----------|------|-------------------------------|------|
| 1 | ITEM-11 | adjacency | 05-03 | Adding a LINK identical to an existing one appends a second entry; both are kept and shown | authored |
| 2 | ITEM-11 | empty | 05-03 | A blank or whitespace-only Caption or Target keeps the dialog open with its hint and adds nothing (3a, 3b); Cancel or Esc adds nothing (3c) | authored |
| 3 | ITEM-11 | ordering | 05-03 | A new LINK always goes to the end; equal LINKs keep their insertion order | authored |
| 4 | ITEM-12 | adjacency | 05-07 | Dropping the same file, folder or URL twice adds two LINKs | authored |
| 5 | ITEM-12 | empty | 05-07 | No readable data: None effect; an empty FileDrop array, URL or whitespace text is rejected with the D-09 notice; exactly one item accepted, more rejected (1b) | authored |
| 6 | ITEM-12 | encoding | 05-07 | UniformResourceLocatorW and text/x-moz-url decoded as UTF-16, UniformResourceLocator with the ANSI code page (not Encoding.Default); trailing NULs removed | authored |
| 7 | ITEM-12 | concurrency | 05-07 | A drop while a dialog is open or with IsReadOnly changes nothing and opens no second dialog; the draft changes only after Confirm, on the UI thread | authored |
| 8 | ITEM-12 | ordering | 05-13 | D-09 detection order: a single virtual .msg/.eml with FileContents is an email; a .url virtual file falls through to the URL rules; then the FileDrop and URL rules | authored |
| 9 | ITEM-13 | adjacency | 05-13 | Two emails with the same subject dropped in the same second get distinct names (-2) and two LINKs | authored |
| 10 | ITEM-13 | empty | 05-13 | An empty subject opens the dialog with an empty Caption; Set link stays disabled until a caption is typed (4a); slug "untitled" when nothing ASCII is left | authored |
| 11 | ITEM-13 | ordering | 05-13 | The .eml copy is created only after Confirm and Caption validation; the LINK is appended after the file exists (step 5) | authored |
| 12 | ITEM-13 | concurrency | 05-13 | Cancel or dismissal leaves no .eml (4b); bytes held in memory between Drop and Confirm; atomic write (.tmp then move); the draft changes only on the UI thread after the file exists | authored |
| 13 | ITEM-14 | idempotency | 05-12 | Two New document actions in the same second with the same caption create two files (-2) and two LINKs | authored |
| 14 | ITEM-14 | concurrency | 05-12 | Association check before anything is created; the package is closed before the launch; the launch runs on a worker; the draft changes only on the UI thread after a successful launch | authored |
| 15 | ITEM-15 | (unclassified) | 05-03 (+ 05-17) | Position kept on Edit, equal values are no change (3c), a managed relative target survives Edit (D-23); an Edit of a LINK whose file is staged does not unstage it (05-17) | **assumption** |
| 16 | ITEM-16 | adjacency | 05-08 (+ 05-17) | Removing one of two identical LINKs removes only that entry (by row index); 05-17: another LINK still referencing the same managed file shows the two-choice dialog and stages nothing | authored |
| 17 | ITEM-16 | empty | 05-08 | Removing the last LINK leaves an empty Links list, valid for saving | authored |
| 18 | ITEM-16 | ordering | 05-08 | After a removal the gap closes and the rest keep their relative order | authored |
| 19 | ITEM-16 | concurrency | 05-08 (+ 05-17) | A removal never touches the disk; the "x" is disabled while a dialog is open and with IsReadOnly; never behind an open dialog (05-17: nothing touches the disk before Save) | authored |
| 20 | ITEM-16 | idempotency | 05-17 | StagedDeletions is a set keyed by ManagedPath.Normalize: staging the same file twice stages it once | authored |
| 21 | ITEM-17 | (unclassified) | 05-06 | A drop in place is no change; every cancel path leaves the draft as before; moves are by index, so duplicates are unambiguous (also proven by the Links smoke: real drag, Esc mid-drag) | **assumption** |
| 22 | ITEM-18 | concurrency | 05-04 (+ 05-16) | Existence, final-path and association checks and the launch run on a worker; the notice or confirmation is shown on the UI thread; OpenLinkCommand cannot run while a dialog is open (05-16: no second dialog, Cancelled) | authored |
| 23 | ITEM-19 | empty | 05-03 | A draft whose Links list is empty saves an empty list | authored |
| 24 | ITEM-19 | adjacency | 05-09 | A staged file that a LINK of the saved draft still references is not deleted | authored |
| 25 | ITEM-19 | ordering | 05-09 | The record is committed first, then the files are deleted in staging order; a deletion failure never undoes the commit | authored |
| 26 | ITEM-19 | idempotency | 05-09 | A second Save without changes is disabled; deleting a staged file already gone is no error and no notice | authored |
| 27 | ITEM-19 | concurrency | 05-09 | Save on the UI thread, atomic transaction, file deletion strictly after the commit; a file held open by Word is reported as left on disk | authored |
| 28 | ITEM-20 | adjacency | 05-18 | Only files created since the last save are deleted on Discard; a saved document and files a saved LINK references are never deleted | authored |
| 29 | ITEM-20 | empty | 05-18 | Discard with an empty created set deletes nothing; a page with no unsaved changes closes at once | authored |
| 30 | ITEM-20 | ordering | 05-18 | On Discard: files deleted first, then the page closes, then the leftover notice on the page the USER returns to | authored |
| 31 | ITEM-20 | idempotency | 05-18 | A created file that no longer exists is ignored on Discard without a notice | authored |
| 32 | ITEM-20 | concurrency | 05-18 | Closing the window with unsaved changes runs the same Discard path (ConfirmLeaveAsync); Cancel keeps the files and the draft | authored |
| 33 | BKLG-08 | boundary | 05-11 | Zero LINKs to managed files: deleted with no second dialog (3a.1); one or more show the dialog | authored |
| 34 | BKLG-08 | adjacency | 05-11 | Several LINKs to the same managed file list it once, with its first LINK's caption | authored |
| 35 | BKLG-08 | empty | 05-11 | An ITEM with no LINKs behaves as BKLG-07 | authored |
| 36 | BKLG-08 | ordering | 05-11 | Files listed and deleted in the order of their first LINK; the record is always deleted before any file | authored |
| 37 | BKLG-08 | precision | 05-11 | No numeric precision, rounding or overflow applies; dialog and notice report exact names and an exact count | authored, **backstop** (`verification: backstop`) |
| 38 | BKLG-08 | idempotency | 05-11 | A file already gone is ignored without a notice; a second Delete of the same ITEM is impossible (its card is gone) | authored |
| 39 | BKLG-08 | concurrency | 05-11 | Managed files read before the dialogs, nothing written while a dialog is open; ITEM gone at the choice (3c): "The ITEM could not be deleted" and no file deleted | authored |
| 40 | INTEG-01 | (unclassified) | 05-04 | The launcher only calls the shell with UseShellExecute = true; the source scan test (`IntegrationScanTests`, 05-05) fails on hardcoded Explorer or Office executables; real launches are a UAT item | **assumption** |
| 41 | INTEG-02 | concurrency | 05-07 | The FileDrop paths (and all dialog data) are read synchronously inside Drop, before the first await, because the OLE data object is only valid during Drop | authored |

**Count check:** 38 authored truths (rows 1-14, 16-20, 22-39, 41) + 3 flagged assumptions (rows 15 ITEM-15 in 05-03, 21 ITEM-17 in 05-06, 40 INTEG-01 in 05-04) = **41** probe rows. Per requirement: ITEM-11 3, ITEM-12 5, ITEM-13 4, ITEM-14 2, ITEM-15 1, ITEM-16 5, ITEM-17 1, ITEM-18 1, ITEM-19 5, ITEM-20 5, BKLG-08 7 (one backstop), INTEG-01 1, INTEG-02 1. Truths that restate a row in a second plan (05-17 for ITEM-16 adjacency and concurrency, 05-16 for ITEM-18 concurrency) are listed in the same row, not counted twice.

## End-of-phase human checks

For the verifier (`workflow.human_verify_mode` is end-of-phase): the `<human-check>` items of the plans plus the manual-only rows of 05-VALIDATION, in the Debug build (`.\run`) unless stated.

1. **Real drops (05-07, ITEM-12, INTEG-02):** drag one file and one folder from Explorer and one link from Edge or Chrome onto the Links control: each shows the accent border and pale blue fill, opens the dialog with the read-only target, and becomes a LINK; dragging two files shows the Copy cursor without highlight and, on drop, the notice "That item cannot be added as a LINK".
2. **Real launches (05-04, ITEM-18, INTEG-01):** one click on a LINK opens a URL in the default browser, a folder in Explorer and a .txt or .pdf file in its application; a LINK to a file with an extension nobody handles (for example x.zzz9) shows the notice and no "Open with" window.
3. **Files that run code (05-16, D-17):** a LINK to a .cmd file asks "Open this file?" with Cancel focused; Enter or Esc on the fresh dialog starts nothing.
4. **Ctrl+Click on embedded links (05-05, D-03, D-25):** holding Ctrl over an embedded link in the Contents shows the hand cursor; resting the pointer on a link shows "Ctrl+Click to open"; Ctrl+Click opens the target; a plain click puts the caret into the link caption without opening anything.
5. **Grip drag look (05-06):** dragging a LINK by its grip with the real mouse shows the dimmed row, the translucent copy and the accent line; Esc in the middle cancels without closing the page (the Links smoke proves the behaviour; the look is the human check).
6. **New document (05-12, ITEM-14):** "New document" opens the new note in the associated word processor (Word or LibreOffice) with no "Compatibility Mode" in Word's title bar; the LINK appears.
7. **Discard removes it (05-18, ITEM-20):** "New document", then closing the ITEM with Discard removes the new file from the Files folder; with the document still open in Word the page closes and the notice names the file. (05-09 companion: Save with a staged file held open by Word shows "A file was left on disk".)
8. **Links control look (05-03, 05-15, D-05, D-06):** with three LINKs (a URL, a folder, a file) the Links list sits under the Contents, each row shows the right icon, the caption and the pencil and "x", the caption tooltip shows the target, and the list scrolls once it is taller than the reserved height.
9. **Managed-files dialog (05-11, BKLG-08):** on the BACKLOG, Delete an ITEM that has a saved email or a new document: the second dialog lists the file and its caption with "Delete ITEM only" focused; the layout matches the Archive/Delete dialog.
10. **OPTIONAL, new Outlook (05-13, D-21):** with the new Outlook signed in to a free account, run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts\drop-format-logger.ps1`, drag one mail onto its window and send the log (`%TEMP%\Todo2026.DropFormats.log`; it may contain the subject or the sender); also drag the same mail onto the Links control and note whether it becomes a LINK or shows "The email could not be added".

The real classic-Outlook drag is UNVERIFIED on this machine (no Outlook licence, D-11); it is proven only against a simulated data object and real Outlook-authored .msg files.

## Next Phase Readiness

Task 3 passed (2026-11-27). The phase goes to verification: the verifier collects the human checks above and the USER's confirmation of the write-back list; the orchestrator applies the confirmed items to `.specs/` and bumps the versions.

## Self-Check

Self-Check: PASSED
- `scripts/smoke-phase1.ps1` holds 19 `$Scenarios[...]` entries, `Get-LinkCaptions` and `Get-LinkRowPoint`; commits `d3fbaa4`, `6bea2a8` reachable from main.
- `git diff --name-only c8bc983 HEAD -- .specs` prints nothing.
- Headings "Phase spec write-back list", "Edge-coverage ledger", "End-of-phase human checks", "USER smoke run" present; UNVERIFIED stated for classic Outlook.
