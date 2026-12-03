---
phase: 06-archive-settings-completion
plan: 26
subsystem: testing
tags: [smoke, publish, phase-gate, spec-write-back, edge-ledger, d-29, d-30]

requires:
  - phase: 06-archive-settings-completion
    provides: "plans 06-01 to 06-25 (features, hardening, 23 smoke scenarios); DI-01 fix c038542 and DI-03 fix abf5e54"
provides:
  - "Executor run of verify, publish and the 23 smoke scenarios on the published build"
  - "Phase spec write-back list, decision requests, edge-coverage ledger, D-30 disposition, end-of-phase human checks (below)"
affects: [phase 6 verification, spec write-back after the USER confirms]

key-files:
  created:
    - .planning/phases/06-archive-settings-completion/06-26-SUMMARY.md
  modified: []

key-decisions:
  - "The plan itself edited no spec file; the write-back list was applied after the USER's approval on 2026-12-03 (see Spec write-back outcome)"
  - "DI-01 and DI-03 are fixed and are not open decisions; the DI-03 wording is in the write-back list (U8)"

requirements-completed: [ARCH-01, ARCH-02, ARCH-03, ARCH-04, ARCH-05, ARCH-06, ARCH-07, ARCH-08, SETT-02, SETT-03, SETT-04, UI-06, UI-07]

coverage:
  - id: D1
    description: "verify, publish and smoke All (23 scenarios) on the published build, executor run"
    verification:
      - kind: automated_ui
        ref: "scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All"
        status: pass
    human_judgment: true
    rationale: "The authoritative run is the USER's hands-off run (Task 3)"
  - id: D2
    description: "Phase spec write-back list and decision requests"
    verification: []
    human_judgment: true
    rationale: "CLAUDE.md: spec decisions are recorded only after the USER confirms them"
  - id: D3
    description: "Edge-coverage ledger, D-30 disposition and end-of-phase human checks"
    verification: []
    human_judgment: true
    rationale: "Mapping documents for the verifier; they prove nothing by themselves"

actuals:
  tokens: 13750
  tasks: 2
  commits: 0
commits: 0
plan_head_before: 97e128c317109bb5b0f3e6edb4585931da4a2a08
plan_head_after: 97e128c317109bb5b0f3e6edb4585931da4a2a08
# Measured before the SUMMARY's own commit: Task 1 changed no file, Task 2 produced only this SUMMARY.

duration: 15min
completed: 2026-12-03
status: complete
---

# Phase 6 Plan 26: phase gate, spec write-back list and decision requests

**All three tasks are done. The USER ran Task 3 and applied-spec approval followed on 2026-12-03.**

## Status of the tasks

| Task | Name | Status |
|------|------|--------|
| 1 | Tracer: verify, publish, 23 smoke scenarios on the published build | done: `VERIFY PASSED`, `PUBLISH PASSED`, `SMOKE PASSED` (23) |
| 2 | SUMMARY lists | done |
| 3 | USER runs verify, publish and the smoke, hands off the desktop | done |

## Smoke runs

Executor runs on 2026-12-03, in the plan's worktree at base `97e128c` (the merged code of the 25 plans, with the DI-01 and DI-03 fixes). Each command ran once and exited 0. No foreground-guard failure, no rerun, no `FAIL` line, no `NOTE` line (the old DI-03 behavior is gone), no change to `scripts/smoke-phase1.ps1`.

`scripts/verify.ps1` (last lines; the build reported 0 warnings and 0 errors):

```
Superato!     - Non superati:     0. Superati:  2323. Ignorati:     2. Totale:  2325. Durata: 2 m 1 s - Todo2026.Tests.dll (net10.0)
VERIFY PASSED
```

The two ignored tests are `Theme_LoadsAndInterResolves` and `IconStroke_FollowsInheritedForeground`.

`scripts/publish.ps1` (last lines):

```
  Todo2026.App -> C:\Projects\Todo26\.claude\worktrees\agent-acf76d656910d878e\artifacts\publish\win-x64\
PUBLISH PASSED
```

`scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All` (about 7 minutes; last 24 lines, after `PASS` for the 15 scenarios from Launch to Filter):

```
PASS Tags
Scenarios run: Tags
SMOKE PASSED
PASS Contents
Scenarios run: Contents
SMOKE PASSED
PASS Links
Scenarios run: Links
SMOKE PASSED
PASS Archive
Scenarios run: Archive
SMOKE PASSED
PASS Export
Scenarios run: Export
SMOKE PASSED
PASS DataPath
Scenarios run: DataPath
SMOKE PASSED
PASS KeyboardAudit
Scenarios run: KeyboardAudit
SMOKE PASSED
Scenarios run: Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence, ItemEdit, SettingsTags, Filter, Tags, Contents, Links, Archive, Export, DataPath, KeyboardAudit
SMOKE PASSED
```

Afterwards no `Todo2026.exe` or `testhost` process was running, and `%TEMP%` held the same number of `Todo2026.Smoke.*` folders (42, all older) as before the run.

## USER smoke run

The USER reported on 2026-12-03: `VERIFY PASSED`, `PUBLISH PASSED`, `SMOKE PASSED` (final lines only; the `Scenarios run:` line was not pasted).

## Spec write-back outcome

The USER, 2026-12-03: "you can change the specs to align with code". Read by the orchestrator as approving the write-back list below, with every open question recorded as built: DR1 drag-only (no spec change), DR2 A, DR3 A, DR4 A, DR5 A (oldest created first), DR7 accept all. No code changed. Applied: architectural-decisions 1.17, entity-model 1.8, system-use-cases 1.59, ui-ux-specs 1.24. `verify.ps1` afterwards: 2323 passed, 0 failed, 2 ignored. DR6a (DI-02) and DR6b stay as built; DI-02 remains open in deferred-items.md.

---

## Phase spec write-back list

**Applied on 2026-12-03** (see "Spec write-back outcome"). The list below is as it was compiled for the USER's confirmation, before any spec was edited. All five documents are `consolidated`, none is `frozen`; the items were applied per file in one pass with one version bump per touched document. "§" is a section number, not a version.

| Document | Version | Items |
|----------|---------|-------|
| `architectural-decisions.md` | 1.16 -> 1.17 | A1-A7 |
| `entity-model.md` | 1.7 -> 1.8 | E1 |
| `system-use-cases.md` | 1.58 -> 1.59 | S1-S24 |
| `ui-ux-specs.md` | 1.23 -> 1.24 | U1-U27 |
| `requirements.md` | stays 1.2 | no item names it |

Items marked *optional* can be refused on their own. After applying, run `scripts/verify.ps1`: the conformance tests of 06-23 read `system-use-cases.md` and `ui-ux-specs.md` §2.

### Places where a spec disagrees today (flagged per CLAUDE.md)

| Conflict | Impact | Resolved by |
|----------|--------|-------------|
| `ui-ux-specs.md` §1.11 Contents editor ("buttons do not take the keyboard focus", "color popups are mouse-driven") against requirements UI-07 and the build of 06-21 | the spec forbids the keyboard path that exists | U16 |
| `ui-ux-specs.md` §1.10 ("cards ... never are" Tab stops) against D-08 (USER, C-2) | same kind | U2 |
| `system-use-cases.md` *Open LINK* 3a (association checked before any file) against the `.lnk` rule of D-30 | a shortcut is launched without the query | S20 |
| `system-use-cases.md` *Export ARCHIVE* DOCX (metadata "..., Links, CreatedDate, ArchivedDate") against D-19 (Created, Archived, then Links) | order differs from the spec text | S6 |
| `ui-ux-specs.md` §2.5 `Archive.ReopenItem` ("archive-restore icon") against Heroicons only (USER, C-4) | icon name differs | U21 |
| `system-use-cases.md` *Change Data Path*, Additional Information ("the application offers no such option" to delete data) against its own step 6 and 3a | self-contradiction | S18 |
| `architectural-decisions.md` §1.4 ("converts from the FlowDocument", "the same FlowDocument walker") against the XML walk (USER, C-3) | wording | A2 |

### `architectural-decisions.md` 1.16 -> 1.17

**A1. D-16, §1.2 (06-04).** New table row, and drop "(DOCX generation)".

```diff
+ | DOCX generation | `DocumentFormat.OpenXml` (Open XML SDK) 3.5.1, MIT, with its pinned dependency `DocumentFormat.OpenXml.Framework` 3.5.1; referenced by the App project only; output checked with `OpenXmlValidator` (Office 2019) in tests. |
- Libraries not listed here (DOCX generation) are to be selected during the implementation process, within the constraints of the use cases.
+ Libraries not listed here are to be selected during the implementation process, within the constraints of the use cases.
```

**A2. D-17 (C-3, wording resolved by the USER), §1.4 ITEM Contents format (06-02).**

```diff
- Any export (e.g. DOCX) converts from the FlowDocument and is the exporter's concern.
+ Any export (e.g. DOCX) converts from the stored FlowDocument XAML and is the exporter's concern.
- The same FlowDocument walker feeds the DOCX export.
+ The same walker over the stored FlowDocument XAML (an XML walk; no FlowDocument is parsed) feeds the JSON and the DOCX export.
```

The first replaced sentence was not in the plan items; it is added here because it says the same thing as the second.

**A3. D-18, §1.4, append to the JSON export sentences (06-02).**

```diff
+ The JSON file is UTF-8 without BOM and indented: { "format": "Todo2026 archive export", "formatVersion": 1, "exportedAt": ISO 8601 with offset, "from": "yyyy-MM-dd", "to": "yyyy-MM-dd", "itemCount": n, "items": [ ... ] }. Each item has the camelCase fields title, description, contents { text, html }, tags, priority, deadline, reminder { date, intervalDays } or null, links [ { caption, target } ], createdDate, archivedDate, lastModifiedDate; no id and no status; dates are yyyy-MM-dd. Non-ASCII text is written unescaped.
+ The `html` fragment also uses the block tags `<p>` (one per paragraph), `<br>` (line break) and `<ul>`, `<ol>`, `<li>` (lists, nested lists inside the parent `<li>`); text and attribute values are HTML-escaped (& < > ").
```

**A4. D-18 refinement, §1.4 (06-02).**

```diff
+ `text` leaves out list markers. Colors in `html` are normalized to #RRGGBB (alpha dropped; a fully transparent color gives no color).
```

**A5. D-28, §1.4, new bullet (06-07).**

```diff
+ - **Changing the store at runtime.** The application changes its store only by reloading: the composition root and the database are disposed, startup runs again on `settings.yaml`, a new root is built and the same main window is rebound to it (position, size and state kept). A reload starts a new, empty session history; notices shown before the reload are dropped, and the reload's own notices appear after it.
```

(The "notices dropped" half depends on decision request DR4.)

**A6. D-30, §1.5 (06-19).**

```diff
- ... it is not byte-identical to what the mail server delivered (transport headers other than the Message-Id are dropped).
+ ... it is not byte-identical to what the mail server delivered (transport headers other than Message-Id, In-Reply-To and References are dropped; of In-Reply-To the first id is kept).
```

**A7. *optional*, D-30, §1.4a Normalization (06-18).**

```diff
- Query and fields are lowercased, stripped of diacritics, and split into word tokens.
+ Query and fields are lowercased, stripped of diacritics, and split into word tokens on every code point that is not a letter or a digit.
```

As built, the edit distance still counts UTF-16 units. SC-10 needs no change: §1.4a already describes the scoring.

### `entity-model.md` 1.7 -> 1.8

**E1. D-30 (Phase 4 IN-02), §2.2 TAG, Name (06-17).**

```diff
- ... At most 100 characters; control characters are not allowed. Keeps the capitalization it was created with.
+ ... At most 100 characters; control characters are not allowed. Invisible (format) characters and unpaired surrogates are not allowed in a new or renamed TAG name; names already stored stay valid. Keeps the capitalization it was created with.
```

The "unpaired surrogates" half is as built (06-17) and was not in the plan item.

### `system-use-cases.md` 1.58 -> 1.59

The order of ARCHIVED ITEMs with equal ArchivedDate and CreatedDate (*Show ARCHIVE PAGE* step 3; also assumption A5 of 06-01) is decision request **DR5**; its diff is applied with this version.

**S1. D-15, *Undo Last Change* (06-06).** *Reopen ITEM* is already in the list of session-history steps; the verb list is not.

```diff
- A step is named for the USER as "<verb> '<Title>'", with the Title shortened to 40 characters; the verbs are Create, Archive, Move, Default order, Schedule and Unschedule.
+ A step is named for the USER as "<verb> '<Title>'", with the Title shortened to 40 characters; the verbs are Create, Archive, Move, Default order, Schedule, Unschedule and Reopen. A Reopen step records the ARCHIVE PAGE as its page.
```

**S2. D-15, *Undo Last Change* 3a (06-06).**

```diff
  * 3a. ... e.g. undoing *Delete TAG* after a TAG with the same name was created again; the history keeps the step.
+ The Undo of a *Reopen ITEM* step also fails, and keeps the step, when a TAG it re-created was renamed, recolored or deleted since; its Redo fails when a TAG with that name exists again.
```

**S3. D-14, *Reopen ITEM* step 6 (06-06).**

```diff
  6. The SYSTEM removes the ITEM from the ARCHIVE PAGE list, without re-ordering the remaining ITEMs.
+ The keyboard focus goes to the Reopen button of the next card, or of the previous card when the reopened card was the last one, or to the filter field when no card is left.
```

**S4. *optional*, *Reopen ITEM* step 4 (06-06).**

```diff
+ A carried TAG name is matched ignoring case; names that differ only in case create one TAG, spelled as first carried; the ITEM keeps its own spelling. A blank name is not re-created.
```

**S5. D-17, *Export ARCHIVE*, Additional Information (06-02).**

```diff
+ * A Contents that the allowlist refuses is exported as its plain text (no formatting, no links, no list structure) in both `text` and `html`; a stored Contents that is not well-formed XML is exported as the stored string. JSON may escape supplementary-plane characters (e.g. emoji); other non-ASCII text is written literally.
```

**S6. D-19, *Export ARCHIVE*, DOCX bullet (06-04).**

```diff
- * **DOCX**: one document with a section per ITEM, with the Title as heading, then the metadata (Tags, Priority, Deadline, Reminder, Links, CreatedDate, ArchivedDate), then Description and Contents. Contents preserves bold, italic, underline, text color, text background color and embedded links. DOCX is a document for reading, not a structured data format.
+ * **DOCX**: one document starting with the title "Todo2026 archive" and the exported date range; then a section per ITEM (ArchivedDate, most recent first): the Title as heading; one line per set field in a muted style: Tags, Priority, Deadline, Reminder (with its recurrence wording), Created, Archived; then "Links" with one line per LINK (caption, then target); then Description and Contents. Unset fields are omitted (Priority always has a value). Dates use the USER's short date format. Contents preserves bold, italic, underline, text color, text background color and embedded links; lists become indented paragraphs with a "•" or "n." prefix. Only http, https and mailto targets are clickable; local, network and managed paths are plain text (a managed path as its full path under the Data Path), never file: links. No page breaks. DOCX is a document for reading, not a structured data format.
```

**S7. D-16, *Export ARCHIVE*, Additional Information (06-04).**

```diff
- * The library used to generate DOCX files is selected during implementation (see `architectural-decisions.md` §1.2).
+ * The library used to generate DOCX files is named in `architectural-decisions.md` §1.2.
```

**S8. D-21, *Export ARCHIVE* 3b (06-13).**

```diff
  * 3b. ... On Cancel, or if the USER declines or dismisses it, the SYSTEM returns to the export dialog without changing anything.
+ The dates, the format and the option stay as the USER left them. The confirmation comes before the Save As dialog. The managed files are listed in the order of the exported ITEMs (as in the file) and of their LINKs, each file once; a file that a LINK or an embedded link of an ITEM outside the export still references is neither listed nor deleted (the store-wide rule of *Delete or Archive ITEM*).
```

**S9. D-22, *Export ARCHIVE* 6a (06-11, 06-12).**

```diff
  * 6a. Writing the file fails (no permission, disk full, file locked): the SYSTEM shows an error; nothing is deleted and all ITEMs are unchanged.
+ The file is written to a temporary file in the target folder that replaces the target only when complete, so a failure leaves no partial file and an existing file unchanged.
```

**S10. *optional* (informational), D-22, *Export ARCHIVE* 6b (06-13).**

```diff
+ The ITEMs deleted are exactly the ITEMs written to the file. They are deleted together in one step, or none is (for example when one was reopened meanwhile; the SYSTEM then reports the failure and the file stays). The deletion empties the session history, as *Delete or Archive ITEM* (Delete) does.
```

**S11. D-22, *Export ARCHIVE*, Additional Information (06-12).**

```diff
- * The last folder used for an export is remembered for the session only, not persisted.
+ * The Save As dialog opens in the folder of the last successful export of the session (a failed export does not change it), otherwise in the USER's Documents folder. The folder is remembered for the session only, not persisted; it is forgotten when the application restarts or the Data Path changes.
```

**S12. D-25, *Change Data Path* 2a (06-07).**

```diff
  * 2a. The new path is not a valid folder path, cannot be created, or is not writable: the SYSTEM displays an error notification; the Data Path and the data are unchanged.
+ Device and namespace paths (\\.\, \\?\, \??\ and their forward-slash forms) are not valid folder paths. A missing target folder is created by the validation and must be writable (a probe file is written and deleted); a folder created this way is removed again, while still empty, when the change does not happen.
```

**S13. D-25, *Change Data Path* 2b (06-10).**

```diff
  * 2b. The new path is the current Data Path, or is inside it: the SYSTEM displays an error notification; nothing is changed.
+ Paths are compared in full, ignoring letter case and trailing separators; 2b applies also when the current Data Path is unavailable (3b).
```

**S14. D-25, *Change Data Path* 2c (06-10).**

```diff
- * 2c. The new folder already contains data of the application and the current Data Path is available: ...
+ * 2c. The new folder already contains data of the application (a `Todo2026.db`, its `Todo2026-log.db` or a `Files` folder; other files do not count and are never touched) and the current Data Path is available: ...
```

**S15. D-26, *Change Data Path* 3a (06-14).**

```diff
- * 3a. The current Data Path contains no data: the SYSTEM skips the confirmation and the move, and goes to step 6.
+ * 3a. The current Data Path contains no data (no ITEM of any Status, no TAG, and no file under the folder of the files the application manages; empty folders do not count): the SYSTEM skips the confirmation and the move, and goes to step 6, which stores the new Data Path, starts an empty data store in the new folder and removes the empty data store from the old location (silently, as far as possible).
```

**S16. D-27, *Change Data Path* 4a and 5a (06-10, 06-14).** 4a already says that the field shows the current path again.

```diff
  * 4a. ... moves nothing, and keeps the current Data Path; the field shows the current path again.
+ A folder that step 2 created for the new path is removed again while it is empty.
  * 5a. The move fails (e.g. disk full, file locked): ... keeps the current Data Path and the data in the old location unchanged.
+ The failure may occur while copying, while verifying the copy, or while storing the new Data Path; the new Data Path is written to `settings.yaml` only after the copy is verified. A copied file that cannot be removed from the new location (e.g. in use by another program) is named in the notification.
```

**S17. D-27, *Change Data Path*, new 6a (06-14).**

```diff
+ * 6a. Some of the old data cannot be removed (e.g. a file is in use): the move is not undone; the SYSTEM uses the new Data Path and displays a notification listing the full path of each file left in the old folder.
```

**S18. D-27, *Change Data Path*, Additional Information (06-14).**

```diff
- * Deleting the old data, or preparing an empty folder, is done by the USER directly on the file system; the application offers no such option.
+ * Apart from the removal of its own data in step 6 and 3a, deleting data or preparing an empty folder is done by the USER directly on the file system; the application offers no such option.
```

**S19. D-12, *Close ITEM PAGE* 2a (06-03).**

```diff
  * 2a. The page is in read-only mode: no change is possible, so the check is skipped and the flow continues at step 3.
+ Nothing is written; the ARCHIVE PAGE is shown fresh (empty filter, sort choice Archive date). Closing the application from such a page closes it at once.
```

**S20. D-30 (Phase 5 IN-04), *Open LINK* 3a (06-19).**

```diff
- * 3a. The Target is a file, or a mailto address, and no application is associated with its file extension (or with mailto) on the operating system, or the file has no extension: the SYSTEM displays an error notification and aborts the operation. The SYSTEM checks the association before launching any file or non-web address; it never relies on the launch to report a missing application. Folders, http and https addresses are launched without this check.
+ * 3a. The Target is a file other than a shortcut, or a mailto address, and no application is associated with its file extension (or with mailto) on the operating system, or the file has no extension: the SYSTEM displays an error notification and aborts the operation. The SYSTEM checks the association before launching any such file or non-web address, and before the confirmation of 3d; it never relies on the launch to report a missing application. A shortcut (`.lnk`) is handed to the operating system, which resolves it; no association is queried for it. Folders, http and https addresses are launched without this check.
```

(See DR2.)

**S21. D-30 (Phase 5 IN-01), *Open LINK*, Additional Information (06-19).**

```diff
+ * A managed Target is launched and deleted at the real location that was checked, not through its text path.
```

**S22. *optional*, D-30, *Open LINK*, Additional Information (06-19).**

```diff
+ * The type rules (code-running, shortcut, association) apply to the final path of a managed Target.
```

**S23. *optional*, *Filter ARCHIVE* 2a and 4b (06-08).**

```diff
- * 2a. The filter field is empty or contains only whitespace: <Action:Archive.Filter> behaves like <Action:Archive.Filter:Clear> for the list (see 5a); the field is unchanged.
+ * 2a. The filter field is empty or contains only whitespace: <Action:Archive.Filter> behaves like <Action:Archive.Filter:Clear> for the list and the sort choice (see 5a); the field is unchanged.
  * 4b. ... The choice Relevance is disabled when no free text is entered; in that case the sort choice is Archive date.
+ Free text means text with at least one letter or digit.
```

**S24. D-30, *Create new TAG* 3b and *Edit TAG* 3b (added by this compilation, for consistency with E1; as built in 06-17).**

```diff
- ... contains spaces or control characters, ...
+ ... contains spaces, control characters or invisible (format) characters, ...
```

### `ui-ux-specs.md` 1.23 -> 1.24

**U1. C-1, §1.2: no change.** The USER kept the neutral badge `Color.Pastel.Lavender`.

**U2. D-08 (C-2, resolved by the USER), §1.10 Tab-stop rule (06-09).**

```diff
- Only interactive controls (buttons, menu entries, inputs) are Tab stops; pages, cards, lists and hosts never are.
+ Only interactive controls (buttons, menu entries, inputs) are Tab stops; pages, lists and hosts never are. A card is a Tab stop when it is the keyboard path to its open action (the BACKLOG and ARCHIVE cards): it comes before its own buttons, shows the same ring on the card's own bounds, and `Enter` on the focused card opens its ITEM; `Enter` on a button inside the card is that button's action only.
```

**U3. D-08, §1.10, executor choice that needs the USER's yes (06-09).**

```diff
+ `Enter` with a modifier (Ctrl, Shift, Alt) on a focused card does nothing.
```

**U4. D-29, §1.10, new bullet (06-22).**

```diff
+ - Every item of a list (TAG badge, LINK row, card, TAG in the SETTINGS list) is exposed to assistive technology with its own name (TAG name, LINK caption, ITEM Title); a list announces new items at once.
```

**U5. D-30, §1.10 LINK drag bullet (06-20).**

```diff
+ When the drag starts while a text field has the focus, the focus moves to the LINK's caption, so Undo after the drop undoes the move.
```

**U6. D-10, D-11, §1.11, new bullet (06-03, 06-05).**

```diff
+ - **ITEM PAGE (read-only).** The top bar shows, after the properties, a pill with the `lock-closed` icon and "Read only · archived <short date>" in secondary text on `Color.Pastel.Lavender` ("Read only" when the record has no ArchivedDate). The modifying controls stay in place, disabled (muted, not Tab stops): Priority, Deadline and Reminder, with the Deadline "×", the Reminder refresh and its "×"; Undo, Redo and Save; the tag entry and every badge "×"; the whole Contents toolbar; the Links grip, pencil, "×", "Add link" and "New document". They keep showing their values. The badges cannot be dragged. Title and Description are read-only text that can be focused, selected and copied, in the normal text color. The Contents editor is read-only: a plain click on an embedded link opens it, and `Ctrl+K` and the formatting shortcuts do nothing. Up and Down move between Title, Description and Contents, skipping the disabled tag entry.
```

and, in §2.4 Rules (06-05):

```diff
+ - A field that cannot take the focus (the disabled tag entry of a page opened for viewing) is skipped; the focus goes on to the next field in the order Title, Description, Tags, Contents.
```

**U7. D-05, §2.5, new "Rules" block under the table (06-01, 06-08).**

```diff
+ Rules:
+ - With no ARCHIVED ITEM the page shows "No archived items." and "ITEMs you archive on the BACKLOG appear here." in place of the list.
+ - The no-match message reads "No matching items." with "Change the filter or clear it to see the whole ARCHIVE."
```

**U8. D-29 / DI-03, §1.11 TAG dialog (fixed in `abf5e54`).**

```diff
- `Esc` cancels and `Enter` confirms from either field and from a color swatch (on the Cancel button `Enter` activates Cancel).
+ `Esc` cancels and `Enter` confirms from either field and from a color swatch; on a swatch `Enter` first chooses the focused color (on the Cancel button `Enter` activates Cancel).
```

**U9. D-30 (Phase 4 IN-02, IN-04), §1.11 TAG dialog hints, §2.4 Rules (06-17).**

```diff
- ... ("Spaces are not allowed.", "A TAG with this name already exists.", "Enter a color as #RRGGBB.") ...
+ ... ("Spaces are not allowed.", "Invisible characters are not allowed.", "A TAG with this name already exists.", "Enter a color as #RRGGBB.") ...
- - A name typed in the tag bar that breaks the TAG name rules (a control character, more than 100 characters) is not added; ...
+ - A name typed in the tag bar that breaks the TAG name rules (a control character, an invisible character, more than 100 characters) is not added; ...
+ - Tab after text that adds no TAG moves the focus like Tab on an empty entry.
```

**U10. D-13, §1.11 Dialogs (06-06).**

```diff
+ Reopen ITEM confirmation: heading "Reopen ITEM?"; text "'<Title>' will go back to the top of the BACKLOG as open." plus, when TAGs must be re-created, " The TAG(s) '<a>', '<b>' will be created again."; buttons Cancel and Reopen (primary, initial focus, `Enter`); `Esc` cancels. Titles longer than 40 characters are cut to 39 plus "…".
```

06-06 words the last sentence as "Names longer than 40 characters are cut to 39 plus "…"".

**U11. D-27, §1.11 Dialogs (06-10).**

```diff
+ Move data confirmation: heading "Move data?"; text "Todo2026 will move all its data from <old> to <new>."; buttons Cancel and Move (primary, initial focus). While the data moves, the busy dialog "Move data" / "Moving data…" has no buttons, `Esc` does nothing and closing the window is refused.
```

**U12. D-20, D-22, §1.11 Dialogs, new bullet (06-11, 06-12, 06-13).**

```diff
+ - **Export dialog** (*Export ARCHIVE*): heading "Export archive". From and To are date fields showing only their value (the USER's short date), side by side as "<From> – <To>", each opening the calendar popup of the Deadline (no Clear: both dates are required); "From" and "To" are their tooltips. The format is two radio buttons, "JSON - all data, structured" (default) and "DOCX - a document to read", one Tab stop, the arrow keys switch. Under the format, the check box "Delete the exported ITEMs from the system after export", off by default (`Space` toggles it). While it is on and the format is DOCX, the warning "A DOCX file is a document for reading: it does not keep the ITEMs' data in structured form, so that data is lost once the ITEMs are deleted. Choose JSON to keep it." shows under it on the `Color.Pastel.Peach` pill. The count line "<n> ITEM(s) in this range" or "No items in this range." (secondary text) is re-counted as a date changes. While From is later than To, "The start date must not be later than the end date." shows under the dates on the peach pill. Buttons Cancel and Export (primary); Export is disabled while the range is empty or invalid and has the initial focus when enabled (otherwise From). Tab order: From, To, format, delete option, Cancel, Export. `Esc` cancels (a first `Esc` only closes an open calendar); `Enter` confirms while Export is enabled (also on the format and the check box), except on a focused button (its own action) and inside an open calendar (`Enter` picks the day).
+   While the file is written, the dialog stays with the confirmed values: "Exporting…" replaces the count line, every input and both buttons are disabled, `Esc` and `Enter` do nothing, and closing the main window is refused. The dialog closes when the write ends, before the completion or failure notice appears.
```

**U13. D-21, §1.11 Dialogs (06-13).**

```diff
+ Export ARCHIVE 3b: without managed files, the confirmation "Delete <n> ITEM(s)?" / "After the export, the <n> exported ITEM(s) will be deleted permanently. This cannot be undone." with Cancel (initial focus) and Delete (neutral). With managed files, the managed-files dialog of Delete ITEM with the heading "Delete <n> ITEM(s)?", the same sentence followed by "They have files the app manages:", one row "<file name> - <LINK Caption>" per file, and the buttons Cancel, "Delete ITEMs and files" (neutral) and "Delete ITEMs only" (primary, rightmost, initial focus); `Esc` is Cancel.
```

**U14. *optional* (informational), §1.7 (06-13).**

```diff
+ - Check box: a rounded-square outline in the icon style, accent check mark and outline when ticked, the shared hover overlay, the accent focus ring and the muted disabled state.
```

**U15. D-24, §1.11 SETTINGS layout and §2.6 Rules (06-07).**

```diff
+ The Data Path row is an editable field (placeholder "Data Path", full current path), then a circular browse button (`folder-open` icon, tooltip "Browse") and the "Change" button (secondary style). While the Data Path is unavailable the same controls are the recovery path, and the banner hint reads "Reconnect the drive or restore the folder and restart Todo2026, or choose another folder above and click Change."
```

**U16. D-29, §1.11 Contents editor bullet (06-21).**

```diff
- ... and link (`EditItem.EditContent:EditLink`); its buttons do not take the keyboard focus.
+ ... and link (`EditItem.EditContent:EditLink`). The bold, italic, underline and link buttons do not take the keyboard focus. The text color and background color buttons are Tab stops before the editor; a click on them keeps the focus in the editor. `Space` or `Enter` on them opens the palette with the current color highlighted; while it is open the arrow keys move the highlight, `Enter` or `Space` applies the color to the selection and returns to the editor, `Esc` closes it without a change (that `Esc` does not close the ITEM PAGE), `Tab` closes it and moves on.
- The color popups are mouse-driven (Phase 6 keyboard audit, UI-07).
```

and, in §2.4 Rules, on the caret rule:

```diff
  - When focus enters Contents by keyboard from another element of the page, the caret goes to its start; ...
+ A Tab from a color button is such an entry; the editor taking the focus back after a color choice keeps the selection.
```

(See DR3.)

**U17. D-23, §1.11 notices (06-11, 06-13).**

```diff
+ An informational notice reports a completed action: a `Color.Pastel.Blue` banner without an icon, dismissed like every notice. Export: "Export complete", "<n> ITEM(s) exported to <full path>.", followed by " They were deleted from Todo2026." after a deleting export.
```

**U18. D-23, D-21, §1.11 Failure notices, export (06-11, 06-12, 06-13).**

```diff
+ - Export failure: "The archive could not be exported", the cause as a plain sentence, "Your data is unchanged." A target file open in another program reads "The file is open in another program. Close it and export again."; a missing folder, a missing permission or a full disk use the plain causes of the data-file errors.
+ - A failed deletion after a written file: "The exported ITEMs could not be deleted", the cause, "The export file was written. Your data is unchanged."
+ - Files left on disk after a deleting export: "A file was left on disk" ("Files were left on disk"), "<file name>: <cause>" for each, then "The ITEMs were deleted."
```

**U19. D-25, D-27, §1.11 Failure notices, Data Path (06-07, 06-10, 06-14).**

```diff
+ - "The Data Path was not changed", the cause, "Your data is unchanged." Causes include "The new folder is the current Data Path.", "The new folder is inside the current Data Path.", "The new folder already contains data of Todo2026."; a failed `settings.yaml` write uses the settings-file cause.
+ - "The data could not be moved", the cause, optionally "Some copied files were left in the new folder: <full paths>", then "Your data is unchanged."
+ - "Some files were left in the old folder": "<full paths, separated by spaces> Your data is in the new folder."
```

**U20. D-30 (Phase 2 WR-06, IN-06), §1.11 Failure notices (06-16).**

```diff
+ - "The page could not be opened", the cause and "Your data is unchanged." (menu selection), or "The ITEM PAGE stays open; close it again to try once more." (Close ITEM PAGE). "The ITEM could not be opened" for a card that cannot be opened.
```

**U21. C-4 / D-03, §2.5 `Archive.ReopenItem` trigger (06-01).**

```diff
- Circular icon button on the card (archive-restore icon). Opens the confirmation dialog.
+ Circular icon button on the card (arrow-uturn-left icon). Opens the confirmation dialog.
```

**U22. D-30, §1.11 Failure notices, Contents and LINKs (06-18, 06-20).**

```diff
+ - "The Contents could not be saved", the cause, "Your data is unchanged."
+ - "The link could not be added", the cause, "Your data is unchanged." for a drop that fails after the dialog.
+ - (candidate) New document cause "The ITEM PAGE was closed before the document was linked."
```

**U23. *optional*, D-19, export look (06-04).**

```diff
+ The exported DOCX uses Calibri 11 pt, A4 with 1 inch margins, metadata in the text-secondary color, hyperlinks in the accent color and underlined.
```

**U24. D-15, §2.1 Confirmation (06-06).**

```diff
+ When the step removes several TAGs, the confirmation names them all: "The TAG(s) '<a>', '<b>' will be removed. Redo can bring them back until your next change." (one TAG: "it").
```

**U25. *optional* (wording only), D-29, §2.1 and §2.2 Label cells (06-23).**

```diff
+ §2.1 Label: "Undo", "Redo"; the tooltip wording ("Tooltip `Undo: <step>`; `Nothing to undo` when disabled", and the Redo one) moves to the Trigger cell.
+ §2.2 Label: "Backlog", "Archive", "Settings".
```

**U26. D-08, D-02, D-01, §2.3 and §2.5 triggers (06-01, 06-08, 06-09, 06-11).**

```diff
- `<Action:Backlog.OpenEditItem>`: Double-click on the card body. Clicks ...
+ `<Action:Backlog.OpenEditItem>`: Double-click on the card body; also `Enter` on the focused card. Clicks ...
- `<Action:Archive.OpenItem>`: Double-click on the card body. Clicks ...
+ `<Action:Archive.OpenItem>`: Double-click on the card body; also `Enter` on the focused card. Clicks ...
- `<Action:Archive.SortBy>`: Sort control in the filtering area, with the choices Archive date and Relevance.
+ `<Action:Archive.SortBy>`: Two-segment toggle (segmented control) in the filtering area: Archive date, Relevance. Tooltip and automation name "Sort by", no field label. One Tab stop (the chosen segment); Left/Right switch the segment; Relevance is disabled while the applied criteria carry no free text.
- `<Action:Archive.Export>`: Button "Export" on the ARCHIVE PAGE, outside the filtering area. Opens the export dialog.
+ `<Action:Archive.Export>`: Button "Export" in the ARCHIVE PAGE header, right of Undo/Redo, outside the filtering area: secondary style, `arrow-up-tray` icon plus the text "Export". Disabled while the ARCHIVE is empty or a dialog is open. Opens the export dialog.
```

The Shortcut cells of the two open rows stay empty: `Enter` is the card's activation key, like `Enter` on a button.

**U27. D-29, §1.11, other keyboard behavior found by the audit: no change.** The dialogs and pages behaved as the spec says (06-23).

### Questions, no change proposed

| Id | Question | Recommendation | Plan |
|----|----------|----------------|------|
| Q1 | C-1: the neutral badge color | No change: the USER kept `ui-ux-specs.md` §1.2 | 06-01 |
| Q2 | SC-10, fuzzy scoring per field | Closed as built; §1.4a already says it | 06-18 |
| Q3 | Residual: the temporary-mail check of a dropped mail file still resolves its final path at the drop | Accepted as recorded | 06-20 |
| Q4 | The Save As dialog may add exported files to Windows "Recent items" (not checked) | Leave the Windows default | 06-24 |

## Decision requests for the USER

**DR1. Keyboard move of cards, TAG badges and LINK rows (UI-07 "where practical", 06-23).** `Backlog.MoveItem`, `EditItem.ReorderTags` and `EditItem.MoveLink` are drag-only.
- A: accept drag-only, no change.
- B: add `Alt+Up` / `Alt+Down` on the focused card, badge or row in a later change (three registry shortcuts, `ui-ux-specs.md` §2.3/§2.4 rows, the same undo step names).
- Recommendation: **B**, as a follow-up after this phase. Nothing is built.

**DR2. Association check before the "Open this file?" question (06-19, built).** For every code-running file except `.lnk`, a missing association is now reported without asking first.
- A: keep as built (diff S20).
- B: ask first, check afterwards (the earlier order: the USER confirms and then may get "No application is associated").
- Recommendation: **A**.

**DR3. Keyboard model of the Contents color palettes (06-21, built).** Only the two color buttons are Tab stops; the focus stays put while a highlight moves; Left/Up go back and Right/Down go on through the swatches (wrapping, "Default"/"None" first); `Enter`/`Space` apply; `Esc` and `Tab` close without a change.
- A: keep as built (diff U16).
- B: another model (for example grid navigation with Up/Down by row, or every toolbar button a Tab stop).
- Recommendation: **A**. Bold, italic, underline and link have `Ctrl+B/I/U/K`.

**DR4. Notices on screen when the application reloads its store (06-07, RESEARCH A4, built).**
- A: they are dropped with the old store; only the reload's own notices show (A5).
- B: carry undismissed notices over to the new window content.
- Recommendation: **A**.

**DR5. ARCHIVE order when ArchivedDate and CreatedDate are equal** (`system-use-cases.md` *Show ARCHIVE PAGE* step 3; 06-01 A5, 06-24). Both dates carry no time. The app then orders by the internal id (a time-ordered GUID), ascending, so the ITEM created first is listed first. The same key orders the filtered ARCHIVE and the export.
- A: record the current behavior, no code change:
  ```diff
  - ITEMs with the same ArchivedDate are ordered by CreatedDate, most recent first.
  + ITEMs with the same ArchivedDate are ordered by CreatedDate, most recent first; ITEMs with both dates equal are listed in the order they were created, oldest first.
  ```
- B: last created first. Needs a code change (`ArchiveOrdering`, both orders), its tests, and the expected order in the smoke scenarios `Archive` and `Export`:
  ```diff
  - ITEMs with the same ArchivedDate are ordered by CreatedDate, most recent first.
  + ITEMs with the same ArchivedDate are ordered by CreatedDate, most recent first; ITEMs with both dates equal are listed with the last created first.
  ```
- Recommendation: **B**, because it keeps "most recent first" true within a day. Version: part of 1.58 -> 1.59.

**DR6. Two UI Automation gaps, both still present.**
- DR6a, DI-02: the ids `Archive.Empty` and `Archive.NoMatch` sit on a `StackPanel`, which has no automation peer. The texts themselves are exposed. A: move each id to the first `TextBlock` of its panel (small change, view tests adjusted). B: leave. Recommendation: **A**. No spec change.
- DR6b: the BACKLOG Status button (`Card.Toggle`, action `Backlog.ToggleStatus`) exposes no ItemStatus; the Status is readable from its Name ("Open. Click to schedule it."). A: add ItemStatus. B: leave. Recommendation: **B**: a screen reader already hears the Status.

**DR7. Optional write-back items.** A7, S4, S10, S22, S23, U14, U23, U25 are refinements; U3 and the candidate line of U22 are wording chosen during execution. Recommendation: accept all.

### Keyboard-audit findings (06-23, 06-25) and where each goes

| Finding | Plan | Disposition |
|---------|------|-------------|
| `Backlog.MoveItem`, `EditItem.ReorderTags`, `EditItem.MoveLink` are drag-only | 06-23 | DR1 |
| `Settings.CreateNewTag`: `Ctrl+N` reaches the page through the window binding of `Backlog.CreateItem` | 06-23 | note, no action (documented in the registry) |
| `EditItem.AddTag:Cancel`: the `Esc` binding exists only while the entry holds text (P4-02) | 06-23 | note, no action (by design) |
| One unreproduced `expected "Set" / actual "open"` line in a mutation-check run of the dialog audit | 06-23 | recorded as a possible rare focus flake, no action |
| DI-03: `Enter` on a focused TAG swatch confirmed the previous color | 06-25 | **fixed** in `abf5e54`; only the spec wording remains (U8) |
| `Backlog.ToggleStatus` exposes no ItemStatus | 06-25 | DR6b |
| `ui-ux-specs.md` §1.11 still says the color popups are mouse-driven | 06-25 | U16 |
| DI-01: a mouse click did not open the color palettes (smoke, not the audit) | 06-24 | **fixed** in `c038542` |
| DI-02: ARCHIVE state ids invisible to UI Automation | 06-24 | DR6a |

## Edge-coverage ledger

46 probe rows. Each maps to the plan and the `must_haves` truth that covers it. "backstop" rows are `verification: backstop`; "flagged" rows are the two the probe could not classify, and the verifier should treat them as assumptions, not as evidence.

| # | Requirement, edge | Plan | Covering truth (short) | Kind |
|---|-------------------|------|------------------------|------|
| 1 | ARCH-01 adjacency | 06-01 | equal ArchivedDate and CreatedDate keep a deterministic order, Id last key (see DR5) | explicit |
| 2 | ARCH-01 empty | 06-01 | zero ARCHIVED gives the empty state, one gives one card; OPEN and SCHEDULED never appear | explicit |
| 3 | ARCH-01 encoding | 06-01 | Title and Description shown as stored; date equality is DateOnly equality | backstop |
| 4 | ARCH-01 ordering | 06-01 | CreatedDate desc, then Id; stable across refreshes | explicit |
| 5 | ARCH-08 adjacency | 06-01 | a carried name differing only in case takes the TAG color | explicit |
| 6 | ARCH-08 empty | 06-01 | no TAG shows no badge, no neutral badge | explicit |
| 7 | ARCH-08 encoding | 06-01 | matching by `Tag.KeyOf`; the badge shows the carried name | explicit |
| 8 | ARCH-08 ordering | 06-01 | badges in the ITEM's stored order | explicit |
| 9 | ARCH-06 adjacency | 06-02 | adjacent equal runs may merge; different formats stay well-nested | explicit |
| 10 | ARCH-06 empty | 06-02 | empty Contents, unset fields and zero ITEMs give "", [], null, 0 | explicit |
| 11 | ARCH-06 encoding | 06-02 | HTML escaping; relaxed JSON encoder | explicit |
| 12 | ARCH-06 ordering | 06-02 | items, tags, links, blocks and runs in order | explicit |
| 13 | ARCH-02 adjacency | 06-03 | a double-click opens exactly that ITEM | explicit |
| 14 | ARCH-02 empty | 06-03 | an ITEM with empty fields opens; the pill shows the date | explicit |
| 15 | ARCH-02 ordering | 06-03 | Close returns a fresh ARCHIVE | explicit |
| 16 | ARCH-03 adjacency | 06-06 | an existing TAG ignoring case is not re-created; two case variants create one | explicit |
| 17 | ARCH-03 empty | 06-06 | no TAG: no TAG sentence, no question; the last card leaves the empty state | explicit |
| 18 | ARCH-03 ordering | 06-06 | reopened ITEM first; others keep their order; distinct colors | explicit |
| 19 | ARCH-04 adjacency | 06-08 | a #token matches a carried name exactly; a prefix matches nothing | explicit |
| 20 | ARCH-04 empty | 06-08 | blank is Clear; punctuation only is no free text; empty ARCHIVE message wins | explicit |
| 21 | ARCH-04 encoding | 06-08 | case and diacritic insensitive; TAG tokens by `Tag.KeyOf` | explicit |
| 22 | ARCH-04 ordering | 06-08 | ties by score, then ArchivedDate, CreatedDate, Id | explicit |
| 23 | UI-07 adjacency | 06-09 | Enter on a card button is the button's action only | explicit |
| 24 | UI-07 empty | 06-09 | no card, no card Tab stop | explicit |
| 25 | UI-07 ordering | 06-09 | card, its buttons, next card | explicit |
| 26 | SETT-02 adjacency | 06-10 | case or trailing separator is the same folder; the parent is accepted | explicit |
| 27 | SETT-02 ordering | 06-10 | orders and every field equal after the move | explicit |
| 28 | SETT-02 concurrency | 06-10 | a process that ends mid-copy leaves settings and old data intact | backstop |
| 29 | SETT-02 empty | 06-14 | no data takes 3a; a missing or empty Files folder is not created | explicit |
| 30 | ARCH-05 adjacency | 06-11 | From = To is a one-day range, bounds inclusive | explicit |
| 31 | ARCH-05 empty | 06-11 | an empty range disables Export; one ITEM gives From = To | explicit |
| 32 | ARCH-05 encoding | 06-11 | ISO dates in the file name; short date in the fields | explicit |
| 33 | ARCH-05 ordering | 06-11 | the file follows `ArchiveOrdering`, whatever the page shows | explicit |
| 34 | ARCH-05 idempotency | 06-12 | exporting twice to one file leaves the same ITEMs | explicit |
| 35 | ARCH-05 concurrency | 06-12 | a process that ends mid-write keeps the target; at most one .tmp | backstop |
| 36 | ARCH-07 adjacency | 06-13 | a file referenced outside the export is kept; shared files listed once | explicit |
| 37 | ARCH-07 empty | 06-13 | no file left gives the two-choice dialog; a folder target is never deleted | explicit |
| 38 | ARCH-07 ordering | 06-13 | file rows follow export and LINK order | explicit |
| 39 | ARCH-07 idempotency | 06-13 | the same range is empty afterwards | explicit |
| 40 | ARCH-07 concurrency | 06-13 | one transaction or none; files after the commit | explicit |
| 41 | UI-06 adjacency | 06-23 | ids sharing a prefix are distinct | explicit |
| 42 | UI-06 empty | 06-23 | empty cell is an empty shortcut list; vacuity guards | explicit |
| 43 | UI-06 encoding | 06-23 | ordinal, case-sensitive comparison | explicit |
| 44 | UI-06 ordering | 06-23 | shortcuts compare as sets; a duplicate row fails | explicit |
| 45 | SETT-04 (unclassified) | 06-07 | assumed covered by the 3b, 7a and "old location untouched" truths | flagged |
| 46 | SETT-03 (unclassified) | 06-10 | assumed covered by the 2a (06-07) and 2b, 2c truths | flagged |

**Count check:** 46 = 41 explicit + 3 backstop + 2 flagged (backstop rows 3, 28, 35; flagged rows 45, 46).

## D-30 disposition

| Item | What | Plan | Disposition |
|------|------|------|-------------|
| First window oversized with the pointer on the secondary monitor | fitted once to the work area | 06-15 | fixed (human check 17 open) |
| WPF tests depending on the OS foreground | one foreground helper | 06-15 | fixed |
| Phase 2 WR-06 | a failing page factory on menu selection | 06-16 | fixed |
| Phase 2 IN-06 | failing card open and Close ITEM PAGE | 06-16 | fixed |
| Phase 2 IN-07 | a throwing history subscriber | 06-16 | fixed |
| Phase 4 WR-03 | BACKLOG Clear hid an applied filter | 06-18 | fixed |
| Phase 4 WR-04 | Contents serialization failure | 06-18 | fixed |
| Phase 4 IN-01 | new TAG badge color on a failed re-read | 06-17 | fixed |
| Phase 4 IN-02 | invisible format characters in TAG names | 06-17 | fixed (E1, S24, U9) |
| Phase 4 IN-03 | Contents allowlist on Save | Phase 5 (D-15) | already fixed, nothing to do |
| Phase 4 IN-04 | Tab trapped in the tag entry | 06-17 | fixed (U9) |
| Phase 4 IN-05 | fuzzy search outside the BMP | 06-18 | fixed |
| SC-10 | fuzzy scoring per field | 06-18 | closed as built |
| Phase 5 IN-01 | launch and delete on the verified final path | 06-19 | fixed (S21) |
| Phase 5 IN-02 | trailing bytes of a memory-block email | 06-20 | fixed |
| Phase 5 IN-03 | disk access during a drop | 06-20 | fixed |
| Phase 5 IN-04 | `.lnk` asked and then failed | 06-19 | fixed (S20) |
| Phase 5 IN-06 | email copies tracked twice | 06-20 | fixed |
| Phase 5 IN-07 | closed-page guard of the email copy | 06-20 | kept as a documented guard |
| Phase 5 IN-08 | unobserved drop task | 06-20 | fixed (U22) |
| `In-Reply-To` / `References` in the `.eml` | copied from the `.msg` | 06-19 | fixed (A6) |
| Focus on a LINK grip drag | leaves the text field | 06-20 | fixed (U5) |

No D-30 item is dropped. Not D-30 items, unchanged: Phase 2 IN-02 and IN-05 (deferred by the USER on 2026-11-15), Phase 2 IN-04 (open, the real drag is covered by the smoke), 05-SECURITY R-4 (as recorded in 05-REVIEW-DISPOSITION.md).

## End-of-phase human checks

Every `<human-check>` of plans 06-01 to 06-25 (plans not listed have none). Use the Debug build (`.\run`) unless stated. For anything that moves data or deletes, use a sandbox `APPDATA`, not your own data.

1. (06-01) `Ctrl+2`: archived ITEMs show as calm neutral cards with "Archived <date>", most recent first; an empty ARCHIVE shows the two-line message.
2. (06-03) Double-click an archived ITEM: the lock pill reads "Read only · archived <date>", Save/Undo/Redo are greyed, the Title can be selected and copied but not changed, `Esc` returns at once.
3. (06-04, 06-24; Manual-Only "DOCX in Word") Open an exported DOCX in Word: no "unreadable content" prompt; one Heading 1 per ITEM; bold, colors and highlights kept; web links clickable; local paths plain text.
4. (06-05) On a viewed ITEM, type in every field and click every top-bar control: nothing changes; an embedded web link opens with a plain click; Up/Down move between Title, Description and Contents.
5. (06-06) Reopen an archived ITEM whose TAG was deleted: the dialog names the TAG, the ITEM is first on the BACKLOG with the TAG back; `Ctrl+Z` on the ARCHIVE asks before removing the TAG and puts the ITEM back.
6. (06-07) With `settings.yaml` pointing at a missing folder (sandbox APPDATA), start the app, type a new folder, press `Enter`: the window stays where it was, SETTINGS stays active, Backlog and Archive become usable.
7. (06-08) On the ARCHIVE type "#" and pick a suggestion, type a word, `Enter`, switch to Relevance with the arrow keys, open a card and close it: filter and sort are reset.
8. (06-09) Keyboard only: Tab to a BACKLOG card and `Enter`; `Ctrl+2`, Tab to an archive card and `Enter`; the focus ring is visible and nothing jumps.
9. (06-10) Sandbox APPDATA: type a new folder in the Data Path field, `Enter`, "Move data?", Move: "Moving data…" shows, the window stays, SETTINGS stays active, the BACKLOG still lists the ITEMs; `settings.yaml` names the new folder.
10. (06-11) Open Export: your short date format, the calendar opens from each date, the count follows, Export greyed for an empty range; export once as JSON and once as DOCX and open both.
11. (06-12) Export to a file that is open in Word: "Exporting…" with everything greyed, then the notice that the file is open in another program, the file untouched; export again: Save As opens in the last folder used.
12. (06-13) Tick "Delete the exported ITEMs", pick DOCX and read the warning; JSON; Export: the confirmation names the count with Cancel focused; with an ITEM that has a note the files dialog lists it; after "Delete ITEMs only" the cards are gone and the note stays on disk.
13. (06-19) A LINK to a desktop shortcut (`.lnk`): "Open this file?" with Cancel focused; Open starts the program.
14. (06-20) Type in the Description, drag a LINK by its grip, `Ctrl+Z`: the LINK goes back (typed text stays); `Ctrl+Z` again undoes the typing.
15. (06-21) Select a word in the Contents, Shift+Tab twice, `Space`: the palette opens with a ring on the current color; arrows, `Enter`: the word is colored and you type in the editor again; `Esc` on an open palette only closes it. Check the ring looks right on a round swatch and on the "Default"/"None" pill; also click each color button with the mouse (DI-01).
16. (06-VALIDATION, Manual-Only "full keyboard audit with real input") covered by the hands-off `-Scenario All` run of Task 3.
17. (06-15) With the pointer on the secondary 4K monitor, start the published `Todo2026.exe`: the window opens fully inside one monitor at a normal size; drag it to the other monitor and back: its size follows the DPI and the app does not move it again.
18. (06-14; Manual-Only "move across drives"; OPTIONAL) Move the Data Path to a USB stick and back (sandbox APPDATA): both moves end on SETTINGS with all ITEMs.
19. (06-22; OPTIONAL) With Narrator on, move through the tag bar, the Links list and the cards: each item is read by its name.

## Decisions needing spec write-back

None new from this plan: the phase list is "Phase spec write-back list" above.

## Deviations from Plan

The plan changed no code, script or spec (the spec write-back came after it, on the USER's approval). Differences from the plan text:

1. **Task 1 has no commit of its own.** It only runs the three commands, and no script defect appeared.
2. **Spec write-back items added by this compilation:** S24 (invisible characters in *Create new TAG* and *Edit TAG*, for consistency with E1), the first sentence of A2, and the "unpaired surrogates" half of E1. Each is marked in place.
3. **Spec write-back items updated for later fixes:** DI-01 (`c038542`) and DI-03 (`abf5e54`) are not decision requests; U8 records that `Enter` on a swatch first chooses the focused color.
4. **Smoke output shape:** `-Scenario All` also prints `Scenarios run:` and `SMOKE PASSED` after each scenario. Only the last `Scenarios run:` line, with the 23 names, is the result of the whole run.
5. **Two-step status:** the SUMMARY was first written with status `halted`, before the checkpoint of Task 3, and set to `complete` after the USER's run was reported.
6. **Task 3 evidence:** the USER reported the three final lines only. The plan asked for the pasted `Scenarios run:` line too; it was not pasted.

## Known Stubs

None.

## Threat Flags

None. T-06-58: the scenarios use `Assert-Foreground` before input and run in sandboxes. T-06-SC: no package added.

## User Setup Required

None.

## Next Phase Readiness

Task 3 is done, DR1-DR7 are recorded and the specs are updated (see "Spec write-back outcome"). Still open: the end-of-phase human checks below; DI-02 (deferred-items.md); the keyboard move of DR1 B as a possible follow-up. Next: the phase gates (code review, regression, verification).

## Self-Check: PASSED

- This file holds the five required headings, the four spec files with their bumps and the ledger count line; the ledger has 41 explicit, 3 backstop and 2 flagged rows.
- `scripts/smoke-phase1.ps1` defines 23 scenarios; `git diff --name-only HEAD -- .specs` printed nothing.
- Base `97e128c` is HEAD at the time of writing; no task commit was expected before this SUMMARY's own commit.
- These points were checked before Task 3 and before the spec write-back; the self-check does not cover either of them.
