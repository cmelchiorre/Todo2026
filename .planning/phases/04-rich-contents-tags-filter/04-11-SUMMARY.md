---
phase: 04-rich-contents-tags-filter
plan: 11
subsystem: testing
tags: [smoke, ui-automation, powershell, tags, contents, richtextbox, real-input]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: tag bar (04-07), badge x (04-13), suggestion popup (04-14), Contents editor and toolbar (04-01, 04-08), badge drag and Up/Down map (04-09), smoke helpers and 16 scenarios (04-10)
provides:
  - Smoke scenarios Tags and Contents in scripts/smoke-phase1.ps1 (18 scenarios in total)
  - Helpers Get-DocumentText, Get-RangeAttribute, Find-Hyperlink, Get-BadgeBox, Get-BadgePoint, Wait-NameInProcess
  - The phase spec write-back list for the USER's confirmation (below)
affects: [phase 4 verification, spec write-back after the USER confirms]

key-files:
  created: []
  modified:
    - scripts/smoke-phase1.ps1

key-decisions:
  - "A drag of a TAG badge is aimed through the rectangle of the badge's list item (the parent of its name in the UI Automation tree), because the name and the x of an earlier badge keep reporting no rectangle after the badge list was rebuilt (stale child peers)"
  - "The tag-bar Esc order is proven with '#tr' (a list opens) and, for the no-list case, with '#bo' (no TAG starts with it, so the first Esc cancels the entry)"
  - "The runner prints the script line and the call stack of a failure under the FAIL line"

requirements-completed: []
requirements-proven-by-smoke: [ITEM-03, ITEM-04, ITEM-05, ITEM-06, ITEM-23, STORE-04]

actuals:
  tokens: 14000
  tasks: 2
  commits: 2
commits: 2
plan_head_before: f78c570ba3d2e550384cd45f4504321100d9bca0
plan_head_after: 0ce50ce53445b060854e7aba9a9e6710ffa20461
# commits counts the two task commits only (measured before this SUMMARY's own commit); the continuation agent re-measures at completion.

status: complete
completed: 2026-11-23
user_run: "2026-11-23: verify.ps1 VERIFY PASSED (1120 total, 1118 passed, 0 failed, 2 skipped), publish.ps1 PUBLISH PASSED, smoke-phase1.ps1 -Scenario All SMOKE PASSED (18 scenarios)"
---

# Phase 4 Plan 11: Tags and Contents smoke, USER run, phase spec write-back list

**Two real-input smoke scenarios, Tags and Contents, prove the ITEM PAGE half of Phase 4 on the Debug build and the self-contained published exe (tag bar, terminators, suggestions, Esc order, badge x and page Undo, real-mouse badge drag, Up/Down map, Ctrl+B, Ctrl+K link, Ctrl+T, toolbar color, restart, filter by Contents); the full run of eighteen scenarios ends with SMOKE PASSED, on the executor's run and again on the USER's hands-off run (Task 3).**

## Status of the tasks

| Task | Name | Status | Commit |
|------|------|--------|--------|
| 1 | Tracer: scenario Tags | done | `a72fdaa` |
| 2 | Scenario Contents, published runs, spec write-back list | done | `0ce50ce` |
| 3 | USER runs verify, publish and the smoke on the published build, hands off the desktop (checkpoint:human-action, blocking-human) | done 2026-11-23 (USER run, output below) | - (no file changed) |

Task 3 closed the plan on 2026-11-23: the USER's three runs all passed.

## Accomplishments

- `Tags` (one ITEM "Plan trip"): Ctrl+T, Down, Down reaches `ItemPage.TagEntry` (ITEM-23); `#travel` + Space adds a badge whose ItemStatus is `#RRGGBB`; `visa` + Tab adds the second and the entry keeps the focus; `#TRAVEL` + Enter adds nothing; `#tr` lists `travel`, Down + Enter completes it with no duplicate and an empty entry; Esc order (`#bo`: no list, the first Esc cancels the entry; `#tr`: the first Esc closes the list and keeps `#tr`, the second cancels), the page stays open and `UnsavedDialog.Heading` never appears (ITEM-03); the badge x of `visa` removes it and a page Ctrl+Z from `ItemPage.Close` brings it back, tooltip "Undo: Remove tag 'visa'" (ITEM-04); a real-mouse drag puts `visa` before `travel` with the tooltip "Undo: Move tag 'visa'"; an Esc pressed in the middle of a second real drag changes nothing, keeps the page open and adds no step (ITEM-05); Up from the entry returns to the Description; after Ctrl+S and Esc the card shows `visa, travel` and the SETTINGS PAGE lists `travel, visa`.
- `Contents` (one ITEM "Write notes"): Ctrl+T and three Downs reach `ItemPage.Contents`; Up on the second line stays in the editor, Up on the first leaves for the tag entry, Down enters again; Ctrl+Shift+Right then Ctrl+B makes "Hello" weight 700 (read through the TextPattern); Right, Shift+End selects "world", Ctrl+K opens "Link" with the caption `world`, the path `C:\My Docs\a b.docx` is typed in the focused target field, Enter embeds a Hyperlink named `world`; Ctrl+T inside the editor focuses the Title; with "Second line" selected a real click on the text-color button and on the `Indigo` swatch closes the popup and leaves the focus in the editor; Ctrl+S, Esc; the BACKLOG filter `second` finds `Write notes`, `world` finds nothing (`Backlog.NoMatches`, the link caption is not searched, STORE-04); after a restart the reopened ITEM holds both lines, "Hello" is bold (700), "Second" is not, the Hyperlink `world` exists, "Second" has a text color different from "Hello", and Esc closes the page at once with no question.
- Every input still goes through `Send-Keys`, `Send-Text` or the mouse helpers, which call `Assert-Foreground`; no clipboard use; sandbox APPDATA and an exe copy without a Data folder as before. Nothing under `.specs/` was touched (`git diff --name-only HEAD -- .specs` prints nothing).

## Task Commits

1. **Task 1 (tracer): scenario Tags** - `a72fdaa` (test)
2. **Task 2: scenario Contents** - `0ce50ce` (test)

## Smoke runs (exact outputs)

Debug build (`dotnet build Todo2026.slnx -c Debug --nologo`: 0 warnings, 0 errors):

```
PASS Tags
Scenarios run: Tags
SMOKE PASSED
PASS Contents
Scenarios run: Contents
SMOKE PASSED
```

Publish (`scripts/publish.ps1`): `PUBLISH PASSED`.

Published exe (`artifacts/publish/win-x64`), one scenario at a time:

```
PASS Tags
Scenarios run: Tags
SMOKE PASSED
PASS Contents
Scenarios run: Contents
SMOKE PASSED
```

Published exe, `-Scenario All`:

```
PASS Launch
PASS FirstRun
PASS SecondRun
PASS Navigation
PASS Theme
PASS InvalidSettings
PASS Unavailable
PASS CreateItem
PASS ArchiveDelete
PASS Ordering
PASS Reorder
PASS UndoRedo
PASS Persistence
PASS ItemEdit
PASS SettingsTags
PASS Filter
PASS Tags
PASS Contents
Scenarios run: Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence, ItemEdit, SettingsTags, Filter, Tags, Contents
SMOKE PASSED
```

(Exit code 0, no `FAIL` line; each child run also printed its own `Scenarios run:` and `SMOKE PASSED` lines, left out here.) This is the executor's run after the desktop had been observed idle; it is not the authoritative run, which is Task 3.

## USER smoke run (Task 3)

Done by the USER on 2026-11-23, hands off the desktop, pointer on the primary monitor. Output as pasted (Italian .NET locale):

- `scripts/verify.ps1`: build succeeded; `Riepilogo test: totale: 1120; non riuscito: 0; riuscito: 1118; ignorato: 2; durata: 79,7s`; last line `VERIFY PASSED`.
- `scripts/publish.ps1`: Core net10.0 and App net10.0-windows win-x64 built to `artifacts\publish\win-x64\`; last line `PUBLISH PASSED`.
- `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All`: `PASS` for each of Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence, ItemEdit, SettingsTags, Filter, Tags, Contents; the closing line is `Scenarios run: Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence, ItemEdit, SettingsTags, Filter, Tags, Contents` followed by `SMOKE PASSED`. No `FAIL` line.

The authoritative run therefore agrees with the executor's run (18 of 18 scenarios on the published exe) and with the unit-test gate (1118 passed, 0 failed, 2 skipped, no flaky failure on this idle run).

## Deviations from Plan

**1. [Rule 1 - Script defect] `{SPACE}` is not a SendKeys keyword.** The plan writes `{SPACE}`; `SendKeys.SendWait` throws "Parola chiave SPACE non valida". The scenario sends a plain space character instead. The assertion is unchanged. Commit `a72fdaa`.

**2. [Rule 1 - Script defect] `#bo` then Esc, as planned, cannot show "the entry still reads #bo".** On this data no TAG starts with "bo", so no suggestion list opens and, by the Esc order (P4-02), the first Esc already cancels the entry. The scenario proves both cases: `#bo` (no list, the first Esc empties the entry, the page stays) and `#tr` (a list opens, the first Esc closes it and keeps `#tr`, the second empties the entry). No assertion was weakened; one more was added. Commit `a72fdaa`.

**3. [Rule 3 - Blocking] A badge's name and x report no rectangle after the badge list was rebuilt.** After "Remove tag 'visa'" and the page Undo, the UI Automation Text and Button children of the `travel` badge answered `IsOffscreen = True` and an empty rectangle for good (the raw-view tree showed the list item itself with the right rectangle, 125,594,151,64, and the `visa` children with the right ones). The same class of stale peer as in the 04-10 SUMMARY. The drag is aimed through the rectangle of the badge's list item (`Get-BadgeBox`, `Get-BadgePoint`): 30 percent across the item is on the TAG name and before the x, 15 percent across is left of its midpoint. `Invoke-MouseDrag` got an optional `-FromPoint`. Commit `a72fdaa`.

**4. [Plan wording] Swatch id.** The plan names the swatches `ContentsPalette.Swatch`; the app's ids are `ItemPage.Contents.Color.<Name>` (`ContentsPalette.cs`). The scenario clicks the first non-default text color, `ItemPage.Contents.Color.Indigo`. Commit `0ce50ce`.

**5. [Addition] Failure diagnostics.** The runner prints `  at script line N: <line>` and the first four stack frames under a `FAIL` line, so a failure names the scenario step. The `FAIL <name>: ...` line itself is unchanged. Commit `a72fdaa`.

**Total deviations:** 5 (3 script defects or blocking tooling issues, 1 wording, 1 addition). **Impact:** none on the plan's assertions; no assertion weakened.

## Foreground-guard failures (environment, not the app)

While the executor developed the scenarios the USER was using the desktop (a browser, a Save As dialog). Several early runs, including the known-good `Filter` scenario, were refused by the guards: "the Todo2026 window is not in the foreground", "the Todo2026 window opened outside the primary monitor (window 4480,-568,9600,2632; primary 0,0,2560,1600)" and once "keyboard focus is on 'RootWebArea' ... 'Books'". The guards did their job: no input went to another window in a way the script could detect (the last case is a focus change right after a Ctrl+T had been sent to the Todo2026 window while it was the foreground window). Every run listed above was made after the desktop had been observed idle for 15 seconds (cursor and foreground window unchanged), with the pointer on the primary monitor. This is exactly why Task 3 is the USER's.

## App findings and observations (no app code changed)

1. **The list item of a TAG badge is announced as `TagBadgeViewModel { Name = travel, Color = #F7C6D4, AutomationStatus = ..., RemoveAutomationName = ... }`.** The `ItemsControl` item container (DataItem) takes its Name from the view model's `ToString()`. A screen reader reads that record. Candidate fix for Phase 6 hardening (UI-07): set `AutomationProperties.Name` on the item container (the TAG name) or give the view model `ToString() => Name`. Same on the SETTINGS and card badge lists if they share the pattern.
2. **Stale child peers after a list rebuild (second observation of the 04-10 finding).** After a draft restore the Text and the x of the first badge keep `IsOffscreen = True` and an empty rectangle; a tool that finds elements by id and clicks their rectangle (UI test frameworks) would miss them. Not a keyboard or visible defect. Same Phase 6 item.
3. **Enter on a color swatch in the TAG dialog does nothing (open question from 04-10).** Recommendation, an expert UI decision for the USER to confirm: the confirmation (Create / Save) is the dialog's default action, so Enter confirms from the name field, the color field and the swatches (a chosen swatch keeps the focus and the arrow keys still move between swatches); Enter on the Cancel button activates Cancel as usual. The alternative, returning the focus to the name field after a choice, was rejected: it takes the arrow-key navigation away from the swatches. Spec text proposed under `ui-ux-specs.md` section 1.11 Dialogs: "In the TAG dialog Enter confirms from any field and from a color swatch; on the Cancel button Enter activates Cancel."
4. **Esc in the tag bar with no suggestion list cancels the entry at once** (proven by `Tags`); with a list it takes two presses. It is the P4-02 order, listed below.

## Known Stubs

None.

## Threat Flags

None. T-4-27 (every input through `Assert-Foreground`, refused covered points, the release of a held button the only unguarded input, no clipboard), T-4-28 (fresh %TEMP% sandbox with its own APPDATA and an exe copy without its Data folder) and T-4-SC (no package added) hold: the new helpers only read UI Automation and call the existing input helpers.

---

## Phase spec write-back list

For the USER's confirmation. Nothing under `.specs/` was edited (CLAUDE.md: a decision made during implementation is recorded in the spec only after the USER confirms; a `frozen` document is never changed; all five documents are `consolidated`). After confirmation the orchestrator applies the items per file in one pass and bumps the version of each touched document. Each item: id, section, proposed text, plan that implemented it. Spec versions read: architectural-decisions 1.13, entity-model 1.4, system-use-cases 1.55, ui-ux-specs 1.20 (requirements.md 1.2 is not touched).

### `architectural-decisions.md` 1.13 -> 1.14

| # | Id | Section | Proposed text | Plan |
|---|----|---------|---------------|------|
| A1 | SW-1 (D-OPEN-1) | 1.4 ITEM Contents format | Replace "... derived from it by walking the FlowDocument and skipping `Hyperlink` inlines" with "... derived from it by walking the stored XAML (an XML document) and skipping `Hyperlink` elements, without parsing a FlowDocument". Add: "Stored Contents are checked against an allowlist of FlowDocument elements before they are parsed." | 04-12 |
| A2 | 04-08 (new) | 1.4 Contents storage | The stored-Contents allowlist also admits the `TextDecorations` property element of an inline (`<Run.TextDecorations><TextDecoration Location="Underline"/>...`), because that is how the editor's underline is serialized; every other property element stays refused. | 04-08 |
| A3 | 04-02 (optional note) | 1.4a fuzzy search | Note the chosen constants: token threshold 0.70, field weights 1.00 / 0.85 / 0.70, edit-distance table 0 / 1 / 2 (the spec fixes only ordering and intent). Optional. | 04-02 |

Reading note, no change: 1.4 says Contents are "the XAML serialization of the FlowDocument"; plan 04-01 follows it exactly (`XamlWriter.Save`).

### `entity-model.md` 1.4 -> 1.5

| # | Id | Section | Proposed text | Plan |
|---|----|---------|---------------|------|
| E1 | P4-15 | 2.2 TAG, Name rule | Add: "At most 100 characters. Control characters are not allowed." | 04-03 |
| E2 | SW-2 (D-OPEN-2) | 2.2 TAG, Color | "Chosen from the TAG palette (or entered as #RRGGBB)." | 04-04 |

### `system-use-cases.md` 1.55 -> 1.56

| # | Id | Use case, section | Proposed text | Plan |
|---|----|-------------------|---------------|------|
| S1 | P4-03 (SC-8) | *Filter BACKLOG*, step 3 | Each TAG token is a `#` at the start of the text or after whitespace, followed by at least one non-whitespace character. A `#` inside a word (e.g. `C#`) or alone is free text. | 04-02 |
| S2 | 04-02 (optional) | *Filter BACKLOG*, Additional Information | Free text with no letter or digit (`#` alone, `?!`) leaves the list unfiltered (it follows from "a lone `#` is free text" and "an empty query shows everything"). Optional; the alternative is "no match". | 04-02 |
| S3 | 04-14 | *Filter BACKLOG*, 1a | Choosing a suggestion (Enter on the highlight, or a click) replaces the `#` token by `#Name` followed by one space and places the caret after it; the filter is not applied until the next Enter. | 04-14 |
| S4 | 04-06 | *Filter BACKLOG*, Additional Information | If the BACKLOG cannot be read when the filter is applied, a notice is shown and the previous list and the previous filter stay. | 04-06 |
| S5 | SW-3 session part (D-OPEN-5, P4-10) | *Undo Last Change*, Additional Information, step naming | Verbs also "Create TAG", "Edit TAG", "Delete TAG", each followed by the TAG name (the name after the edit for Edit TAG). | 04-03 |
| S6 | D-OPEN-6 | *Undo Last Change* 3a (and *Redo* 3a) | "This includes a step that can no longer be applied, e.g. undoing *Delete TAG* after a TAG with the same name was created again; the history keeps the step." | 04-03 |
| S7 | P4-15 | *Create new TAG* 3b and *Edit TAG* 3b | Add "or is longer than 100 characters"; control characters are not allowed in a name. | 04-03 |
| S8 | P4-13 | *Show SETTINGS PAGE* | "Badges are ordered alphabetically by TAG name" -> add "ignoring case". | 04-03 |
| S9 | D-OPEN-2 | *Create new TAG* step 2 and *Edit TAG* step 2 | "selects a TAG color from the palette or enters it as #RRGGBB". | 04-05 |
| S10 | P4-06 | *Add TAG to ITEM*, Additional Information | A name typed without `#` is taken as if `#` had been typed. After a terminator the tag bar is empty and keeps the focus; `Tab` on an empty tag bar moves the focus as usual. Whitespace in pasted text ends each name. A name already on the ITEM (3a) also empties the bar. A terminator right after `#` adds nothing and the bar stays as it is. | 04-07 |
| S11 | P4-11 | *Add TAG to ITEM*, Additional Information | Creating a TAG here is not a step of the session history; undoing the add (page history) or discarding the draft leaves the TAG in the global set. | 04-07, 04-13 |
| S12 | 04-13 | *Remove TAG from ITEM*, Additional Information | After a removal by click or key the keyboard focus goes to the tag entry. | 04-13 |
| S13 | D-OPEN-4 | *Edit ITEM Contents*, Additional Information | Text pasted or dropped into the Contents is inserted as plain text; formatting, images and files from other applications are not kept. (The same handler also reduces a drag-move of formatted text inside the editor to plain text.) | 04-12 |
| S14 | 04-12 | *Edit ITEM Contents* (or the ITEM PAGE shared behavior) | If the stored Contents cannot be shown with their formatting, the ITEM PAGE shows their plain text and a notice; the stored Contents are kept unchanged until the USER edits them. (Notice wording as built, not in the specs: title "The Contents could not be shown with their formatting", detail "<reason>. Your data is unchanged.") | 04-12 |

### `ui-ux-specs.md` 1.20 -> 1.21

| # | Id | Section | Proposed text | Plan |
|---|----|---------|---------------|------|
| U1 | SW-2 (D-OPEN-2) | 1.2 Rules, new bullet | TAG colors are chosen from a fixed palette of soft pastels and deep muted tones whose relative luminance is at most 0.10 or at least 0.45, so the badge text rule always yields readable text; a TAG created implicitly gets a random palette color no TAG uses, or a generated light color when all are used. | 04-04 |
| U2 | P4-08 | 1.2, the transitional sentence "Until TAG colors exist ... use `Color.Pastel.Lavender`" | Replace by: "The neutral badge (a TAG name with no TAG) uses `Color.Pastel.Lavender`; no TAG color equals it." | 04-04 |
| U3 | P4-07 (toolbar icons) | 1.6 | Name the icons used: `pencil`, `magnifying-glass`, `link`, `bold`, `italic`, `underline`, `swatch` (text color), `paint-brush` (background color). | 04-04, 04-08 |
| U4 | 04-09 | 1.10 | Dragging a TAG badge uses the card drag feedback (dimmed source, translucent copy, a 2-DIP accent line, here vertical, between badges, following reading order across wrapped rows); the line is hidden while the pointer is outside the tag bar. `Esc` cancels and is consumed; a release outside the tag bar, a dialog that opens, an Undo or a Redo cancel with no change. | 04-09 |
| U5 | P4-09 | 1.11 Dialogs, TAG dialog and delete | The TAG dialog has the heading "New TAG" or "Edit TAG", a name field with the prompt "TAG name", a row of round color swatches (the TAG palette) and a "#RRGGBB" field, and the buttons Cancel and Create (Save when editing); Esc cancels and Enter in a field confirms; while the confirmation is not available a hint under the fields says why ("Spaces are not allowed.", "A TAG with this name already exists.", "Enter a color as #RRGGBB."); in "New TAG", a name that exists shows "A TAG named '<name>' exists: its color will change." Delete TAG asks with the confirmation dialog: heading "Delete TAG?", text "The TAG '<name>' will be removed from <n> ITEM(s) on the BACKLOG. Undo can bring it back until your next change.", buttons Cancel and Delete. | 04-05 |
| U6 | 04-10 / 04-11 recommendation | 1.11 Dialogs, TAG dialog (extends U5) | "In the TAG dialog Enter confirms from any field and from a color swatch; on the Cancel button Enter activates Cancel." (resolves the open question "Enter on a swatch does nothing"; see finding 3; needs the USER's decision and a one-line app change) | 04-10 |
| U7 | P4-09 | 1.11 Dialogs, link dialog | The link dialog has the heading "Link" ("Edit link" for an existing link), the fields "Caption" and "File path or URL", and the buttons Cancel and "Set link"; while either field is empty, or the target is neither a path nor a URL, "Set link" is disabled and a hint says "Enter a caption and a target." or "Enter a file path or a URL."; Esc cancels and Enter in a field confirms. | 04-08 |
| U8 | 04-05 | 1.11 (or 2.6 Rules), SETTINGS layout | The TAG list follows the Data Path: a "TAGs" subtitle with the "New TAG" button on the right, then the badges wrapped in rows; with no TAG it shows "No TAGs yet." and "TAGs you create here or on an ITEM appear here." | 04-05 |
| U9 | SC-13 / Phase 3 C2 | 1.11, the exception sentence about circular buttons | The pencil and x on SETTINGS badges are 28-DIP circular buttons, the exception already accepted for the ITEM PAGE top bar; they keep the standard icon color on their raised disc, not the badge text color. | 04-05 |
| U10 | P4-07 + D-OPEN-3 | 1.11 ITEM PAGE bullet (or 2.4 Rules) | The Contents editor has a toolbar above it with bold, italic, underline, text color, background color and link (`EditItem.EditContent:EditLink`); its buttons do not take the keyboard focus. Text and background colors are chosen from fixed palettes (readable deep tones for text, soft pastels for the background) with a default entry each ("Default", "None") that removes the color. Bold, italic and underline also have the editor's standard shortcuts `Ctrl+B`, `Ctrl+I`, `Ctrl+U`. Note for the Phase 6 keyboard audit (UI-07): the color popups are mouse-driven. | 04-08 |
| U11 | 04-08 | 1.11 (Contents link appearance) | An embedded link is shown as an underlined caption in the accent color. | 04-08 |
| U12 | 04-07 | 1.11 (what the ITEM PAGE column holds) | Besides the fields, the column holds the Title-required message and the tag-bar hint (U17). | 04-07 |
| U13 | P4-01 | 2 Rules, new bullet | A shortcut written "in the field", "in the tag bar" or "in the editor" is bound on that element only, so it never clashes with a page-level key such as `EditItem.Close` (`Esc`). Note: `Settings.CreateNewTag` and `Backlog.CreateItem` share `Ctrl+N` on different pages (no change needed, the surfaces differ). | 04-04, 04-05 |
| U14 | SW-3 (D-OPEN-5), page part | 2.1 page-history step names | Add "Edit contents" (04-01), "Add tag '<name>'" (04-07), "Remove tag '<name>'" (04-13; names longer than 39 characters are shortened to 39 + "..."), "Move tag '<name>'" (04-09), "Set link" and "Edit link" (04-08; a link edit is its own page step, after the pending typing of the Contents visit). | 04-01, 04-07, 04-13, 04-09, 04-08 |
| U15 | SW-3, session part | 2.1 | "A step of a TAG change is named "Create TAG '<name>'", "Edit TAG '<name>'" or "Delete TAG '<name>'"." (pairs with S5) | 04-03 |
| U16 | P4-05 (SC-4) | 2.3, `Backlog.OpenEditItem` row or Rules | A TAG badge on a card has no action: clicking it does nothing and never opens the ITEM PAGE. | 04-06 |
| U17 | P4-09 | 2.3 Rules | The no-match message reads "No matching items." with "Change the filter or clear it to see the whole BACKLOG." | 04-06 |
| U18 | 04-06 | 2.3 | The filter field occupies the left of the toolbar row, with its clear "x" inside the field and the circular search button (magnifying-glass) after it. | 04-06 |
| U19 | 04-06 | 2.3, `Backlog.MoveItem` Rules | While filtered results are shown the grip handles are hidden; the cards keep their layout (the handles are invisible, not removed). | 04-06 |
| U20 | P4-02 (SC-9) | 2.3 Rules (new) and 2.4 Rules | While a TAG suggestion list is open, the first `Esc` closes only the list; otherwise `Esc` in the filter field clears the filter (`Backlog.Filter:Clear`), and `Esc` in the tag bar cancels the entry (`EditItem.AddTag:Cancel`). (Proven by the smoke scenarios Filter and Tags.) | 04-14, 04-07 |
| U21 | Pitfall 11 | 2.3 Rules | `Enter` on a highlighted suggestion completes the TAG token and does not trigger `Backlog.Filter`; Up and Down move the highlight while the list is open. | 04-14 |
| U22 | 04-14 | 2.3 / 2.4 Rules | The suggestion list is a popup under the input that never takes the keyboard focus: typing continues in the input, and the list shows only while the input has the keyboard focus. It opens when the caret is inside a `#` token and lists the TAGs whose names start with the letters typed after the `#` (ignoring case; a lone `#` lists every TAG). A list closed with `Esc` stays closed until the typed letters change. The list has no highlight when it opens; Up and Down move it and stop at the first and last entry. | 04-14 |
| U23 | 04-07 | 2.4 Rules, suggestion list in the tag bar | The same popup rules as 2.3 (U22): it lists every TAG whose name starts with the letters typed after `#`, also ones already on the ITEM; `#` alone lists every TAG; Enter on a highlighted suggestion or a click adds that TAG; Space, Tab and Enter after text add the typed name. | 04-07 |
| U24 | 04-07 | 2.4 Rules, hint (also 1.11, U12) | A name typed in the tag bar that breaks the TAG name rules (a control character, more than 100 characters) is not added; the rule's message is shown under the bar until the entry changes. | 04-07 |
| U25 | P4-04 (SC-5) | 2.4 Rules | Replace "When focus enters Contents, the caret goes to its start." with "When focus enters Contents by keyboard from another element of the page, the caret goes to its start; a click places the caret where clicked, and focus returning from a dialog, or a window that is activated again, keeps the caret where it was." | 04-09 |
| U26 | 04-09 | 2.4 Rules, Up/Down | State that Up in the Title and Down on the last visual line of Contents do nothing, that Up/Down move the suggestion highlight while the tag suggestion list is open, and that Shift/Ctrl+arrows and non-empty selections keep their editor meaning. | 04-09 |
| U27 | 04-09 (assumption A2) | 2.4 `EditItem.EditTitle` | Ctrl+T also applies while the Contents editor has the focus, including inside a list (the editor's own indent shortcut yields to it). | 04-09 |
| U28 | 04-13 | 2.4 `EditItem.RemoveTag` ("Circular x on each TAG badge in the tag bar") | Add: "In the badge's text color (readable on every TAG color); hover tints it; keyboard focus shows the standard ring. After a removal the keyboard focus moves to the tag entry." The tag-bar badge is therefore 28 DIP high (card and SETTINGS badges keep their padding). | 04-13 |

Notes on U-items: the tag bar is badges wrapping above a full-width entry, not one inline row (04-07 observation; reads as written in 1.11, no change proposed). A target index outside the list in `TagList.Move` is clamped to the ends (04-13); relevant to the badge-drag text U4, no separate text proposed.

### Questions, no change proposed

| Id | Question | Plan |
|----|----------|------|
| SC-10 | `architectural-decisions.md` 1.4a scores each field on its own, so a query whose words are split between Title and Description matches neither ("pay groceries" vs Title "Pay rent" + Description "groceries"). Implemented literally; the USER may prefer "words may come from different fields" (a one-function change in `BacklogFilter`). | 04-02 |
| SC-3 | `ui-ux-specs.md` 2.4 `EditItem.OpenLink` says a click on an embedded link opens it, but in an editable RichTextBox a click places the caret (links follow only with Ctrl+Click). Phase 5 decides; Phase 5's opener must read `NavigateUri.OriginalString` because targets are stored verbatim. | 04-08 |
| Esc, empty field | The `Backlog.Filter:Clear` row binds Esc in the field whether or not it has text; with an empty, unfiltered field it does nothing. Observation only. | 04-06 |
| Popup height | The TAG suggestion popup has no maximum height and does not scroll; with very many TAGs it grows. Observation only. | 04-14 |
| UI Automation | Findings 1 and 2 above (list item names, stale peers after a rebuild): a Phase 6 hardening item (UI-07), not a spec change. | 04-10, 04-11 |

## Next Phase Readiness

The USER's Task 3 run passed (2026-11-23), so the phase goes to verification: the verifier collects the `<human-check>` items of plans 04-01, 04-12, 04-05, 04-06, 04-14, 04-07, 04-13, 04-08 and 04-09 (end-of-phase mode) and the USER's confirmation of this write-back list.

## Self-Check

- Task 3 confirmed from the USER's pasted output (VERIFY PASSED, PUBLISH PASSED, SMOKE PASSED with 18 scenarios, no FAIL line).
- `scripts/smoke-phase1.ps1` exists; commits `a72fdaa` and `0ce50ce` are on main.
- Acceptance greps: `$Scenarios['Tags']` 1, `$Scenarios['Contents']` 1, scenario lines 18, `Move tag 'visa'` 2, `ItemPage.RemoveTag` 1, the three function lines 3, `git diff --name-only HEAD -- .specs` empty.
