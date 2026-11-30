# Phase 6: Archive & Settings Completion - Research

**Researched:** 2026-11-27
**Domain:** WPF/.NET 10 desktop: archive list + fuzzy filter reuse, read-only page mode, JSON/DOCX export (Open XML SDK), all-or-nothing data-folder move with LiteDB, in-process composition reload, Action Registry / keyboard conformance
**Confidence:** HIGH for the codebase map, the DOCX library and the LiteDB/file-system behavior (each probed in this session); MEDIUM for the reload and move orchestration design (sound but not yet built); LOW only where tagged `[ASSUMED]`

## Summary

Phase 6 closes the product on top of a mature codebase: almost every building block exists (session history with whole-state snapshot steps, the BACKLOG filter stack, the confirmation/managed-files dialogs, `ManagedFileStore.DeleteFiles`, `StartupCoordinator`, `CompositionRoot`, the ITEM PAGE with an already declared `IsReadOnly` flag). The work is mostly composition: a new `ArchiveService` (Core) for ordering, filtering, Reopen and the delete-after-export; a Contents walker (Core) shared by a JSON exporter (Core, `System.Text.Json`) and a DOCX writer (App, Open XML SDK); a `DataPathChange` validator (Core) and an App-level mover/reloader that owns the database lifetime.

The DOCX library choice of D-16 has **no blocker**. `DocumentFormat.OpenXml` 3.5.1 (MIT, owned by `dotnetfoundation`, 500M downloads, published 2026-03-18, no known vulnerabilities) was restored, built and run in a scratch WPF `net10.0-windows` project that reproduces this repo's rules (central package management with transitive pinning, `TreatWarningsAsErrors`, `NuGetAuditMode=all`, `latest-recommended` analyzers): 0 warnings, 0 errors, and its only transitive dependency on .NET 10 (`System.IO.Packaging`) is **pruned** because the WindowsDesktop shared framework already ships it. It adds two assemblies (~8.5 MB) to a ~140 MB self-contained publish. The schema validator (`OpenXmlValidator`) works and immediately caught a real ordering bug in the probe, which confirms the D-16 rationale for using it in tests.

Three findings change the plan's shape. (1) Two repo guard tests constrain placement: `ProjectSettingsTests.CoreProject_ReferencesOnlyLiteDbAndYamlDotNet` forbids the Open XML package in Core, so the DOCX writer must live in `Todo2026.App`; `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` will fail on the export-delete path and must be updated deliberately. (2) LiteDB 5.0.21 keeps recent writes in `Todo2026-log.db` while the database is open (probe: main file 8 KB, log 4.9 MB), and `File.Copy` of the open main file **succeeds** silently, so a move that copies before disposing the database would lose data without any error; the mover must dispose first and treat the `-log.db` sidecar as data. (3) Two CONTEXT decisions contradict consolidated specs (D-04 neutral color vs ui-ux-specs §1.2; D-08 focusable card vs ui-ux-specs §1.10). They are flagged below with a proposed resolution and are not silently picked.

**Primary recommendation:** Build Core first (walker, archive ordering/filter, Reopen step, `DataPathChange`), then the ARCHIVE page and read-only ITEM PAGE, then export (JSON in Core, DOCX in App with `DocumentFormat.OpenXml` 3.5.1 validated by `OpenXmlValidator` in tests), then the App-level `DataPathMover` + reloader that owns `_startup`/`_services`, and finish with the registry/keyboard audit and D-30 hardening.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

Decided autonomously on 2026-11-27 under the USER's standing instruction (act as expert architect, senior developer and UI designer; ask only when strictly necessary). The specs are consolidated and detailed for this phase; the decisions below fill only what the specs leave open. Items marked **[spec write-back]** refine a spec and go, as a diff, into the end-of-phase batch for the USER's confirmation (root `CLAUDE.md`); nothing is recorded in `.specs/` before that.

#### ARCHIVE PAGE (ARCH-01, ARCH-03, ARCH-04, ARCH-05)
- **D-01:** The page mirrors the BACKLOG composition: page header "Archive" with the shared Undo/Redo pair and the "Export" button on the right (secondary style, `arrow-up-tray` icon; Export is a rare maintenance action, so the page gets no primary accent button); below it a toolbar row with the filter field on the left (clear "×" inside, circular `magnifying-glass` search button after it, exactly as the BACKLOG, §2.3 rules) and the sort control on the right; then the card list. Full width, single column (§1.11).
- **D-02:** The sort control (`Archive.SortBy`) is a two-segment toggle, "Archive date" | "Relevance", tooltip and automation name "Sort by" (no field labels, §1.11). It is one Tab stop; Left/Right switch the segment. "Relevance" is disabled while the applied criteria carry no free text. **[spec write-back: ui-ux-specs 2.5 trigger wording "segmented control"]** — **Reversibility:** reversible.
- **D-03:** A dedicated `ArchiveCardViewModel` / `ArchiveCardView` (not mode flags on the BACKLOG card; arch §1.3 clarity), sharing the card style, TAG badge template and text styles. The card shows Title, Description, TAG badges, the ArchivedDate as "Archived <short date>" in secondary text with the `archive-box` icon, and the circular Reopen button (`arrow-uturn-left`, tooltip "Reopen"). Neutral card surface, no Status background, no expiry styling, no grip, no Status or Archive/Delete buttons (spec *Show ARCHIVE PAGE*).
- **D-04:** A badge whose TAG name has no TAG in the global set uses a neutral color: a new token `Color.Tag.Neutral` (a light grey from the existing neutral scale, text color by the existing `TagContrast` rule). The same lookup serves the ARCHIVE cards and the read-only ITEM PAGE. **[spec write-back: ui-ux-specs 1.2 names the token]**
- **D-05:** Empty ARCHIVE: "No archived items." with "ITEMs you archive on the BACKLOG appear here." (the SETTINGS empty-state pattern). No match: "No matching items." with "Change the filter or clear it to see the whole ARCHIVE." Export is disabled while the ARCHIVE is empty. **[spec write-back: ui-ux-specs texts]**
- **D-06:** The page loads all ARCHIVED ITEMs in one query and the list is virtualized (`VirtualizingStackPanel`, recycling), because the ARCHIVE only grows. Ordering (ArchivedDate desc, then CreatedDate desc) lives in a Core service, not in the view model.
- **D-07:** Filtering reuses the BACKLOG machinery (`FilterQuery`, `FuzzyScorer`, `TagSuggestions`, the suggestion popup and its keyboard rules); the BACKLOG-specific parts of `BacklogFilter` are generalized or a sibling `ArchiveFilter` is added so no rule is duplicated (arch §1.3). Suggestions = existing TAGs ∪ TAG names carried by ARCHIVED ITEMs (spec 1a). With free text and sort Archive date, equal ArchivedDates are ordered by relevance (spec step 4). Filter and sort reset whenever the page is re-entered (the page view model is transient; keep it so).
- **D-08:** Keyboard: an archive card is focusable and `Enter` on a focused card opens it for viewing; the same is applied to the BACKLOG card if it lacks it (UI-07 audit). **[spec write-back: ui-ux-specs 2.3 / 2.5 add `Enter` (on the focused card) to OpenEditItem / OpenItem]**

#### Read-only ITEM PAGE (ARCH-02; Open ITEM for Viewing, Close ITEM PAGE)
- **D-09:** One ITEM PAGE with a mode set when it opens (`Editable` / `Viewing`), not a second page. Phase 5 already kept the Links code mode-aware; the remaining parts follow the same flag.
- **D-10:** Viewing mode, per spec "actions that modify ... shown disabled": every modifying control stays in place but disabled (muted, not a Tab stop): Priority, Deadline, Reminder controls and their "×"/refresh, Undo, Redo, Save, the tag entry and badge "×", the Contents toolbar, the Links grip, pencil, "×", "Add link", "New document". Title and Description are `IsReadOnly` text boxes (normal text color, focusable, selectable for copying), not disabled ones, so the content stays readable. Contents is a read-only `RichTextBox` where a plain click on an embedded link opens it (Phase 5 D-03). LINK captions open as usual. No drop target. Up/Down focus movement between fields still works.
- **D-11:** The read-only indicator is a pill in the top bar after the properties: `lock-closed` icon + "Read only · archived <short date>", secondary text on a neutral pastel. **[spec write-back: ui-ux-specs 1.11 "ITEM PAGE (read-only)" bullet]**
- **D-12:** Close (`×`, `Esc`) never asks (nothing can change) and returns to the ARCHIVE PAGE with a reset filter and sort (spec); focus goes to the first focusable element of the page (the card is not restored, since the list is rebuilt). The DASHBOARD menu stays hidden while the page is open (existing behavior).

#### Reopen ITEM (ARCH-06)
- **D-13:** Confirmation through the shared confirmation dialog: heading "Reopen ITEM?", text "'<Title>' will go back to the top of the BACKLOG as open." plus, when TAGs must be re-created, " The TAG(s) '<a>', '<b>' will be created again." Buttons Cancel and Reopen (primary, initial focus, `Enter`); `Esc` cancels. **[spec write-back: ui-ux-specs 2.5 / 1.11 dialog text]**
- **D-14:** One Core operation, one transaction: Status OPEN, ArchivedDate cleared, LastModifiedDate = today (`TimeProvider`), inserted first in the BACKLOG order, each missing TAG re-created with `TagColors.PickUnused`. The card leaves the list without re-sorting; focus goes to the next card's Reopen button, or to the previous one, or to the filter field when the list is empty.
- **D-15:** Session-history step "Reopen '<Title>'" (Title cut to 39 + "…" above 40, as the other steps), origin page ARCHIVE. Undo restores the exact snapshot (ITEM back to ARCHIVED with its old ArchivedDate and LastModifiedDate, removed from the BACKLOG order, re-created TAGs removed); because that removes TAGs, Undo asks first per *Undo Last Change* 1b(b), naming them ("The TAG(s) '<a>' will be removed."). Redo re-applies with the same re-created colors. Cross-page confirmation 1b(a) comes from the existing metadata. **[spec write-back: system-use-cases *Undo Last Change* verb list adds "Reopen"]**

#### Export ARCHIVE (ARCH-07, ARCH-08)
- **D-16 - DOCX library:** `DocumentFormat.OpenXml` (Open XML SDK, MIT, maintained by Microsoft/.NET Foundation), version pinned by the researcher in `Directory.Packages.props`, licence row added to `THIRD-PARTY-LICENSES.txt`. Chosen over extending the hand-written `DocxWriter` (System.IO.Packaging) because the export needs styles, headings, runs with colors and shading, and external hyperlink relationships, and the SDK's `OpenXmlValidator` lets the tests prove the output is schema-valid (Word rejects malformed packages as "unreadable content"). It satisfies the USER's licence rule of Phase 5 D-11 (free, permissive). The Phase 5 `DocxWriter` for the empty note stays as it is. Fallback if research finds a blocker (trim/size, licence of a transitive dependency): the hand-written writer, with a validator-free structural test. **[spec write-back: architectural-decisions 1.2 table row "DOCX generation"]** — **Reversibility:** costly — the DOCX exporter is written against the SDK's object model; switching rewrites the exporter, not its callers.
- **D-17 - Contents walker:** One Core walker over the stored Contents XAML (an XML walk after the §1.4 allowlist check, no FlowDocument, so it runs off the UI thread and in Core tests) emits blocks (paragraph, list item with level and marker) and runs (text, bold, italic, underline, text color, background color, link target). It feeds the JSON `text`, the JSON `html` and the DOCX body (arch §1.4 "the same walker"). The existing plain-text derivation for the filter stays as is unless it can share the walker without behavior change.
- **D-18 - JSON format:** UTF-8 without BOM, indented, `System.Text.Json` (BCL, no package). Shape: `{ "format": "Todo2026 archive export", "formatVersion": 1, "exportedAt": "<ISO 8601 with offset>", "from": "yyyy-MM-dd", "to": "yyyy-MM-dd", "itemCount": n, "items": [ { "title", "description", "contents": { "text", "html" }, "tags": [names], "priority": "Highest|High|Medium|Low", "deadline": date|null, "reminder": { "date", "intervalDays": n|null }|null, "links": [ { "caption", "target" } ], "createdDate", "archivedDate", "lastModifiedDate" } ] }`, camelCase, dates `yyyy-MM-dd`, items ArchivedDate desc. No ids, no Status (every ITEM is ARCHIVED). Non-ASCII written unescaped for readability (relaxed encoder; the file is never embedded in HTML). `html`: `<p>` per paragraph, `<br>` for line breaks, `<ul>`/`<ol>`/`<li>` for lists, plus the §1.4 inline set (`<b>`, `<i>`, `<u>`, `<span style="color:…;background-color:…">`, `<a href="…">`), text and attribute values HTML-escaped, targets verbatim. **[spec write-back: architectural-decisions 1.4 block-level tags and the JSON envelope]**
- **D-19 - DOCX layout:** A title paragraph "Todo2026 archive" with "<From> - <To>" under it, then per ITEM (ArchivedDate desc): Title as Heading 1; a compact metadata block in a muted style, one line per set field ("Tags: a, b", "Priority: High", "Deadline: <date>", "Reminder: <date>, every N days", "Created: <date>", "Archived: <date>"), then "Links" with one line per LINK (caption, then the target); then Description; then Contents. Unset fields are omitted. Dates in the USER's short date format. Contents keeps bold, italic, underline, text color, background color (run shading) and links; lists become indented paragraphs with a "•" or "n." prefix (no numbering part). Links (LINK list and embedded): `http`, `https`, `mailto` become clickable hyperlinks; local and managed paths are written as plain text (a managed path resolved to its full path), never as `file:` hyperlinks in a document meant to be shared. No page breaks. **[spec write-back: system-use-cases *Export ARCHIVE* DOCX paragraph, lists and local paths]**
- **D-20 - Export dialog:** heading "Export archive"; From and To as date fields with the existing calendar popup (`DateSelectorView`), pre-filled per spec; format as two radio buttons "JSON - all data, structured" and "DOCX - a document to read"; the checkbox "Delete the exported ITEMs from the system after export"; the count line "<n> ITEM(s) in this range" or "No items in this range."; hints under the fields on the peach pill (§1.11 pattern): "The start date must not be later than the end date." and, for DOCX + delete, "A DOCX file is a document for reading: it does not keep the ITEMs' data in structured form, so that data is lost once the ITEMs are deleted. Choose JSON to keep it." Buttons Cancel and Export (primary, disabled while the range is empty or invalid). `Esc` cancels, `Enter` confirms when Export is enabled. **[spec write-back: ui-ux-specs 1.11 export dialog bullet]**
- **D-21 - Delete confirmation (3b):** opened after Export is confirmed and before Save As. Without managed files: heading "Delete <n> ITEM(s)?", text "After the export, the <n> exported ITEM(s) will be deleted permanently. This cannot be undone.", Cancel / Delete (neutral) — Cancel has the initial focus (destructive, safe answer). With managed files: the managed-files dialog pattern of Delete ITEM, rows "<file name> - <LINK caption>" (each file once), buttons Cancel, "Delete ITEMs and files" (neutral), "Delete ITEMs only" (primary, rightmost, initial focus). Cancel returns to the export dialog with its inputs kept. Managed files still referenced by a non-exported ITEM are never deleted (reuse `ManagedFileReferences`).
- **D-22 - Save As and writing:** `Microsoft.Win32.SaveFileDialog`, filter on the chosen format, suggested name per spec, overwrite prompt on, initial folder = the folder of the last export of this session, else Documents. The file is generated on a background task (the dialog shows "Exporting…" and its buttons are disabled), written to a temporary file in the target folder and then moved over the target (`File.Move(..., overwrite: true)`), so a failure leaves no partial file and an existing file intact (6a). Deletion runs only after the move succeeded, in one transaction, then the managed files, with the existing "files left on disk" notice. Deleting exported ITEMs empties the session history (same clause as Delete ITEM). Export without delete leaves both histories untouched.
- **D-23 - Completion notice:** a non-error notice: title "Export complete", detail "<n> ITEM(s) exported to <full path>." (+ " They were deleted from Todo2026." when deleted). `NotificationCenter` gains an informational kind (calm accent, not the failure style). Failure: "The archive could not be exported", the cause, "Your data is unchanged." **[spec write-back: ui-ux-specs 1.11 notices]**

#### Change Data Path (SETT-02, SETT-03, SETT-04)
- **D-24 - UI:** The Data Path becomes an editable text field (full current path shown; empty placeholder "Data Path"), followed by a browse button (`folder-open`, tooltip "Browse", `Microsoft.Win32.OpenFolderDialog`) and the "Change" button; `Enter` in the field triggers Change. While the Data Path is unavailable, the same controls are the recovery path (spec 3b).
- **D-25 - Validation (Core `DataPathChange` service, testable without UI):** (2a) the existing `DataPathValidator` plus `Path.GetFullPath`, creation of a missing folder and a write-and-delete probe; (2b) same as or inside the current Data Path, compared on full paths, case-insensitive, trailing separators ignored; (2c) "contains data of the application" = `Todo2026.db` or a `Files` folder exists in the target; unrelated files in the target do not count and are left alone. A target that is a parent of the current Data Path is allowed. Errors are three-part notices ("The Data Path was not changed", the plain cause, "Your data is unchanged.").
- **D-26 - "No data" (3a):** the current store has no ITEM and no TAG and `Files` holds no file. Then no confirmation and no copy: `settings.yaml` is updated, the empty `Todo2026.db` and empty `Files` folder at the old location are removed best-effort, and the app reloads.
- **D-27 - Move (5, 6, 5a), all-or-nothing:** confirmation dialog "Move data?", text "Todo2026 will move all its data from <old> to <new>." with Cancel / Move (primary). Then a blocking busy overlay "Moving data…": (1) dispose the services and close the `LiteDatabase`; (2) copy `Todo2026.db` (and any LiteDB sidecar file) and the whole `Files` tree to the target, on a background task; (3) verify: same file count and sizes, and the copied store opens; (4) write `settings.yaml` (stored relative when inside the executable folder, else absolute; existing `DataPathResolver` rules); (5) delete the old data (only the app's files: `Todo2026.db`, sidecars, `Files`). A failure in steps 2-4 deletes what was copied to the target, reopens the old store and reloads on the old path ("The data could not be moved", cause, "Your data is unchanged."). A failure in step 5 does not undo the move: the app runs on the new path and a notice lists what was left ("Some files were left in the old folder", the paths, "Your data is in the new folder."). Copy, never `Directory.Move`, so a cross-volume and a same-volume move behave the same. **[spec write-back: system-use-cases *Change Data Path* 6a, old data that cannot be removed]**
- **D-28 - Reload:** an App-level reloader disposes the `ServiceProvider` and the database, re-runs `StartupCoordinator` on the updated `settings.yaml`, rebuilds the composition root and swaps the content of the existing `MainWindow` (same window object: position, size and state are kept), with the SETTINGS PAGE active. A new run starts a new, empty session history, which is exactly the spec's "the move empties the session history". The switch (3b, 7a) uses the same reloader; if the new store cannot be read, the reload degrades to the Data Path unavailable flow of *Start APPLICATION* 3b with the new path kept (spec 7a). — **Reversibility:** costly — the reload becomes the single way the app changes its store at runtime; replacing it with in-place store swapping touches every singleton holding the database.

#### Action Registry and keyboard audit (UI-06, UI-07)
- **D-29:** A conformance test parses the tables of `.specs/ui-ux-specs.md` §2 and the `<Action:...>` ids of `.specs/system-use-cases.md` and fails when: a use-case action has no registry row, a registry row has no `ActionRegistry` definition, or shortcut or label differ. The keyboard audit is a checklist per page (BACKLOG, ITEM PAGE both modes, ARCHIVE, SETTINGS, every dialog) run by the extended UIA smoke script plus the USER's hands-off smoke at the end. Known fixes folded in: keyboard access of the Contents color popups (arrow keys among swatches, `Enter` chooses, `Esc` closes; ui-ux-specs 1.11 currently says "mouse-driven (Phase 6 keyboard audit)" **[spec write-back]**), TAG badge and LINK row accessible names, stale UIA child peers of dynamic lists, `Enter` on a color swatch in the TAG dialog (Phase 4 open point; now in the spec: confirms).

#### Hardening carried into Phase 6 by earlier decisions
- **D-30:** A last group of plans takes the items earlier phases explicitly deferred to Phase 6 (STATE.md Blockers/Concerns): the oversized first window when the pointer is on the secondary monitor at launch (clamp and re-center on the window's monitor work area after the first DPI change); review items WR-06, IN-06, IN-07 (Phase 2), WR-03, WR-04, IN-01..IN-05 (Phase 4, IN-02 = Unicode format characters in TAG names), IN-01, IN-02, IN-03, IN-06, IN-07, IN-08 (Phase 5); focus leaves a text field when a LINK grip drag starts (so Ctrl+Z goes to the move); `In-Reply-To` / `References` copied into the `.eml`; the WPF tests that depend on OS foreground state are made independent of it. Two open questions are closed here: IN-04 `.lnk`: a shortcut keeps the executable-type confirmation and then opens through the shell (ShellExecute resolves it) instead of failing; SC-10 (fuzzy scoring per field) stays as built and documented in arch §1.4a. These plans run after the feature plans and before the final audit; the planner may drop an item whose fix would stale a feature verification, listing it as deferred.

### Claude's Discretion
- Exact icons within Heroicons v2.2.0 outline (pinned as in plan 04-04), spacing, the `Color.Tag.Neutral` value, wording polish of hints that the specs do not fix, the internal split of Core services (one `ArchiveService` vs. methods on existing services), the busy-overlay look, and how the smoke scripts are organized.

### Deferred Ideas (OUT OF SCOPE)
- Import of an exported JSON file (the spec names it as a possible future version).
- App-level PIN/password lock (architectural-decisions 1.6, out of scope).
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| ARCH-01 | Every ARCHIVED ITEM as a card with ArchivedDate, most recent first; empty-state message | Pattern 1 (ArchiveService ordering + virtualized list), Pitfall 6 (virtualization inside a ScrollViewer), Pitfall 7 (transient page must use ActivatorUtilities) |
| ARCH-02 | Open read-only; modifying actions disabled; Open LINK available | Pattern 4 (`ItemPageMode`, existing `IsReadOnly` at `ItemPageViewModel.cs:71`), Pitfall 9 (close check skipped, Undo shortcut on read-only page) |
| ARCH-03 | Reopen after confirmation, first in BACKLOG, missing TAGs re-created | Pattern 3 (Reopen snapshot over items + ordering + TAGs), Pitfall 10 (multi-TAG `RemovedEntity`), Pitfall 11 (legacy TAG names vs stricter IN-02 rule) |
| ARCH-04 | Fuzzy text + `#tag` filter, sort Archive date / Relevance, reset on leave | Pattern 2 (`ArchiveFilter` returning scores), Pitfall 12 (Relevance enablement must use tokens, not `HasFreeText`) |
| ARCH-05 | Inclusive date range, one JSON or DOCX file via Save As, suggested name | Pattern 5 (export pipeline), Pitfall 13 (single DialogHost: re-create the export dialog VM to "return with inputs kept") |
| ARCH-06 | JSON all fields with Contents `text` + `html`; DOCX section per ITEM with formatting and links | Patterns 6-8 (walker, JSON, DOCX), Code Examples (probe-validated Open XML), Pitfalls 14-17 |
| ARCH-07 | Optional delete after successful write, extra confirmation, DOCX warning, managed-files choice | Pattern 5 step order, Pitfall 3 (`ArchitectureTests.ItemDeletion_HasExactlyOneUserPath`), reuse of `ManagedFileReferences` |
| ARCH-08 | Archived ITEMs keep TAG names; missing TAG neutral | Already implemented for BACKLOG/ITEM PAGE badges via `Brush.Pastel.Lavender` (TagBadge.xaml:10-16); **Conflict C-1** with D-04 |
| SETT-02 | Move all data + managed files all-or-nothing after Move/Cancel; settings.yaml updated | Pattern 9 (DataPathMover), Pitfalls 1, 2, 18-22 (LiteDB log sidecar, read-only attribute, partial cleanup, Closing during move) |
| SETT-03 | Invalid, nested, same, populated targets rejected; nothing changes | Pattern 9 validation table, Pitfall 19 (`Todo2026-log.db` must count as app data), Pitfall 20 (folder created by validation must be removed on Cancel) |
| SETT-04 | Unavailable Data Path: switch to any folder (even with data) without moving; app reloads | Pattern 10 (App reloader), Pitfall 21 (`StartupCoordinator` never creates a folder when settings are valid), Pitfall 23 (notices posted to the old `NotificationCenter` are lost) |
| UI-06 | Every action has the registry trigger, shortcut, label | Registry gap analysis (10 spec rows missing from `ActionRegistry`), D-29 test extension |
| UI-07 | Every operation reachable from the keyboard where practical | **Conflict C-2** (focusable card vs §1.10 and `TabStopTests`), Pitfall 24 (UIA lazy peers + virtualization) |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

- Build strictly from `.specs/`; the five documents are normative. Code that contradicts them is a defect even if it compiles. All five are `status: consolidated` (authoritative; none is `frozen`).
- `.specs_raw/` is not normative and must never be cited or edited.
- When two normative documents disagree, or a CONTEXT decision disagrees with a spec, **flag the conflict** (both sections, impact, proposed resolution); never silently pick one. See "Spec Conflicts" below.
- Decisions taken during implementation that the specs leave open are presented as a decision request plus a spec diff; they are recorded in `.specs/` only after the USER confirms, with a `version` bump. Do not keep them only in code or planning files. (CONTEXT: collected into one end-of-phase batch.)
- From `architectural-decisions.md` §1.3 (consolidated, binding): MVVM, logic in services, no duplicated logic across view models; "today" from an injected `TimeProvider`; keyboard shortcuts bound only from the Action Registry, never in XAML (pointer gestures may be in XAML); no premature single-implementation interfaces.
- From §1.1/§1.4: a failed operation never leaves partial state; moving the data is all-or-nothing; the old data stays intact until the copy has fully succeeded.
- From the repo guard tests (verified this session): Core may reference only `LiteDB` and `YamlDotNet`; only `StoreFile.cs` may contain `new LiteDatabase(`; no source may use `SetAccessControl`, `File.SetAttributes`, `FileSystemAclExtensions`, `DirectorySecurity`, `FileSecurity`; every `PackageVersion` is pinned exactly and listed in `ProjectSettingsTests.PackageVersions_ArePinnedExactly`; App csproj must not set `PublishTrimmed`, `SelfContained` etc.
- USER memory: YOLO autonomous mode (decide minor things alone, document significant ones; spec edits still need a diff). Step-by-step guides go to `_SCRATCHPAD/*.md`; the app launches with `.\run`.

## Spec Conflicts (flagged, not resolved)

These must reach the USER as decision requests before the affected plan executes (or be folded into the end-of-phase spec batch with the recommended resolution applied provisionally, per the YOLO standing instruction).

| # | Conflict | Sources | Impact | Proposed resolution |
|---|----------|---------|--------|---------------------|
| C-1 | **Neutral TAG color.** D-04 introduces a new token `Color.Tag.Neutral` (light grey) and calls it a write-back to ui-ux-specs 1.2. But ui-ux-specs §1.2 (consolidated) already fixes it: "The neutral badge (a TAG name with no TAG) uses `Color.Pastel.Lavender`; no TAG color equals it." The code already implements that: `TagBadge.xaml:10-16` sets `Neutral="{StaticResource Brush.Pastel.Lavender}"` on both converters, and `TagBadgeViewModel` reports `"neutral"` for a null color. [VERIFIED: .specs/ui-ux-specs.md:54; src/Todo2026.App/Resources/Styles/TagBadge.xaml:10-16] | ui-ux-specs §1.2 vs 06-CONTEXT D-04 | Following D-04 would change a consolidated rule and the existing BACKLOG/ITEM PAGE neutral badges; following the spec needs no new code for ARCH-08 beyond using the same converters on the archive card. | **Keep the spec**: reuse `Converter.TagBackground` / `Converter.TagForeground` (Lavender, `#E9E6F8` at Tokens.xaml:18). Drop the `Color.Tag.Neutral` token and its write-back. ARCH-08 becomes "verify the existing neutral rendering on archive cards and the read-only page" plus tests. |
| C-2 | **Focusable card.** D-08 makes the archive card (and the BACKLOG card) focusable with `Enter` to open. ui-ux-specs §1.10: "Only interactive controls (buttons, menu entries, inputs) are Tab stops; pages, cards, lists and hosts never are." `TabStopTests.IsInteractiveControl` enforces it (`element is Button or RadioButton or ToggleButton or CheckBox or TextBoxBase`); a `UserControl` card would fail `TabCycle_OnTheBacklogWithCards_VisitsOnlyInteractiveControls`. [VERIFIED: .specs/ui-ux-specs.md:113; tests/Todo2026.Tests/TabStopTests.cs:235-237] | ui-ux-specs §1.10 vs D-08 | Today there is **no keyboard path at all** to *Open ITEM for Editing* or *Open ITEM for Viewing* (both are double-click only), so UI-07 needs some fix; D-08 as written breaks a consolidated rule and an existing test. | Two options for the USER: (a) D-08 as decided + write-back to §1.10 ("a card is a Tab stop when it is the keyboard path to its open action") + `TabStopTests` admits the card type; (b) keep §1.10 and give the Title of each card a focusable link-style button (the LINK caption pattern of §1.11) that opens the ITEM; write-back to §2.3/§2.5 triggers. Recommend (a): fewer Tab stops per card, matches D-08, but it needs the §1.10 diff. |
| C-3 | **"FlowDocument walker".** arch §1.4: "Any export (e.g. DOCX) converts from the FlowDocument and is the exporter's concern ... The same FlowDocument walker feeds the DOCX export." D-17 decides an XML walk of the stored XAML with no FlowDocument. [VERIFIED: .specs/architectural-decisions.md:72] | arch §1.4 vs D-17 | Wording only: the stored Contents *is* the FlowDocument's XAML serialization and the filter already walks it as XML; a literal FlowDocument walker would need an STA thread and parsing (the very thing §1.4 avoids for the filter). | Keep D-17; write-back clarifies §1.4: "walker over the stored FlowDocument XAML (an XML walk, no FlowDocument is parsed)". Add to the D-18 write-back that already touches §1.4. |
| C-4 | **Reopen icon.** ui-ux-specs §2.5 trigger: "Circular icon button on the card (archive-restore icon)". D-03 picks Heroicons `arrow-uturn-left`. Heroicons v2 has no `archive-restore` (that name is Lucide's; §1.6 allows Lucide, Phosphor, Heroicons, but the repo has used Heroicons v2.2.0 only). [VERIFIED: .specs/ui-ux-specs.md:273, 85; src/Todo2026.App/Resources/Tokens/Icons.xaml:3] | ui-ux-specs §2.5 vs D-03 | A visual mismatch with the registry trigger text; the D-29 conformance test compares labels, not icons, so it will not catch it. | Either use Lucide `archive-restore` (spec-literal; a second icon set and its ISC licence row) or keep `arrow-uturn-left` and add a write-back to §2.5 ("arrow-uturn-left icon"). Recommend the write-back (one icon set). |

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| ARCHIVE ordering, filtering, scoring | Core service (`Todo2026.Core/Archive`) | App VM (presentation only) | D-06, D-07; arch §1.3 forbids logic in view models; reuses `FilterQuery`/`FuzzyScorer` |
| Reopen (status, dates, ordering, TAG re-creation, history step) | Core service (`ArchiveService`) | Storage (`ItemRepository`, `BacklogRepository`, `TagRepository`) | One transaction + snapshot step, same pattern as `BacklogService`/`TagService` |
| Read-only ITEM PAGE | App (ItemPageViewModel mode + views) | — | Mode flag already declared (`IsReadOnly`); purely presentation/command gating |
| Contents walker (blocks + runs) | Core (`Todo2026.Core/Contents`) | — | Pure XML walk, testable without WPF/STA (D-17) |
| JSON export | Core (`System.Text.Json`, BCL) | App (Save As, busy state) | No package needed; Core-only rule allows BCL |
| DOCX export | **App** (`Services/Export`) | Core walker | `ProjectSettingsTests` forbids Open XML in Core |
| Export orchestration (dialogs, Save As, temp+move, delete) | App VM + App service | Core `ArchiveService.DeleteExported` | Dialogs and file dialogs are UI; deletion is a store transaction |
| Data Path validation (2a-2c, 3a "no data") | Core (`Todo2026.Core/Settings/DataPathChange`) | — | D-25: testable without UI |
| Data move (copy, verify, settings write, old-data deletion, rollback) | App-level service owned by `App` | Core (`StoreFile` read-only verify, `SettingsFile` replace) | Must outlive the composition root it tears down |
| Reload (dispose, re-run startup, rebuild root, rebind window) | App (`App.xaml.cs` + reloader) | Core `StartupCoordinator` | Only `App` owns `_startup`/`_services` and the window |
| Action Registry conformance | Tests + Core `ActionRegistry` | Spec markdown | D-29 |

## Standard Stack

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| DocumentFormat.OpenXml | **3.5.1** (published 2026-03-18) | DOCX export (styles, headings, run color/shading, external hyperlinks) and `OpenXmlValidator` in tests | Official Microsoft/.NET Foundation SDK for Office Open XML; MIT; 500M+ downloads. [VERIFIED: NuGet registry — owners `dotnetfoundation`, license expression `MIT`, projectUrl github.com/dotnet/Open-XML-SDK, no vulnerabilities listed; probe build/run in this session] |
| DocumentFormat.OpenXml.Framework | **3.5.1** | Transitive dependency of the above (packaging/validation core) | Pinned like the other transitive packages in this repo. [VERIFIED: nuspec dependency group `net10.0` → `DocumentFormat.OpenXml.Framework 3.5.1`] |
| System.Text.Json | BCL (.NET 10) | JSON export | No package; `DateOnly` serializes as `yyyy-MM-dd`, `DateTimeOffset` as ISO 8601 with offset. [VERIFIED: probe run this session] |
| LiteDB | 5.0.21 (existing) | Store; read-only open for copy verification | `ConnectionString.ReadOnly = true` opens without touching the file. [VERIFIED: probe — file timestamp unchanged after a read-only open] |
| Microsoft.Win32.SaveFileDialog / OpenFolderDialog | WPF (PresentationFramework) | Save As (export), Browse (Data Path) | `OpenFolderDialog` exists since windowsdesktop-8.0; properties `FolderName`, `InitialDirectory`, `Title`; `ShowDialog(Window)`. [CITED: learn.microsoft.com/dotnet/api/microsoft.win32.openfolderdialog] |

### Supporting
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| System.IO.Packaging | shared framework (Microsoft.WindowsDesktop.App 10.0.14) | Used by Open XML SDK on net10.0 | Nothing to add: the SDK's dependency `System.IO.Packaging 10.0.2` is pruned by the .NET 10 SDK because the WindowsDesktop framework provides it (`project.assets.json` prune range `"System.IO.Packaging": "(,10.0.32767]"`; no `System.IO.Packaging.dll` copied to the build output). [VERIFIED: probe this session] Do **not** pin it in `Directory.Packages.props`. |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| DocumentFormat.OpenXml | Extend hand-written `DocxWriter` (System.IO.Packaging) | No schema validator; every style/relationship/run-property ordering rule hand-coded (the probe showed `rPr` child order is enforced by the schema). D-16 fallback only. |
| `System.Text.Json` serializer with DTOs | `Utf8JsonWriter` written by hand | Either is fine; DTO records + `JsonSerializer` with `JsonNamingPolicy.CamelCase` give the D-18 shape with least code. |

**Installation (Directory.Packages.props, new ItemGroup with a licence comment, as the D-20 group):**
```xml
<!-- DOCX export (D-16). MIT. Referenced by the App project only (Core may reference only LiteDB and YamlDotNet). -->
<PackageVersion Include="DocumentFormat.OpenXml" Version="3.5.1" />
<!-- MIT. Transitive dependency of DocumentFormat.OpenXml, pinned so it cannot float. -->
<PackageVersion Include="DocumentFormat.OpenXml.Framework" Version="3.5.1" />
```
And in `src/Todo2026.App/Todo2026.App.csproj`: `<PackageReference Include="DocumentFormat.OpenXml" />`.

Same change set must update: `ProjectSettingsTests.PackageVersions_ArePinnedExactly` expected dictionary (+2 entries), `scripts/publish.ps1` `$expectedFiles` (`DocumentFormat.OpenXml.dll`, `DocumentFormat.OpenXml.Framework.dll`), `src/Todo2026.App/Resources/THIRD-PARTY-LICENSES.txt` (Open XML SDK, MIT, source link), and the arch §1.2 write-back row.

## Package Legitimacy Audit

The GSD seam `package-legitimacy check` supports only npm/pypi/crates (`Error: Usage: gsd-tools package-legitimacy check --ecosystem <npm|pypi|crates>`), so the NuGet audit was done directly against the NuGet v3 API and by building the package.

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| DocumentFormat.OpenXml 3.5.1 | NuGet | package since 2014 (2.x); 3.5.1 published 2026-03-18 | 500,934,794 total | github.com/dotnet/Open-XML-SDK (owners: dotnetfoundation, msmikee, tomjebo) | OK (manual) | Approved — named by the USER-approved D-16; licence MIT matches Phase 5 D-11 rule |
| DocumentFormat.OpenXml.Framework 3.5.1 | NuGet | published 2026-03-18 | 199,451,770 total | same repo | OK (manual) | Approved (transitive) |
| System.IO.Packaging | NuGet | — | — | dotnet/runtime | n/a | Not added: pruned, provided by the shared framework |

**Postinstall scripts:** not applicable to NuGet; the nuspec dependency groups use `exclude="Build,Analyzers"` (no build or analyzer assets flow in). [VERIFIED: nuspec]
**Packages removed due to [SLOP] verdict:** none
**Packages flagged as suspicious [SUS]:** none
The D-16 decision says the licence row is added; Phase 5's practice was a USER package/licence checkpoint (05-07). Since D-16 already names the package and the USER approved D-01..D-30, a separate checkpoint is optional; the planner may keep a lightweight `checkpoint:human-verify` to confirm the version pin if it wants parity with Phase 5.

## Architecture Patterns

### System Architecture Diagram

```
                         ┌──────────────── DASHBOARD (MainWindow, rebindable) ─────────────────┐
 Ctrl+2 / menu ────────► │ ArchivePageViewModel (transient, reset on entry)                     │
                         │   ├─ load: ArchiveService.GetArchive() ─► ordered Items (Core)        │
                         │   ├─ filter text ─► FilterQuery.Parse ─► ArchiveFilter (scores)       │
                         │   │                     └─ sort: Archive date | Relevance (Core)     │
                         │   ├─ double-click/Enter card ─► PageNavigator.OpenItem(id, Viewing)   │
                         │   │        └─► ItemPageViewModel(mode: Viewing) ─ Close ─► new Archive│
                         │   ├─ Reopen ─► ConfirmationDialog ─► ArchiveService.Reopen (1 tx)     │
                         │   │                                   └─► ChangeHistory.Push(step)    │
                         │   └─ Export ─► ExportDialog ─(delete?)─► DeleteConfirm ─► SaveFileDialog
                         │                    │ (Cancel: new ExportDialog with kept inputs)      │
                         │                    ▼                                                 │
                         │      materialize ITEMs (UI thread) ─► Task.Run:                      │
                         │        ContentsWalker ─► JsonArchiveWriter (Core) | DocxArchiveWriter│
                         │        write temp file in target folder ─► File.Move(overwrite:true) │
                         │      success ─► [delete on] ArchiveService.DeleteExported (1 tx,     │
                         │                  history.Clear) ─► ManagedFileStore.DeleteFiles      │
                         │                ─► info notice "Export complete"                       │
                         │ SettingsPageViewModel                                                │
                         │   Change ─► DataPathChange.Validate (Core: 2a/2b/2c, 3a, 3b)         │
                         │      ├─ error ─► notice, nothing changed (remove folder it created)  │
                         │      └─ ok ─► App-level DataPathMover (outlives the root)            │
                         └──────────────────────────────────────┬───────────────────────────────┘
                                                                │
       App (owns _startup, _services, the window) ◄─────────────┘
         Move:  busy dialog ─► dispose provider + LiteDatabase (checkpoint, -log.db merged)
                ─► Task.Run copy db (+sidecars) + Files tree (CreateNew, tracked) ─► verify
                   (counts, sizes, read-only open) ─► SettingsFile.Replace(settings.yaml)
                   ─► reload ─► delete old app files (best effort, leftovers notice)
                failure in copy/verify/settings ─► delete tracked copies ─► reload on old path
         Switch (3b) / no data (3a): SettingsFile.Replace ─► reload
         Reload: StartupCoordinator.Run() ─► CompositionRoot.Build(startup, initial: Settings)
                 ─► window.Rebind(new DashboardViewModel) ─► post notices to NEW NotificationCenter
                 (store unreadable ─► degrade to Data Path unavailable flow, new path kept: 7a)
```

### Recommended Project Structure (new files only)
```
src/Todo2026.Core/
├── Archive/
│   ├── ArchiveService.cs        # GetArchive (ordered), Reopen (+ history step), DeleteExported, ItemsInRange, suggestion names
│   ├── ArchiveOrdering.cs       # ArchivedDate desc, CreatedDate desc, Id (pure)
│   ├── ArchiveFilter.cs         # sibling of BacklogFilter: returns (Id, Score) so both sorts can be applied
│   └── ArchiveSnapshot.cs       # items + ordering + TAGs for the Reopen step
├── Contents/ContentsWalker.cs   # blocks + runs (D-17); ContentsXaml stays for the filter
├── Export/
│   ├── ArchiveExportItem.cs     # plain DTO materialized on the UI thread
│   ├── JsonArchiveWriter.cs     # D-18
│   └── HtmlFragment.cs          # walker output -> D-18 html (escaping)
└── Settings/
    ├── DataPathChange.cs        # 2a/2b/2c, 3a "no data", plus the plan of what to copy
    └── SettingsFile.cs          # + Replace(path, stored) (temp + File.Move overwrite: true)
src/Todo2026.App/
├── Services/Export/DocxArchiveWriter.cs     # Open XML SDK (D-19)
├── Services/Export/ArchiveExporter.cs       # temp file + move, background task
├── Services/FileDialogs.cs                  # thin wrapper over SaveFileDialog/OpenFolderDialog (fake in tests)
├── Services/DataPathMover.cs                # copy/verify/rollback/delete-old; no DI singleton of the old root
├── AppReloader.cs (or inside App.xaml.cs)   # D-28
├── ViewModels/ArchiveCardViewModel.cs, ArchivePageViewModel(.Filter).cs
├── ViewModels/Dialogs/ExportDialogViewModel.cs, BusyDialogViewModel.cs
└── Views/ArchiveCardView.xaml, ArchivePageView.xaml (fill), Dialogs/ExportDialogView.xaml, BusyDialogView.xaml
```

### Pattern 1: ARCHIVE list from a Core service, virtualized
**What:** `ArchiveService.GetArchive()` reads `ItemRepository.GetAll()` once, keeps `Status == Archived`, orders by `ArchivedDate` desc, `CreatedDate` desc, then a deterministic last key (the `Id`). The view model only maps to `ArchiveCardViewModel` with the TAG color dictionary (`Tag.KeyOf(name) -> color`, as `BacklogPageViewModel.Refresh` does).
**When to use:** page load, after Undo/Redo (`History.Applied`), after a failed write.
**Key detail:** `Item.ArchivedDate` is `DateOnly?` and `CreatedDate` is `DateOnly` [VERIFIED: src/Todo2026.Core/Domain/Item.cs — `public DateOnly CreatedDate`, `public DateOnly? ArchivedDate`], so ties are frequent; without a final key the order of same-day ITEMs is unspecified.

### Pattern 2: ArchiveFilter as a scoring sibling of BacklogFilter
**What:** `BacklogFilter.Apply` returns ids only (stable `OrderByDescending(score)`). The ARCHIVE needs the scores to implement both sorts, so add `ArchiveFilter.Score(items, query) -> IReadOnlyList<(Guid Id, double Score)>` using the same TAG-token AND rule and `FuzzyScorer.Item`, then sort in Core:
- Archive date (default): `ArchivedDate` desc, then score desc when free text exists, else `CreatedDate` desc; then `CreatedDate` desc, `Id`.
- Relevance: score desc, then `ArchivedDate` desc, `CreatedDate` desc, `Id`.
To avoid duplicating the TAG rule, extract `Carries(item, wantedKeys)` and the "tokenize free text" step into one internal helper used by both filters (D-07, arch §1.3).
**Suggestions:** existing TAG names ∪ names carried by ARCHIVED ITEMs, de-duplicated by `Tag.KeyOf`, preferring the global TAG's spelling; feed `TagSuggestionsViewModel.Update(names, prefix)` exactly as `BacklogPageViewModel.Filter.cs` does.

### Pattern 3: Reopen as one snapshot step over ITEM + ordering + TAGs
**What:** `ArchiveService.Reopen(id)` inside `DataStore.InTransaction`:
1. read the ITEM (must be ARCHIVED), the ordering ids, and the TAG set;
2. `missing` = carried names whose `Tag.KeyOf` has no TAG; create `Tag.Create(name, TagColors.PickUnused(usedColors, random))` for each (accumulating used colors so two re-created TAGs do not share a color);
3. target ITEM: `Status = Open`, `ArchivedDate = null`, `LastModifiedDate = Today()` from `TimeProvider`; ordering `[id, ..ordering]`;
4. write via a `Restore(target, current)` that handles items (update), ordering (save) and TAGs (insert; on undo remove-by-id only if name+color still match, else throw → "Undo failed", history keeps the step), mirroring `TagService.RestoreTag`.
Push `HistoryStep("Reopen " + StepNames.Quote(title), undo, redo, id) { OriginPage = SessionPage.Archive, UndoRemoves = <the re-created TAGs or null> }` only after the commit.
**Why:** identical to the existing `BacklogService`/`TagService` snapshot pattern ("Pushed only after the commit succeeded"); `StepNames` gives the 39+"…" rule.
**Note:** `StepNames` is `internal static class StepNames` in `Todo2026.Core.History` — usable from a new Core namespace in the same assembly.

### Pattern 4: ITEM PAGE mode
`ItemPageViewModel` already has `public bool IsReadOnly { get; init; }` [VERIFIED: src/Todo2026.App/ViewModels/ItemPageViewModel.cs:71] and the Links commands use `CanModifyLinks() => !IsReadOnly && !_dialogs.IsOpen`. Extend: every modifying command's `CanExecute` includes `!IsReadOnly` (SetPriority, SetDeadline, ClearDeadline, EditReminder, RefreshReminder, ClearReminder, RemoveTag, SelectSuggestionOrCommit, CancelTagEntry, EditLink (Contents), Save, page Undo/Redo); views bind `IsEnabled` / `IsReadOnly` from it. Navigation: `PageNavigator.OpenItem(Guid)` [VERIFIED: src/Todo2026.App/Services/PageNavigator.cs:10] and the factory `Func<Guid, ObservableObject>? itemPage` [VERIFIED: src/Todo2026.App/CompositionRoot.cs:87] need a mode argument (`OpenItem(Guid id, ItemPageMode mode)`). `DashboardViewModel.CloseItemPage` already returns to `_returnEntry` (the entry active when the page opened) and creates a **fresh** page, which gives the spec's reset filter/sort for free.

### Pattern 5: Export pipeline (order matters)
1. `ExportDialogViewModel` (From/To pre-filled with min/max ArchivedDate, format, delete flag, live count via `ArchiveService.CountInRange`).
2. If delete is on: compute exported ids and managed files to delete with them (`ManagedPath.ManagedFilesOf` over all exported ITEMs, minus `ManagedFileReferences.ReferencedByOtherItems` against the **non-exported** ITEMs, minus folders via `ManagedFileStore.IsFolder`), then show the two- or three-choice confirmation. Cancel → show a **new** `ExportDialogViewModel` initialized from the previous one's inputs.
3. `SaveFileDialog` (filter per format, `FileName = $"Todo2026-archive-{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.{ext}"`, `OverwritePrompt = true`, `InitialDirectory` = session-remembered folder or Documents). Cancel → nothing written, nothing deleted (5a).
4. Materialize the ITEMs (clone) on the UI thread; open a busy dialog; `await Task.Run(write)`: generate into `<target folder>\<name>.<guid>.tmp`, then `File.Move(tmp, target, overwrite: true)`; on any exception delete the temp file, show the 6a notice, nothing deleted.
5. Only after the move: `ArchiveService.DeleteExported(ids)` in one transaction + `history.Clear()`; then `ManagedFileStore.DeleteFiles` for "Delete ITEMs and files"; then the existing "files left on disk" notice wording, then the info notice.

### Pattern 6: Contents walker (Core)
An `XmlReader` walk (same settings as `ContentsXaml.ToPlainText`: `DtdProcessing.Prohibit`, `XmlResolver = null`) after `ContentsXaml.TryValidate`. Keep a **formatting stack**: push on every element, inherit from the parent:
- `Bold`/`Italic`/`Underline` elements imply bold/italic/underline; `FontWeight` (`Bold`, `SemiBold`, `DemiBold`, `ExtraBold`, `UltraBold`, `Black`, `Heavy`, `ExtraBlack`, `UltraBlack`, or a number ≥ 600) → bold [ASSUMED threshold]; `FontStyle` `Italic`/`Oblique` → italic; `Run.TextDecorations/TextDecoration Location="Underline"` → underline.
- `Foreground`/`Background` on any element (including `Paragraph`, `Section`, `List`, `ListItem`, `FlowDocument`) → color for descendants; values are `#RGB/#ARGB/#RRGGBB/#AARRGGBB` or a colour name (allowlist `IsColour`). Normalize to `#RRGGBB`; alpha `00` = no color; a colour name → small known-name table or drop the color [ASSUMED: XamlWriter writes `#AARRGGBB` even for named brushes, per the comment in `ContentsXaml.IsColour`].
- `Hyperlink NavigateUri` → link target for the runs inside; the caption is the inner text.
- Blocks: `Paragraph` → paragraph; `List` (with `MarkerStyle`, `StartIndex`) → list context with level = nesting depth; `ListItem` → item number; `LineBreak` → line break; `Run` text comes from its content or its `Text` attribute.
Outputs: blocks with runs; consumers: `text` (link captions **included**, blocks joined by `\n`), `html`, DOCX.

### Pattern 7: JSON writer
DTO records + `JsonSerializer.Serialize(stream, envelope, options)` with `WriteIndented = true`, `PropertyNamingPolicy = JsonNamingPolicy.CamelCase`, `Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping`, `DefaultIgnoreCondition = Never` (D-18 wants `"deadline": null`). Write with `new UTF8Encoding(false)` semantics (the serializer writes UTF-8 without BOM to a stream). `priority` as the enum name (`JsonStringEnumConverter` or `item.Priority.ToString()`).

### Pattern 8: DOCX writer (App)
One `WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document)`; a `StyleDefinitionsPart` with `Heading1`, a muted metadata style, `Title`; per ITEM: Heading 1 paragraph, metadata paragraphs, "Links" lines, Description paragraph(s), Contents blocks. Run properties built in **schema order** (see Code Examples). Hyperlinks only for `http`/`https`/`mailto` targets that parse with `Uri.TryCreate(..., UriKind.Absolute, ...)` → `MainDocumentPart.AddHyperlinkRelationship(uri, isExternal: true)` + `new Hyperlink(runs) { Id = rel.Id, History = true }`; everything else plain text (managed paths resolved with `ManagedPath.TryResolve(dataPath, target, out full)`).

### Pattern 9: Data Path change (validation in Core, move in App)
| Check | Rule | Source |
|-------|------|--------|
| 2a | `DataPathValidator.TryValidate(text)` → `Path.GetFullPath` → create missing folder (remember "created by us") → write-and-delete probe file | D-25 |
| 2b | full paths, `OrdinalIgnoreCase`, trailing separators trimmed: equal, or target starts with `current + '\'` | D-25 |
| 2c (store available) | target contains `Todo2026.db`, `Todo2026-log.db` (sidecar, see Pitfall 19) or a `Files` folder → reject | D-25 + this research |
| 3a | open store has no ITEM, no TAG, and `<DataPath>\Files` has no file (recursive) | D-26 |
| 3b | `StartupResult.Status == Unavailable` → skip 2c, switch only | spec 3b |
Move steps (App, D-27): busy dialog → dispose provider + database → `Task.Run` copy (tracked list of created files/dirs) → verify (file count, sizes, read-only open of the copied db via a new `StoreFile` method) → `SettingsFile.Replace` → reload → delete old app files → leftovers notice on the **new** `NotificationCenter`.

### Pattern 10: Reload (D-28)
`App` keeps the single `MainWindow` and gains `Reload(StartupResult next, string initialActionId, IEnumerable<(title, detail, kind)> notices)`: dispose `_services` then `_startup.Database`, run `StartupCoordinator`, `CompositionRoot.Build(next, initial)`, `window.Rebind(dashboard)` (clear `InputBindings`, re-add from `ActionKeyBindings.Create(ActionRegistry.WindowLevel, dashboard.CommandsByActionId)`, set `DataContext`). Today `MainWindow` is a DI singleton created from the provider [VERIFIED: src/Todo2026.App/CompositionRoot.cs:112 — `services.AddSingleton(provider => new MainWindow(provider.GetRequiredService<DashboardViewModel>()));`] and `CompositionRoot.Build` hard-codes the initial page [VERIFIED: CompositionRoot.cs:101 — `var initial = ready ? ActionRegistry.DashboardShowBacklog.Id : ActionRegistry.DashboardShowSetting.Id;`]; both need a seam. `tests/Todo2026.Tests/Support/MainWindowHost.cs` resolves `MainWindow` from the provider, so either keep the DI registration for the first build or update the host.

### Anti-Patterns to Avoid
- **Copying the store while it is open:** the copy succeeds but misses the log (Pitfall 1).
- **`Directory.Move` / `File.Move` across the data folders:** same-volume renames are not all-or-nothing for a tree, and cross-volume falls back to copy+delete inside the BCL with no rollback (D-27 already decided "copy, never move").
- **Mode flags on `BacklogCardViewModel`:** D-03 asks for a dedicated archive card.
- **One `DialogViewModel` instance reused after `Complete`:** `DialogViewModel<T>.Complete` is one-shot ("The first call wins") [VERIFIED: src/Todo2026.App/ViewModels/Dialogs/DialogViewModel.cs:28-39]; re-showing it would never complete.
- **Reading LiteDB on the export background thread:** `DataStore` notes "LiteDB transactions are per thread: work must be synchronous and must materialize its queries"; read on the UI thread, pass clones.
- **Reusing `ContentsXaml.ToPlainText` for the JSON `text`:** it skips Hyperlink subtrees (filter rule), but arch §1.4 says JSON `text` is "plain text, link captions included".

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| DOCX package, styles, hyperlinks | More `System.IO.Packaging` XML strings | `DocumentFormat.OpenXml` 3.5.1 | Schema ordering rules and relationship plumbing; validator in tests |
| Proving the DOCX is valid | Unzip-and-grep tests | `new OpenXmlValidator(FileFormatVersions.Office2019).Validate(doc)` | Catches the "unreadable content" class Word reports |
| JSON escaping/encoding | String concatenation | `System.Text.Json` with the relaxed encoder | Correct escaping of quotes, control characters and surrogates |
| Atomic file replacement | Write-in-place | temp file in the same folder + `File.Move(tmp, target, overwrite: true)` | Same-volume rename; a failure leaves the old file intact |
| Atomic settings write | `File.WriteAllText(settings.yaml)` | Extend `SettingsFile` with a temp + `File.Move(..., overwrite: true)` writer next to `CreateNew` | Keeps the one-place rule for settings I/O and its LF/UTF-8 contract |
| Fuzzy matching, TAG tokens, suggestions | Anything new | `FilterQuery`, `FuzzyScorer`, `TagSuggestions`, `TagSuggestionsViewModel`, `TagSuggestionPopup` | D-07, arch §1.4a contract |
| Managed files deleted with ITEMs | New deletion code | `ManagedPath.ManagedFilesOf`, `ManagedFileReferences.ReferencedByOtherItems`, `ManagedFileStore.DeleteFiles`, `FileLeftOnDisk` causes | Store-wide reference rule (WR-07) already encoded |
| Undo/Redo confirmation | New dialog | `SessionHistoryCommands` + `HistoryConfirmation` + `ConfirmationDialogViewModel` | 1b(a)/1b(b) already implemented |
| Opening the copied db for verification | `new LiteDatabase(` in the mover | a new method in `StoreFile` (only file allowed to construct `LiteDatabase`) with `ReadOnly = true` | `ArchitectureTests.OnlyStoreFile_ConstructsTheDatabase` |

**Key insight:** in this phase nearly every hard piece already exists; the risk is in orchestration (lifetimes, ordering of steps, one-shot dialogs, thread affinity), not in algorithms.

## Runtime State Inventory

Not a rename phase, but the Data Path move manipulates runtime state outside git; listed so the planner and the USER smoke account for it.

| Category | Items Found | Action Required |
|----------|-------------|------------------|
| Stored data | `<DataPath>\Todo2026.db` (+ `Todo2026-log.db` while open), `<DataPath>\Files\YYYY\MM\*` managed files. Dev machine: `bin/Debug/net10.0-windows/Data` (two leftover `note-*.docx` from Phase 5 UAT) and `artifacts/publish/win-x64/Data` (STATE.md notes) | Move tests must use temp folders only; never the dev `Data` folders |
| Live service config | `%APPDATA%\Todo2026\settings.yaml` holds `dataPath: Data` (relative, resolves per exe folder) — shared by Debug and published builds | Smoke/UAT of Change Data Path must restore it afterwards (or run with a sandbox `APPDATA`, as `smoke-phase1.ps1 New-Sandbox` does) |
| OS-registered state | None — verified: the app registers no tasks, services or shell handlers (`SafetyScanTests`, no installer) | None |
| Secrets/env vars | `APPDATA` env var is how `SettingsLocator.FromEnvironment` finds the settings (smoke sandboxes override it) | None |
| Build artifacts | 24 `Todo2026.Smoke.*` folders in `%TEMP%`, empty `.claude/worktrees/agent-*` folders (STATE.md housekeeping) | Optional cleanup by hand; unrelated to correctness |

## Common Pitfalls

### Pitfall 1: Copying an open LiteDB file loses recent data silently
**What goes wrong:** the copy of `Todo2026.db` is old or nearly empty.
**Why:** LiteDB 5.0.21 in `Direct` mode keeps writes in `Todo2026-log.db` until a checkpoint; `File.Copy` of the open main file succeeds. Probe: after 200 inserts the open files were `Todo2026-log.db=4947968, Todo2026.db=8192`; after `Dispose` only `Todo2026.db=188416` remained. [VERIFIED: probe this session]
**How to avoid:** dispose the `ServiceProvider` and then `StartupResult.Database` (the DI container does not dispose the instance it did not create, per `App.OnExit`) before copying; if `Todo2026-log.db` still exists after dispose, copy it too (LiteDB replays it on open).
**Warning signs:** a test that copies while open and compares item counts.

### Pitfall 2: The read-only attribute travels with `File.Copy`, and the code may not clear it
**What goes wrong:** rollback or old-data deletion fails on a read-only file; `File.SetAttributes` is forbidden by `SafetyScanTests` ("never changes permissions or attributes").
**How to avoid:** copy with streams (`File.OpenRead` → `new FileStream(dest, FileMode.CreateNew, FileAccess.Write)` → `CopyTo`), so the copies are normal files and `CreateNew` also guarantees nothing is overwritten; a read-only **source** that cannot be deleted in step 5 is reported in the leftovers notice (cause text `ManagedFileStore.FileReadOnly`). Optionally copy `LastWriteTimeUtc` (`File.SetLastWriteTimeUtc` is not on the forbidden list). [VERIFIED: tests/Todo2026.Tests/SafetyScanTests.cs ForbiddenApis list]

### Pitfall 3: Export-delete breaks `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath`
**What goes wrong:** the test expects `ExpectedRepositoryDeleters = ["BacklogService.cs", "ItemRepository.cs"]`, `ExpectedServiceDeleters = ["BacklogPageViewModel.cs", "BacklogService.cs"]` and exactly one `DeletePermanently(` call in the page. [VERIFIED: tests/Todo2026.Tests/ArchitectureTests.cs:13-15, 34-59]
**How to avoid:** the plan states that STORE-05 now has two sanctioned user paths (entity-model §3.1: "An ITEM can be deleted permanently, from the BACKLOG or through an ARCHIVE export that deletes the exported ITEMs") and updates the expected lists in the same task (e.g. add `ArchiveService.cs` and the export orchestrator). Note `BacklogService.Restore` also calls `items.Delete` for undo of Create; the scan keys on the file name, so keep the new deletion in one Core file.

### Pitfall 4: Core cannot reference the Open XML package
`ProjectSettingsTests.CoreProject_ReferencesOnlyLiteDbAndYamlDotNet` asserts the exact package list `["LiteDB", "YamlDotNet"]`. [VERIFIED: tests/Todo2026.Tests/ProjectSettingsTests.cs:20, 43-54] Put the DOCX writer in App; keep the walker and the JSON writer in Core.

### Pitfall 5: Open XML run properties must follow the schema order
**What goes wrong:** Word reports unreadable content; the validator reports `Sch_UnexpectedElementContentExpectingComplex: The element has unexpected child element '...:color'` when `Underline` precedes `Color` inside `RunProperties`. [VERIFIED: probe this session]
**How to avoid:** always append in this order: `RunStyle`, `Bold`, `Italic`, `Color`, `Underline`, `Shading` (the subset used here, in `w:rPr` sequence order), and assert `OpenXmlValidator` returns zero errors in every DOCX test.

### Pitfall 6: Virtualization silently disabled
**What goes wrong:** D-06 virtualization does nothing; all cards (each with a `DropShadowEffect`) are realized.
**Why:** the BACKLOG wraps an `ItemsControl` in an outer `ScrollViewer` (`BacklogPageView.xaml:126-141`), which gives the panel infinite height. [VERIFIED: grep of BacklogPageView.xaml this session]
**How to avoid:** give the archive `ItemsControl` a template that contains its own `ScrollViewer` (`CanContentScroll="True"`), `ItemsPanel` = `VirtualizingStackPanel`, `VirtualizingPanel.IsVirtualizing="True"`, `VirtualizationMode="Recycling"`, `ScrollUnit="Pixel"`. Reveal-after-undo must use the panel's `BringIndexIntoViewPublic` (a non-realized container has no `BringIntoView`). Card visuals must be fully bound (recycled containers reuse hover state). UIA and the WPF tests see only realized cards (see Pitfall 24).

### Pitfall 7: The ARCHIVE page factory keeps disposables alive
Today `archivePage = () => provider.GetRequiredService<ArchivePageViewModel>()` [VERIFIED: CompositionRoot.cs:74] and the registration sits outside the `ready` block. Once the page subscribes to `History.Applied` (it must, for Undo/Redo refresh) it becomes `IDisposable`, and the comment in the same file explains that a root-resolved transient disposable is kept alive by the root. Use `ActivatorUtilities.CreateInstance<ArchivePageViewModel>(provider)` and move the registration into the `ready` block.

### Pitfall 8: `PageNavigator`/factory carry no mode
`OpenItem(Guid)` only; add the mode end to end (navigator event args, `DashboardViewModel.ShowItemPage`, factory, `ItemPageViewModel` init). Tests in `CompositionRootTests.Ready_DashboardCanShowAndCloseTheItemPage` call the existing shape.

### Pitfall 9: Read-only page still reachable by window shortcuts
`DashboardViewModel` routes `Ctrl+Z`/`Ctrl+Y` to `page.UndoFromShortcut()` whenever the ITEM PAGE is active, `Ctrl+S` to `SaveCommand`, `Ctrl+T` to `FocusTitle`. In Viewing mode: Undo/Redo/Save must be no-ops (their `CanExecute` false), `Ctrl+T` may focus the read-only Title. `CloseAsync` must skip the unsaved-changes check entirely (spec 2a), not rely on `HasChanges` (the Contents editor can mark itself dirty on load if its serialization differs). `MainWindow.OnClosing` uses `HasChanges || HasPendingOperations || HasUnlinkedCreatedFiles` — all must be false in Viewing mode.

### Pitfall 10: `RemovedEntity` holds one name
`public sealed record RemovedEntity(RemovedEntityKind Kind, string Name);` [VERIFIED: src/Todo2026.Core/History/HistoryStep.cs:18] and `SessionHistoryCommands.ConfirmationMessage` renders `The {kind} '{removed.Name}' will be removed.` Reopen may re-create several TAGs. Extend the record (e.g. `IReadOnlyList<string> Names`) and the message builder to produce D-15's "The TAG(s) 'a', 'b' will be removed."; keep the existing one-name strings byte-identical (tests assert them).

### Pitfall 11: Legacy TAG names vs a stricter IN-02 rule
D-30 tightens TAG names (Unicode format characters). Archived ITEMs may carry names valid when stored but invalid under the new rule. If Reopen re-creates TAGs through `TagService.EnsureForItem` (which runs `TagRules.NameError`), Reopen would throw. Re-create with `Tag.Create` inside `ArchiveService` (names are stored data, spec "re-creates each TAG carried by the ITEM"), or decide explicitly. Also: keep the ITEM's stored TAG spelling (spec: Tags "preserved"); a case-different existing TAG is "existing" (`Tag.KeyOf`).

### Pitfall 12: "Relevance" enablement
`FilterQuery.HasFreeText` is true for `?!`, but `BacklogFilter` treats "free text with no letter or digit" as no free text (`FuzzyScorer.Tokenize(...).Count == 0`). Enable Relevance and the relevance tie-break only when tokenized free text is non-empty; when re-applying criteria without free text while Relevance is selected, revert to Archive date (spec 5b).

### Pitfall 13: One dialog at a time
`DialogHost.ShowAsync` throws `"A dialog is already open."` when a dialog is open [VERIFIED: src/Todo2026.App/Services/DialogHost.cs:16-19]. The export dialog, the delete confirmation and the busy state cannot be stacked: complete the export dialog, show the confirmation, and on Cancel show a new export dialog seeded with the previous inputs. The "Exporting…" / "Moving data…" busy state should be its own non-cancellable `BusyDialogViewModel` (Esc does nothing, completed by code), shown without awaiting and completed in `finally`.

### Pitfall 14: Characters invalid in XML crash the DOCX save
Titles, Descriptions and LINK captions are not filtered for control characters (only TAG names are, `TagRules.NoControlCharacters`). The probe with `"Ti" + (char)7 + "tle"` threw `System.ArgumentException: '', hexadecimal value 0x07, is an invalid character.` from `XmlUtf8RawTextWriter` when the document was saved. [VERIFIED: probe this session] Strip characters for which `XmlConvert.IsXmlChar` is false (keep valid surrogate pairs via `XmlConvert.IsXmlSurrogatePair`) before building `Text` elements. JSON needs no sanitizing (it escapes `\u0007`).

### Pitfall 15: Emoji are escaped in JSON even with the relaxed encoder
Probe output: `"title": "Caffè <b>&\"x\" 😀 \u0007"` — non-ASCII BMP characters stay literal, supplementary-plane characters are written as surrogate escapes. [VERIFIED: probe this session] Valid JSON; tests must not assert literal emoji in the file text (deserialize and compare instead). D-18's "non-ASCII written unescaped" holds for BMP text only.

### Pitfall 16: Hyperlink URIs that do not parse
`AddHyperlinkRelationship(new Uri(...), true)` needs an absolute URI; a stored target with spaces or odd characters may not parse. Use `Uri.TryCreate(target, UriKind.Absolute, out var uri)` + scheme check (`http`, `https`, `mailto`); otherwise write the caption followed by the target as plain text.

### Pitfall 17: Refused Contents during export
`ContentsXaml.TryValidate` can refuse a stored document (tampered file). Decide the export behavior (see Open Question 2); never parse it as XAML. The XML walk itself is safe even for a refused document (no instantiation), and `ToPlainText` already returns `""` on malformed XML.

### Pitfall 18: Closing the window during a move
Alt+F4 during the copy would run `App.OnExit` (disposing the already-disposed services) and leave a partial target. `MainWindow.OnClosing` must cancel the close while a move or an export write is running (and the busy dialog blocks every other command because each checks `!Dialogs.IsOpen`).

### Pitfall 19: A stray `Todo2026-log.db` in the target
If the target folder holds a `Todo2026-log.db` (left by a crashed earlier store), copying `Todo2026.db` next to it and opening would make LiteDB replay a foreign log into the moved data. Count `Todo2026-log.db` (and the `-tmp.db` name if used) as "data of the application" for 2c, or refuse it explicitly. [ASSUMED: LiteDB replays a `-log.db` that sits next to the data file on open — consistent with the observed log behavior, not tested with a foreign log]

### Pitfall 20: Folders created by validation
2a creates a missing target folder (D-25). If the USER then cancels the Move dialog (4a) or the move fails (5a), delete that folder again **only if this run created it and it is still empty**; never delete a pre-existing target folder (it may hold unrelated files, which D-25 says are left alone). Rollback deletes only the files and directories the copy created (tracked list), deepest first.

### Pitfall 21: Startup never creates the folder when settings are valid
`StartupCoordinator` creates the Data Path folder only for a first run or unusable settings (`var mayCreateFolder = isFirstRun || !settingsAreValid;`), otherwise a missing folder is `FolderMissing`. [VERIFIED: src/Todo2026.Core/Startup/StartupCoordinator.cs, the `mayCreateFolder` line] So 3a/3b switch targets must exist before the reload (D-25's creation step covers it); `StoreFile.OpenOrCreate` then creates the empty store in an existing empty folder (3b "A new folder without data becomes an empty data store").

### Pitfall 22: Old-data deletion when the old path is a parent/child
A target that is a parent of the current Data Path is allowed (D-25). Deleting "old data" must touch only `Todo2026.db`, the sidecars and the old `Files` tree by explicit paths, never "everything in the old folder" (the new data now lives in a parent of it). After the deletion, removing the old folder itself is optional; only if empty.

### Pitfall 23: Notices die with the old root
`NotificationCenter` is a singleton of the provider; the reload creates a new one. Post move/switch outcome notices (failure, leftovers, 7a unavailable) to the new root after `Rebind`. Existing unrelated notices on screen are dropped by the reload [ASSUMED acceptable — mention in the spec batch if the USER cares].

### Pitfall 24: UIA lazy exposure and virtualization
STATE.md (Phase 4): "UIA exposure is lazy for dynamic lists/popups (FindAll misses badges after insert; raw-view walk needed)". With a virtualized ARCHIVE list, cards outside the viewport have no automation peer at all. Smoke scripts should scroll (ScrollPattern / `Send-Keys` PageDown) or walk the raw view; WPF tests should count view-model items, not containers, except for the realized-viewport assertions.

### Pitfall 25: `ContentsXaml.ToPlainText` must not change
The filter's plain text (links excluded, space-joined) is a tested contract (ARCH-04 reuses it). If the walker is used for it, the output must stay byte-identical; otherwise leave `ToPlainText` alone (D-17 allows it).

## Code Examples

### DOCX: styles, a heading, formatted runs, shading and an external hyperlink (validated: 0 errors)
```csharp
// Source: probe compiled against DocumentFormat.OpenXml 3.5.1 in this session; OpenXmlValidator(FileFormatVersions.Office2019) -> errors=0
using var doc = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
var main = doc.AddMainDocumentPart();
var stylesPart = main.AddNewPart<StyleDefinitionsPart>();
stylesPart.Styles = new Styles(
    new Style(new StyleName { Val = "heading 1" }, new BasedOn { Val = "Normal" }, new NextParagraphStyle { Val = "Normal" },
        new StyleParagraphProperties(new KeepNext(), new SpacingBetweenLines { Before = "240", After = "120" }, new OutlineLevel { Val = 0 }),
        new StyleRunProperties(new Bold(), new FontSize { Val = "32" }))
    { Type = StyleValues.Paragraph, StyleId = "Heading1" });

var rel = main.AddHyperlinkRelationship(new Uri("https://example.com/a?b=1&c=2"), isExternal: true);
var body = new Body(
    new Paragraph(new ParagraphProperties(new ParagraphStyleId { Val = "Heading1" }), new Run(new Text("Title"))),
    new Paragraph(
        // rPr children in schema order: Bold, Italic, Color, Underline, Shading (Underline before Color fails validation)
        new Run(new RunProperties(new Bold(), new Italic(), new Color { Val = "C00000" }, new Underline { Val = UnderlineValues.Single },
                new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "FFF4D6" }),
            new Text(" leading and trailing ") { Space = SpaceProcessingModeValues.Preserve }),
        new Hyperlink(new Run(new RunProperties(new Color { Val = "3F4FA0" }, new Underline { Val = UnderlineValues.Single }), new Text("caption")))
        { Id = rel.Id, History = true }),
    new SectionProperties());
main.Document = new Document(body);
```

### DOCX test assertion
```csharp
// Source: same probe
using var doc = WordprocessingDocument.Open(path, isEditable: false);
var errors = new OpenXmlValidator(FileFormatVersions.Office2019).Validate(doc).ToList();
Assert.AreEqual(0, errors.Count, string.Join("; ", errors.Select(e => $"{e.Id}: {e.Description} @ {e.Path?.XPath}")));
```

### JSON options
```csharp
// Source: probe in this session (output: "date": "2026-11-27", "off": "2026-11-27T10:00:00+01:00")
var options = new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};
```

### Read-only verification open of the copied store (belongs in StoreFile.cs)
```csharp
// Source: LiteDB 5.0.21 probe in this session (read-only open left the file timestamp unchanged; UserVersion and counts readable)
var connection = new ConnectionString
{
    Filename = copiedDbPath,
    Connection = ConnectionType.Direct,
    ReadOnly = true,
    Collation = new Collation(CultureInfo.InvariantCulture.LCID, CompareOptions.Ordinal),
};
using var database = new LiteDatabase(connection, StoreMapper.Create());
var ok = database.UserVersion == StoreFile.SchemaVersion; // "public const int SchemaVersion = 1;" (StoreFile.cs:29)
```

### Atomic replacement of the export target
```csharp
// Pattern from ManagedFileStore/SettingsFile (temp + move); overwrite: true here because Save As already asked (5b)
var temp = Path.Combine(Path.GetDirectoryName(target)!, $"{Path.GetFileName(target)}.{Guid.NewGuid():N}.tmp");
try
{
    using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write)) { write(stream); }
    File.Move(temp, target, overwrite: true);
}
catch
{
    TryDelete(temp);
    throw;
}
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| WinForms `FolderBrowserDialog` / Win32 interop for folder picking in WPF | `Microsoft.Win32.OpenFolderDialog` (PresentationFramework) | .NET 8 (windowsdesktop-8.0) | No WinForms reference needed for D-24 Browse [CITED: learn.microsoft.com] |
| Open XML SDK 2.x single assembly | 3.x split into `DocumentFormat.OpenXml` + `DocumentFormat.OpenXml.Framework` | 3.0 (2023) | Pin both packages [VERIFIED: nuspec] |
| Transitive framework packages restored and copied | .NET 10 SDK prunes packages the shared framework supplies | .NET 10 SDK | `System.IO.Packaging` not added [VERIFIED: probe] |

**Deprecated/outdated:** none relevant.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | FontWeight ≥ 600 (SemiBold and up) counts as bold in the export | Pattern 6 | Semi-bold text exported as regular or vice versa; cosmetic |
| A2 | XamlWriter writes colours as `#AARRGGBB` even for named brushes, so colour names are rare in stored Contents | Pattern 6 | An unknown colour name is dropped from the export; cosmetic |
| A3 | LiteDB replays a `Todo2026-log.db` found next to the data file on open (a foreign log would corrupt moved data) | Pitfall 19 | If false, the extra 2c check is merely conservative |
| A4 | Dropping on-screen notices at reload is acceptable | Pitfall 23 | USER may expect earlier notices to survive a reload |
| A5 | `Guid` ordering of v7 ids is an acceptable last tie-break for same-day ITEMs | Pattern 1 | Order of same-day, same-created ITEMs differs from the USER's intuition; any deterministic key satisfies the spec |

## Open Questions (RESOLVED)

1. **C-1 and C-2 (above) need the USER's answer** — What we know: both CONTEXT decisions contradict consolidated ui-ux-specs rules. Recommendation: apply the recommended resolutions provisionally under YOLO and put both in the end-of-phase spec batch as explicit decision requests.
   **RESOLVED:** the USER answered on 2026-11-27 (06-CONTEXT.md). C-1: keep the spec (D-04 revised: the neutral badge stays `Color.Pastel.Lavender` through the existing `Converter.TagBackground` / `Converter.TagForeground`, no new token, no write-back; verified in plans 06-01 and 06-05). C-2: option (a) (D-08 confirmed: the card is a Tab stop, `Enter` opens it, write-back to ui-ux-specs 1.10 / 2.3 / 2.5, `TabStopTests` admits the card types; plan 06-09). The same day the USER also resolved C-3 (keep D-17, wording write-back to arch 1.4; plan 06-02) and C-4 (keep Heroicons `arrow-uturn-left`, write-back to ui-ux-specs 2.5; D-03, plans 06-01 and 06-06). The write-backs go to the USER in the end-of-phase spec batch (plan 06-26).
2. **Export of an ITEM whose Contents fail the allowlist** — What we know: the spec does not cover it; D-17 runs the walker "after the §1.4 allowlist check". Recommendation: export the plain text of the document (XML walk, no formatting, no links) for both JSON `text`/`html` and DOCX, so no data is silently lost; mention it in the spec batch.
   **RESOLVED:** plan 06-02 (Task 2, D-17): a Contents that `ContentsXaml.TryValidate` refuses is walked for text only (`ContentsDocument.WasRefused` true, one plain paragraph per paragraph, no formatting, no link targets), so JSON `text` and `html` carry its plain text; the DOCX writer of plan 06-04 renders the same walker blocks. The rule is listed in the "Decisions needing spec write-back" of plan 06-02 (system-use-cases *Export ARCHIVE*) and reaches the USER in the end-of-phase spec batch (plan 06-26).
3. **Undo of an export-delete / Data Path change notices** — none needed: both empty the session history per *Undo Last Change*; just make sure the reload (new `ChangeHistory`) and `DeleteExported` (`history.Clear()`) both do it.
   **RESOLVED:** the reload is plan 06-07 (D-28: `AppReloader` builds a new root, so the session history starts empty; tested after a reload), and the same is asserted for the move in plan 06-10 and for the 3a change in plan 06-14; `ArchiveService.DeleteExported` calls `history.Clear()` after its commit in plan 06-13 (asserted by its tracer). Plan 06-06 (Reopen) is not involved: Reopen adds an undoable step.
4. **Cross-volume move cannot be exercised on this machine** — only drive `C:` exists (probe). D-27's copy-always design makes the code path identical; the USER smoke could add a USB stick test as optional.
   **RESOLVED:** D-27 (06-CONTEXT.md) copies always and never moves between the data folders, so the same-volume and the cross-volume move run the same code; plan 06-10 builds it that way (`DataPathMover` copies with streams; a grep gate rejects `Directory.Move` and `File.Copy`) and covers it with its unit and integration tests (`DataPathMoverTests`, `DataPathMoveFlowTests`). The real cross-volume run is an optional, non-blocking USER check: the `<human-check>` of plan 06-14 (move to a USB stick and back), listed by plan 06-26 among the end-of-phase human checks ("optional cross-drive move").
5. **Where the 3a "best-effort removal of the empty old store" lives** — D-26 deletes the empty `Todo2026.db`/`Files` at the old location after the reload; the old store must be disposed first (same rule as Pitfall 1).
   **RESOLVED:** plan 06-14: `AppReloader.ChangeToEmptyLocationAsync` writes `settings.yaml`, reloads (the reload disposes the old store first) and only then calls `DataPathMover.RemoveEmptyStore` on the old location, best effort (D-26).

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | build/test | ✓ | 10.0.403 | — |
| Microsoft.WindowsDesktop.App runtime | WPF, System.IO.Packaging | ✓ | 10.0.14 | — |
| nuget.org reachability | restore of DocumentFormat.OpenXml | ✓ | (probe restored in 11 s) | — |
| Microsoft Word (`.docx` → `Word.Document.12` → WINWORD.EXE) | manual UAT look of the DOCX | ✓ | Office16 | OpenXmlValidator covers validity |
| Second volume | cross-volume move test | ✗ | only `C:` | Same code path (copy always); optional USB test by the USER |
| PowerShell 5.1 + UIA | smoke scripts | ✓ (existing harness) | — | — |

**Missing dependencies with no fallback:** none.
**Missing dependencies with fallback:** second volume (see above).

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | MSTest 4.5.2 (`[TestClass]`, `[TestMethod, TestCategory("Unit")]`), WPF tests via `WpfTestHost` / `MainWindowHost` |
| Config file | `tests/Todo2026.Tests/Todo2026.Tests.csproj`, `MSTestSettings.cs` |
| Quick run command | `export PATH="/c/Program Files/dotnet:$PATH" && dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName~<Area>"` |
| Full suite command | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` (build + all tests; last green: 1820 passed / 0 failed / 2 ignored) |
| Publish check | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/publish.ps1` (asserts expected files) |
| Real-input smoke | `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario <Name>|All` (USER hands-off at phase end) |

### Phase Requirements → Test Map
| Req ID | Behavior | Test Type | Automated Command (filter) | File Exists? |
|--------|----------|-----------|----------------------------|-------------|
| ARCH-01 | ordering ArchivedDate desc, CreatedDate desc, deterministic; empty state; virtualized list | unit (Core) + WPF view | `~ArchiveServiceTests`, `~ArchivePageViewTests` | ❌ Wave 0 |
| ARCH-02 | Viewing mode: commands disabled, Title/Description read-only, Open LINK works, Close returns to fresh ARCHIVE without asking | WPF VM + view | `~ItemPageViewingTests` | ❌ Wave 0 |
| ARCH-03 | Reopen tx (status, dates, first in ordering, TAGs re-created with unused colors), undo asks and restores exactly, redo same colors, cancel changes nothing | unit (Core) + VM | `~ArchiveReopenTests`, `~ArchivePageViewModelTests` | ❌ Wave 0 |
| ARCH-04 | TAG AND + fuzzy, both sorts and tie-breaks, Relevance enablement, suggestions include archived names, reset on re-entry | unit (Core) + VM | `~ArchiveFilterTests`, `~ArchivePageFilterTests` | ❌ Wave 0 |
| ARCH-05 | range count, invalid range disables Export, suggested file name, Save As cancel writes nothing, overwrite keeps old file on failure | VM with faked file dialog + temp folders | `~ExportDialogViewModelTests`, `~ArchiveExportFlowTests` | ❌ Wave 0 |
| ARCH-06 | JSON shape/fields/escaping; walker blocks+runs+inheritance; html escaping; DOCX valid (`OpenXmlValidator` 0 errors), heading per ITEM, formatting and hyperlinks only for http/https/mailto, invalid XML chars stripped | unit | `~ContentsWalkerTests`, `~JsonArchiveWriterTests`, `~DocxArchiveWriterTests` | ❌ Wave 0 |
| ARCH-07 | delete only after successful move; one transaction; history emptied; managed files: shared ones kept, three-choice dialog, leftovers notice; DOCX warning shown | unit + VM | `~ArchiveExportDeleteTests`; update `~ArchitectureTests` | ❌ Wave 0 |
| ARCH-08 | archive card / read-only page show neutral (Lavender) badge for missing TAG; Edit/Delete TAG leave archived ITEMs alone | WPF rendering + Core | `~TagBadgeRenderingTests` (extend), `~TagServiceTests` (extend) | ✅ extend |
| SETT-02 | move copies db (+log) and Files, verifies, writes settings, deletes old; failure at each step rolls back (fault injection: locked file via `FileShare.None`, injected copy failure, settings write failure) | integration (temp folders, real LiteDB) | `~DataPathMoverTests` | ❌ Wave 0 |
| SETT-03 | 2a invalid/uncreatable/unwritable, 2b same/inside (case, trailing `\`), 2c db/log/Files present, parent allowed, unrelated files ignored, created folder removed on cancel | unit (Core) | `~DataPathChangeTests` | ❌ Wave 0 |
| SETT-04 | unavailable → switch to empty/new/populated folder, reload makes Backlog/Archive usable, SETTINGS active; unreadable new store → 7a with new path kept | WPF integration (App reloader) | `~DataPathReloadTests` | ❌ Wave 0 |
| UI-06 | every use-case action has a spec row; every spec row has an `ActionRegistry` definition with identical shortcuts and label | unit (spec parse) | `~ActionRegistryConformanceTests` (extend) | ✅ extend |
| UI-07 | Tab cycles of ARCHIVE, read-only ITEM PAGE, export/busy/move dialogs visit only interactive controls; keyboard paths for OpenItem, Reopen, Export, SortBy, ChangeDataPath, Contents colour popups | WPF + smoke | `~TabStopTests`, `~KeyboardFlowTests` (extend); smoke `-Scenario Archive`, `Export`, `DataPath`, `KeyboardAudit` | ✅ extend / ❌ new scenarios |

### Sampling Rate
- **Per task commit:** quick run with the area filter of the task.
- **Per wave merge:** `scripts/verify.ps1` (rerun once on a known WPF focus flake before treating it as a failure, as in Phase 5).
- **Phase gate:** full suite green + `scripts/publish.ps1` + USER hands-off `smoke-phase1.ps1 -Scenario All` before `/gsd-verify-work`.

### Wave 0 Gaps
- [ ] `tests/Todo2026.Tests/ArchiveServiceTests.cs`, `ArchiveReopenTests.cs`, `ArchiveFilterTests.cs` — Core behavior (ARCH-01/03/04)
- [ ] `ContentsWalkerTests.cs`, `JsonArchiveWriterTests.cs`, `DocxArchiveWriterTests.cs` — use `Support/ContentsCorpus.cs` documents as walker inputs (ARCH-06)
- [ ] `ItemPageViewingTests.cs`, `ArchivePageViewModelTests.cs`, `ArchivePageViewTests.cs`, `ExportDialogViewModelTests.cs`, `ArchiveExportFlowTests.cs`, `ArchiveExportDeleteTests.cs`
- [ ] `DataPathChangeTests.cs`, `DataPathMoverTests.cs`, `DataPathReloadTests.cs` — use `Support/TempFolder.cs`, `Support/StoreHelpers.cs`, `Support/DirectorySnapshot.cs` (for "nothing changed" assertions)
- [ ] A fake for the file dialogs (pattern of `Support/FakeShell.cs`)
- [ ] Extend `ProjectSettingsTests` (new pins), `ArchitectureTests` (deletion paths), `ActionRegistryConformanceTests` (spec→registry, use cases→spec, labels), `TabStopTests` (new states; C-2 decision)
- [ ] Smoke scenarios in `scripts/smoke-phase1.ps1` (Archive, Export, DataPath with a sandbox `APPDATA`, KeyboardAudit)

## Security Domain

`security_enforcement: true`, ASVS level 1 (`.planning/config.json`).

### Applicable ASVS Categories
| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no | single-user offline app (arch §1.6) |
| V3 Session Management | no | — |
| V4 Access Control | no | relies on Windows file permissions |
| V5 Input Validation | yes | `DataPathValidator` + full-path checks (Data Path); `ContentsXaml.TryValidate` before any use of stored Contents; `Uri.TryCreate` + scheme allowlist for DOCX hyperlinks; XML-char sanitizing for DOCX; JSON via `System.Text.Json` |
| V6 Cryptography | no | — |
| V12 Files and Resources | yes | temp+move writes; `FileMode.CreateNew` copies; no attribute/ACL changes (`SafetyScanTests`); never delete outside the explicit app file list |

### Known Threat Patterns for this phase
| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Data Path device/UNC prefixes (`\\.\`, `\\?\`, `//./`, `\??\` — 01-SECURITY W1 says some pass) used as a move target | Tampering | Re-validate with `Path.GetFullPath` and reject the W1 prefixes in `DataPathChange` (good moment to close W1) |
| Junction in the target pointing back into the current Data Path (self-copy) | Tampering | 2c rejects (the db exists there); optionally compare final paths (`FinalPath` in App) |
| Stored Contents with hostile attribute values reaching an exporter | Tampering / DoS | Allowlist first; XML walk only, never `XamlReader`; `href` HTML-escaped; DOCX links only http/https/mailto |
| Exported `html` with `javascript:` href rendered by a third-party viewer | Tampering | Out of the app's trust boundary (arch §1.4: "link targets verbatim"); stored targets are already limited by the link rules; note it in the spec batch |
| Partial data after a failed move | Tampering (integrity) | All-or-nothing copy/verify/settings, rollback by tracked list, old data deleted only after reload |
| Raw exception text in notices (AR-4 accepted risk class) | Information disclosure | Reuse `StoreFailure.Describe`; never show `Exception.ToString()` |

## New Spec Write-back Candidates (found by this research)

To add to the end-of-phase batch (not applied; diffs to be written by the executors):
1. **C-1** resolution: either no change (keep Lavender; drop D-04's write-back) or, if the USER prefers grey, a §1.2 change — the batch must state which.
2. **C-2** resolution: ui-ux-specs §1.10 Tab-stop rule (or §2.3/§2.5 triggers for the alternative).
3. **C-3**: arch §1.4 "FlowDocument walker" → "walker over the stored FlowDocument XAML".
4. **C-4**: ui-ux-specs §2.5 Reopen icon wording.
5. *Change Data Path* 2c: a stray `Todo2026-log.db` counts as application data.
6. *Export ARCHIVE*: behavior for Contents that fail the allowlist (Open Question 2); JSON escapes supplementary-plane characters.
7. *Change Data Path* 4a/5a: a target folder created by the validation is removed again on Cancel or failure.
8. ui-ux-specs §2.1 confirmation wording for several removed TAGs ("The TAG(s) 'a', 'b' will be removed.") — complements D-15.

## Sources

### Primary (HIGH confidence)
- NuGet v3 API (`api.nuget.org` flat container, registration, search) — versions, publish dates, owners, licence, vulnerabilities of DocumentFormat.OpenXml / .Framework / System.IO.Packaging
- `documentformat.openxml.3.5.1.nuspec`, `documentformat.openxml.framework.3.5.1.nuspec` — dependency groups, `exclude="Build,Analyzers"`
- Probes run in this session (scratchpad): WPF net10.0-windows build with repo rules; DOCX generation + `OpenXmlValidator`; invalid XML character failure; self-contained publish size; LiteDB 5.0.21 log/lock/read-only behavior; System.Text.Json encoder and date output
- Repository files read this session: `.specs/*.md` (all five), `06-CONTEXT.md`, `STATE.md`, `REQUIREMENTS.md`, `CompositionRoot.cs`, `App.xaml.cs`, `MainWindow.xaml.cs`, `DashboardViewModel.cs`, `PageNavigator.cs`, `ArchivePageViewModel.cs`, `SettingsPageViewModel.cs`, `BacklogPageViewModel(.Filter).cs`, `BacklogService.cs`, `TagService.cs`, `ChangeHistory.cs`, `HistoryStep.cs`, `SessionHistoryCommands.cs`, `DialogHost.cs`, `DialogViewModel.cs`, `DialogOverlay.xaml.cs`, `NotificationCenter.cs`, `ContentsXaml.cs`, `Search/*.cs`, `Settings/*.cs`, `StartupCoordinator.cs`, `StartupResult.cs`, `StoreFile.cs`, `DataStore.cs`, `StoreFailure.cs`, repositories, domain types, `ManagedPath.cs`, `TagBrushConverters.cs`, `TagBadge.xaml`, `Tokens.xaml`, `Icons.xaml`, `BacklogCardView.xaml`, `ActionRegistry.cs`, `ProjectSettingsTests.cs`, `ArchitectureTests.cs`, `SafetyScanTests.cs`, `ActionRegistryConformanceTests.cs`, `TabStopTests.cs`, `MainWindowHost.cs`, `publish.ps1`, `verify.ps1`

### Secondary (MEDIUM confidence)
- learn.microsoft.com `Microsoft.Win32.OpenFolderDialog` (windowsdesktop-8.0..11.0)

### Tertiary (LOW confidence)
- None used for decisions; items in the Assumptions Log are training knowledge.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH — package metadata from the registry plus a build/run probe under the repo's own rules.
- Architecture: MEDIUM-HIGH — grounded in the existing patterns and verified lifetimes; the reload/move orchestration is new code.
- Pitfalls: HIGH for the probed ones (1, 2, 5, 14, 15, guard tests 3/4), MEDIUM for UI-lifetime ones (7, 9, 13, 18, 23), flagged assumptions otherwise.

**Research date:** 2026-11-27
**Valid until:** 2026-12-27 (stable stack; recheck the Open XML version if planning slips past a month)
