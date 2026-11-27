# Phase 6: Archive & Settings Completion - Context

**Gathered:** 2026-11-27
**Status:** Ready for planning. **D-01..D-30 approved by the USER on 2026-11-27** (decisions taken autonomously under the USER's standing instruction; the spec write-backs listed at the end wait for the USER's confirmation in the end-of-phase spec batch, as in Phases 4 and 5)

<domain>
## Phase Boundary

The USER browses, filters, sorts, views (read-only), reopens and exports the ARCHIVED ITEMs, and changes the Data Path on the SETTINGS PAGE (move, or switch when the current Data Path is unavailable). The phase closes the project with an end-to-end audit of the Action Registry and keyboard access. Requirements: ARCH-01..ARCH-08, SETT-02, SETT-03, SETT-04, UI-06, UI-07 (ROADMAP Phase 6, five success criteria).

In scope: ARCHIVE PAGE (list, cards, empty and no-match states, filter, sort, Reopen with its session-history step, Export JSON/DOCX with optional delete), the read-only mode of the ITEM PAGE (Open ITEM for Viewing, Close back to the ARCHIVE), the neutral color of a TAG name that no longer exists, Change Data Path (2a-2c, 3a, 3b, 5a, 7a) with the application reload, the Action Registry conformance check, the keyboard and UI Automation audit (UI-07), and the hardening items earlier phases explicitly deferred to Phase 6 (D-30).

Out of scope: import of an exported file (spec: no import), any change to ITEM editing behavior outside the read-only mode, new capabilities not in the use cases.

</domain>

<decisions>
## Implementation Decisions

Decided autonomously on 2026-11-27 under the USER's standing instruction (act as expert architect, senior developer and UI designer; ask only when strictly necessary). The specs are consolidated and detailed for this phase; the decisions below fill only what the specs leave open. Items marked **[spec write-back]** refine a spec and go, as a diff, into the end-of-phase batch for the USER's confirmation (root `CLAUDE.md`); nothing is recorded in `.specs/` before that.

### ARCHIVE PAGE (ARCH-01, ARCH-03, ARCH-04, ARCH-05)
- **D-01:** The page mirrors the BACKLOG composition: page header "Archive" with the shared Undo/Redo pair and the "Export" button on the right (secondary style, `arrow-up-tray` icon; Export is a rare maintenance action, so the page gets no primary accent button); below it a toolbar row with the filter field on the left (clear "×" inside, circular `magnifying-glass` search button after it, exactly as the BACKLOG, §2.3 rules) and the sort control on the right; then the card list. Full width, single column (§1.11).
- **D-02:** The sort control (`Archive.SortBy`) is a two-segment toggle, "Archive date" | "Relevance", tooltip and automation name "Sort by" (no field labels, §1.11). It is one Tab stop; Left/Right switch the segment. "Relevance" is disabled while the applied criteria carry no free text. **[spec write-back: ui-ux-specs 2.5 trigger wording "segmented control"]** — **Reversibility:** reversible.
- **D-03:** A dedicated `ArchiveCardViewModel` / `ArchiveCardView` (not mode flags on the BACKLOG card; arch §1.3 clarity), sharing the card style, TAG badge template and text styles. The card shows Title, Description, TAG badges, the ArchivedDate as "Archived <short date>" in secondary text with the `archive-box` icon, and the circular Reopen button (`arrow-uturn-left`, tooltip "Reopen"). Neutral card surface, no Status background, no expiry styling, no grip, no Status or Archive/Delete buttons (spec *Show ARCHIVE PAGE*). **[spec write-back: ui-ux-specs 2.5 Reopen trigger "arrow-uturn-left icon" instead of "archive-restore icon" — conflict C-4 of 06-RESEARCH.md, resolved by the USER on 2026-11-27: keep Heroicons only]**
- **D-04 (revised 2026-11-27, conflict C-1 of 06-RESEARCH.md resolved by the USER: keep the spec):** A badge whose TAG name has no TAG in the global set uses the neutral color already fixed by ui-ux-specs §1.2: `Color.Pastel.Lavender`, through the existing `Converter.TagBackground` / `Converter.TagForeground` (`TagBadge.xaml`). No new token, no spec write-back. The same converters serve the ARCHIVE cards and the read-only ITEM PAGE; ARCH-08 is verified with tests on both.
- **D-05:** Empty ARCHIVE: "No archived items." with "ITEMs you archive on the BACKLOG appear here." (the SETTINGS empty-state pattern). No match: "No matching items." with "Change the filter or clear it to see the whole ARCHIVE." Export is disabled while the ARCHIVE is empty. **[spec write-back: ui-ux-specs texts]**
- **D-06:** The page loads all ARCHIVED ITEMs in one query and the list is virtualized (`VirtualizingStackPanel`, recycling), because the ARCHIVE only grows. Ordering (ArchivedDate desc, then CreatedDate desc) lives in a Core service, not in the view model.
- **D-07:** Filtering reuses the BACKLOG machinery (`FilterQuery`, `FuzzyScorer`, `TagSuggestions`, the suggestion popup and its keyboard rules); the BACKLOG-specific parts of `BacklogFilter` are generalized or a sibling `ArchiveFilter` is added so no rule is duplicated (arch §1.3). Suggestions = existing TAGs ∪ TAG names carried by ARCHIVED ITEMs (spec 1a). With free text and sort Archive date, equal ArchivedDates are ordered by relevance (spec step 4). Filter and sort reset whenever the page is re-entered (the page view model is transient; keep it so).
- **D-08 (confirmed 2026-11-27, conflict C-2 of 06-RESEARCH.md resolved by the USER: option (a)):** Keyboard: an archive card is focusable and `Enter` on a focused card opens it for viewing; the same is applied to the BACKLOG card if it lacks it (UI-07 audit). **[spec write-back: ui-ux-specs 2.3 / 2.5 add `Enter` (on the focused card) to OpenEditItem / OpenItem; ui-ux-specs 1.10 Tab-stop rule gains "a card is a Tab stop when it is the keyboard path to its open action"; `TabStopTests.IsInteractiveControl` admits the card types]**

### Read-only ITEM PAGE (ARCH-02; Open ITEM for Viewing, Close ITEM PAGE)
- **D-09:** One ITEM PAGE with a mode set when it opens (`Editable` / `Viewing`), not a second page. Phase 5 already kept the Links code mode-aware; the remaining parts follow the same flag.
- **D-10:** Viewing mode, per spec "actions that modify ... shown disabled": every modifying control stays in place but disabled (muted, not a Tab stop): Priority, Deadline, Reminder controls and their "×"/refresh, Undo, Redo, Save, the tag entry and badge "×", the Contents toolbar, the Links grip, pencil, "×", "Add link", "New document". Title and Description are `IsReadOnly` text boxes (normal text color, focusable, selectable for copying), not disabled ones, so the content stays readable. Contents is a read-only `RichTextBox` where a plain click on an embedded link opens it (Phase 5 D-03). LINK captions open as usual. No drop target. Up/Down focus movement between fields still works.
- **D-11:** The read-only indicator is a pill in the top bar after the properties: `lock-closed` icon + "Read only · archived <short date>", secondary text on a neutral pastel. **[spec write-back: ui-ux-specs 1.11 "ITEM PAGE (read-only)" bullet]**
- **D-12:** Close (`×`, `Esc`) never asks (nothing can change) and returns to the ARCHIVE PAGE with a reset filter and sort (spec); focus goes to the first focusable element of the page (the card is not restored, since the list is rebuilt). The DASHBOARD menu stays hidden while the page is open (existing behavior).

### Reopen ITEM (ARCH-06)
- **D-13:** Confirmation through the shared confirmation dialog: heading "Reopen ITEM?", text "'<Title>' will go back to the top of the BACKLOG as open." plus, when TAGs must be re-created, " The TAG(s) '<a>', '<b>' will be created again." Buttons Cancel and Reopen (primary, initial focus, `Enter`); `Esc` cancels. **[spec write-back: ui-ux-specs 2.5 / 1.11 dialog text]**
- **D-14:** One Core operation, one transaction: Status OPEN, ArchivedDate cleared, LastModifiedDate = today (`TimeProvider`), inserted first in the BACKLOG order, each missing TAG re-created with `TagColors.PickUnused`. The card leaves the list without re-sorting; focus goes to the next card's Reopen button, or to the previous one, or to the filter field when the list is empty.
- **D-15:** Session-history step "Reopen '<Title>'" (Title cut to 39 + "…" above 40, as the other steps), origin page ARCHIVE. Undo restores the exact snapshot (ITEM back to ARCHIVED with its old ArchivedDate and LastModifiedDate, removed from the BACKLOG order, re-created TAGs removed); because that removes TAGs, Undo asks first per *Undo Last Change* 1b(b), naming them ("The TAG(s) '<a>' will be removed."). Redo re-applies with the same re-created colors. Cross-page confirmation 1b(a) comes from the existing metadata. **[spec write-back: system-use-cases *Undo Last Change* verb list adds "Reopen"]**

### Export ARCHIVE (ARCH-07, ARCH-08)
- **D-16 - DOCX library:** `DocumentFormat.OpenXml` (Open XML SDK, MIT, maintained by Microsoft/.NET Foundation), version pinned by the researcher in `Directory.Packages.props`, licence row added to `THIRD-PARTY-LICENSES.txt`. Chosen over extending the hand-written `DocxWriter` (System.IO.Packaging) because the export needs styles, headings, runs with colors and shading, and external hyperlink relationships, and the SDK's `OpenXmlValidator` lets the tests prove the output is schema-valid (Word rejects malformed packages as "unreadable content"). It satisfies the USER's licence rule of Phase 5 D-11 (free, permissive). The Phase 5 `DocxWriter` for the empty note stays as it is. Fallback if research finds a blocker (trim/size, licence of a transitive dependency): the hand-written writer, with a validator-free structural test. **[spec write-back: architectural-decisions 1.2 table row "DOCX generation"]** — **Reversibility:** costly — the DOCX exporter is written against the SDK's object model; switching rewrites the exporter, not its callers.
- **D-17 - Contents walker:** One Core walker over the stored Contents XAML (an XML walk after the §1.4 allowlist check, no FlowDocument, so it runs off the UI thread and in Core tests) emits blocks (paragraph, list item with level and marker) and runs (text, bold, italic, underline, text color, background color, link target). It feeds the JSON `text`, the JSON `html` and the DOCX body (arch §1.4 "the same walker"). **[spec write-back: arch §1.4 "FlowDocument walker" reads "walker over the stored FlowDocument XAML (an XML walk, no FlowDocument is parsed)" — conflict C-3 of 06-RESEARCH.md, wording only]** The existing plain-text derivation for the filter stays as is unless it can share the walker without behavior change.
- **D-18 - JSON format:** UTF-8 without BOM, indented, `System.Text.Json` (BCL, no package). Shape: `{ "format": "Todo2026 archive export", "formatVersion": 1, "exportedAt": "<ISO 8601 with offset>", "from": "yyyy-MM-dd", "to": "yyyy-MM-dd", "itemCount": n, "items": [ { "title", "description", "contents": { "text", "html" }, "tags": [names], "priority": "Highest|High|Medium|Low", "deadline": date|null, "reminder": { "date", "intervalDays": n|null }|null, "links": [ { "caption", "target" } ], "createdDate", "archivedDate", "lastModifiedDate" } ] }`, camelCase, dates `yyyy-MM-dd`, items ArchivedDate desc. No ids, no Status (every ITEM is ARCHIVED). Non-ASCII written unescaped for readability (relaxed encoder; the file is never embedded in HTML). `html`: `<p>` per paragraph, `<br>` for line breaks, `<ul>`/`<ol>`/`<li>` for lists, plus the §1.4 inline set (`<b>`, `<i>`, `<u>`, `<span style="color:…;background-color:…">`, `<a href="…">`), text and attribute values HTML-escaped, targets verbatim. **[spec write-back: architectural-decisions 1.4 block-level tags and the JSON envelope]**
- **D-19 - DOCX layout:** A title paragraph "Todo2026 archive" with "<From> - <To>" under it, then per ITEM (ArchivedDate desc): Title as Heading 1; a compact metadata block in a muted style, one line per set field ("Tags: a, b", "Priority: High", "Deadline: <date>", "Reminder: <date>, every N days", "Created: <date>", "Archived: <date>"), then "Links" with one line per LINK (caption, then the target); then Description; then Contents. Unset fields are omitted. Dates in the USER's short date format. Contents keeps bold, italic, underline, text color, background color (run shading) and links; lists become indented paragraphs with a "•" or "n." prefix (no numbering part). Links (LINK list and embedded): `http`, `https`, `mailto` become clickable hyperlinks; local and managed paths are written as plain text (a managed path resolved to its full path), never as `file:` hyperlinks in a document meant to be shared. No page breaks. **[spec write-back: system-use-cases *Export ARCHIVE* DOCX paragraph, lists and local paths]**
- **D-20 - Export dialog:** heading "Export archive"; From and To as date fields with the existing calendar popup (`DateSelectorView`), pre-filled per spec; format as two radio buttons "JSON - all data, structured" and "DOCX - a document to read"; the checkbox "Delete the exported ITEMs from the system after export"; the count line "<n> ITEM(s) in this range" or "No items in this range."; hints under the fields on the peach pill (§1.11 pattern): "The start date must not be later than the end date." and, for DOCX + delete, "A DOCX file is a document for reading: it does not keep the ITEMs' data in structured form, so that data is lost once the ITEMs are deleted. Choose JSON to keep it." Buttons Cancel and Export (primary, disabled while the range is empty or invalid). `Esc` cancels, `Enter` confirms when Export is enabled. **[spec write-back: ui-ux-specs 1.11 export dialog bullet]**
- **D-21 - Delete confirmation (3b):** opened after Export is confirmed and before Save As. Without managed files: heading "Delete <n> ITEM(s)?", text "After the export, the <n> exported ITEM(s) will be deleted permanently. This cannot be undone.", Cancel / Delete (neutral) — Cancel has the initial focus (destructive, safe answer). With managed files: the managed-files dialog pattern of Delete ITEM, rows "<file name> - <LINK caption>" (each file once), buttons Cancel, "Delete ITEMs and files" (neutral), "Delete ITEMs only" (primary, rightmost, initial focus). Cancel returns to the export dialog with its inputs kept. Managed files still referenced by a non-exported ITEM are never deleted (reuse `ManagedFileReferences`).
- **D-22 - Save As and writing:** `Microsoft.Win32.SaveFileDialog`, filter on the chosen format, suggested name per spec, overwrite prompt on, initial folder = the folder of the last export of this session, else Documents. The file is generated on a background task (the dialog shows "Exporting…" and its buttons are disabled), written to a temporary file in the target folder and then moved over the target (`File.Move(..., overwrite: true)`), so a failure leaves no partial file and an existing file intact (6a). Deletion runs only after the move succeeded, in one transaction, then the managed files, with the existing "files left on disk" notice. Deleting exported ITEMs empties the session history (same clause as Delete ITEM). Export without delete leaves both histories untouched.
- **D-23 - Completion notice:** a non-error notice: title "Export complete", detail "<n> ITEM(s) exported to <full path>." (+ " They were deleted from Todo2026." when deleted). `NotificationCenter` gains an informational kind (calm accent, not the failure style). Failure: "The archive could not be exported", the cause, "Your data is unchanged." **[spec write-back: ui-ux-specs 1.11 notices]**

### Change Data Path (SETT-02, SETT-03, SETT-04)
- **D-24 - UI:** The Data Path becomes an editable text field (full current path shown; empty placeholder "Data Path"), followed by a browse button (`folder-open`, tooltip "Browse", `Microsoft.Win32.OpenFolderDialog`) and the "Change" button; `Enter` in the field triggers Change. While the Data Path is unavailable, the same controls are the recovery path (spec 3b).
- **D-25 - Validation (Core `DataPathChange` service, testable without UI):** (2a) the existing `DataPathValidator` plus `Path.GetFullPath`, creation of a missing folder and a write-and-delete probe; (2b) same as or inside the current Data Path, compared on full paths, case-insensitive, trailing separators ignored; (2c) "contains data of the application" = `Todo2026.db` or a `Files` folder exists in the target; unrelated files in the target do not count and are left alone. A target that is a parent of the current Data Path is allowed. Errors are three-part notices ("The Data Path was not changed", the plain cause, "Your data is unchanged.").
- **D-26 - "No data" (3a):** the current store has no ITEM and no TAG and `Files` holds no file. Then no confirmation and no copy: `settings.yaml` is updated, the empty `Todo2026.db` and empty `Files` folder at the old location are removed best-effort, and the app reloads.
- **D-27 - Move (5, 6, 5a), all-or-nothing:** confirmation dialog "Move data?", text "Todo2026 will move all its data from <old> to <new>." with Cancel / Move (primary). Then a blocking busy overlay "Moving data…": (1) dispose the services and close the `LiteDatabase`; (2) copy `Todo2026.db` (and any LiteDB sidecar file) and the whole `Files` tree to the target, on a background task; (3) verify: same file count and sizes, and the copied store opens; (4) write `settings.yaml` (stored relative when inside the executable folder, else absolute; existing `DataPathResolver` rules); (5) delete the old data (only the app's files: `Todo2026.db`, sidecars, `Files`). A failure in steps 2-4 deletes what was copied to the target, reopens the old store and reloads on the old path ("The data could not be moved", cause, "Your data is unchanged."). A failure in step 5 does not undo the move: the app runs on the new path and a notice lists what was left ("Some files were left in the old folder", the paths, "Your data is in the new folder."). Copy, never `Directory.Move`, so a cross-volume and a same-volume move behave the same. **[spec write-back: system-use-cases *Change Data Path* 6a, old data that cannot be removed]**
- **D-28 - Reload:** an App-level reloader disposes the `ServiceProvider` and the database, re-runs `StartupCoordinator` on the updated `settings.yaml`, rebuilds the composition root and swaps the content of the existing `MainWindow` (same window object: position, size and state are kept), with the SETTINGS PAGE active. A new run starts a new, empty session history, which is exactly the spec's "the move empties the session history". The switch (3b, 7a) uses the same reloader; if the new store cannot be read, the reload degrades to the Data Path unavailable flow of *Start APPLICATION* 3b with the new path kept (spec 7a). — **Reversibility:** costly — the reload becomes the single way the app changes its store at runtime; replacing it with in-place store swapping touches every singleton holding the database.

### Action Registry and keyboard audit (UI-06, UI-07)
- **D-29:** A conformance test parses the tables of `.specs/ui-ux-specs.md` §2 and the `<Action:...>` ids of `.specs/system-use-cases.md` and fails when: a use-case action has no registry row, a registry row has no `ActionRegistry` definition, or shortcut or label differ. The keyboard audit is a checklist per page (BACKLOG, ITEM PAGE both modes, ARCHIVE, SETTINGS, every dialog) run by the extended UIA smoke script plus the USER's hands-off smoke at the end. Known fixes folded in: keyboard access of the Contents color popups (arrow keys among swatches, `Enter` chooses, `Esc` closes; ui-ux-specs 1.11 currently says "mouse-driven (Phase 6 keyboard audit)" **[spec write-back]**), TAG badge and LINK row accessible names, stale UIA child peers of dynamic lists, `Enter` on a color swatch in the TAG dialog (Phase 4 open point; now in the spec: confirms).

### Hardening carried into Phase 6 by earlier decisions
- **D-30:** A last group of plans takes the items earlier phases explicitly deferred to Phase 6 (STATE.md Blockers/Concerns): the oversized first window when the pointer is on the secondary monitor at launch (clamp and re-center on the window's monitor work area after the first DPI change); review items WR-06, IN-06, IN-07 (Phase 2), WR-03, WR-04, IN-01..IN-05 (Phase 4, IN-02 = Unicode format characters in TAG names), IN-01, IN-02, IN-03, IN-06, IN-07, IN-08 (Phase 5); focus leaves a text field when a LINK grip drag starts (so Ctrl+Z goes to the move); `In-Reply-To` / `References` copied into the `.eml`; the WPF tests that depend on OS foreground state are made independent of it. Two open questions are closed here: IN-04 `.lnk`: a shortcut keeps the executable-type confirmation and then opens through the shell (ShellExecute resolves it) instead of failing; SC-10 (fuzzy scoring per field) stays as built and documented in arch §1.4a. These plans run after the feature plans and before the final audit; the planner may drop an item whose fix would stale a feature verification, listing it as deferred.

### Claude's Discretion
- Exact icons within Heroicons v2.2.0 outline (pinned as in plan 04-04), spacing, wording polish of hints that the specs do not fix, the internal split of Core services (one `ArchiveService` vs. methods on existing services), the busy-overlay look, and how the smoke scripts are organized.

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Use cases (acceptance criteria)
- `.specs/system-use-cases.md` §4 — Show ARCHIVE PAGE, Open ITEM for Viewing, Reopen ITEM, Filter ARCHIVE, Export ARCHIVE
- `.specs/system-use-cases.md` §5 — Show SETTINGS PAGE, Change Data Path (2a-2c, 3a, 3b, 4a, 5a, 7a), Edit TAG and Delete TAG (archived ITEMs, neutral color)
- `.specs/system-use-cases.md` §1 — Start APPLICATION (3b unavailable flow, reused by 7a), Undo Last Change / Redo Last Undone Change (Reopen step, 1b confirmations, emptying rules)
- `.specs/system-use-cases.md` §2 — Filter BACKLOG (rules reused by Filter ARCHIVE), Delete or Archive ITEM 3a (deletion and managed files reused by Export 6b)
- `.specs/system-use-cases.md` §3 — Close ITEM PAGE, Open LINK (read-only mode)

### UI
- `.specs/ui-ux-specs.md` §1.11 — page composition, dialogs, notices, read-only Links rules
- `.specs/ui-ux-specs.md` §2 — full Action Registry (§2.1 Undo/Redo and confirmation, §2.2 Dashboard, §2.5 Archive, §2.6 Settings); the whole section is audited by D-29

### Architecture and data
- `.specs/architectural-decisions.md` §1.2 — stack; DOCX library to be selected (D-16)
- `.specs/architectural-decisions.md` §1.3 — MVVM, services, key bindings only from the registry, `TimeProvider`
- `.specs/architectural-decisions.md` §1.4 — storage, Data Path, `settings.yaml`, atomic move, Contents format, JSON `text`/`html`, the shared walker
- `.specs/architectural-decisions.md` §1.4a — fuzzy matching contract (reused by the ARCHIVE filter)
- `.specs/architectural-decisions.md` §1.5 — opening targets (read-only page)
- `.specs/entity-model.md` — ITEM fields and dates (ArchivedDate, LastModifiedDate on Reopen), Status transitions, ARCHIVE definition
- `.specs/requirements.md` — ARCH-01..08, SETT-02..04, UI-06, UI-07

### Prior phase context
- `.planning/phases/05-links-windows-integration/05-CONTEXT.md` — D-01..D-04 target opening policy, D-03 click rules in read-only mode, D-11 licence rule for packages, D-12 hand-written `DocxWriter`
- `.planning/STATE.md` — Blockers/Concerns: the items D-30 folds in
- `.planning/phases/05-links-windows-integration/05-REVIEW-DISPOSITION.md` — Phase 5 items deferred to Phase 6

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `ArchivePageViewModel` / `ArchivePageView`: a stub holding only the Undo/Redo pair; Phase 6 fills it.
- `BacklogCardView`, card and badge styles (`Card.xaml`, `TagBadge.xaml`), `TagBadgeViewModel`, `TagBrushConverters`, `TagContrast`: card and badge rendering for D-03, D-04.
- `BacklogPageViewModel.Filter.cs`, `Core/Search` (`BacklogFilter`, `FilterQuery`, `FuzzyScorer`, `SearchableItem`), `TagSuggestions`, `TagSuggestionPopup`: filter and suggestions for D-07.
- `ConfirmationDialogViewModel`, `DeleteItemFilesDialogViewModel`, `DialogHost`, `DialogOverlay`: Reopen, export-delete and move confirmations.
- `DateSelectorView`: calendar popup for the export dates.
- `ChangeHistory`, `HistoryStep`, `HistoryConfirmation`, `StepNames`, `SessionHistoryCommands`: the Reopen step and its confirmations.
- `TagColors.PickUnused`, `TagService`: TAG re-creation on Reopen.
- `ManagedFileStore.DeleteFiles`, `ManagedFileReferences`, the "files left on disk" notice of Delete ITEM: export with delete.
- `Core/Contents/ContentsXaml.cs` (allowlist and plain-text walk): base of the D-17 walker.
- `Services/Links/DocxWriter.cs`: stays for "New document"; not the export writer.
- `Core/Settings` (`DataPathValidator`, `DataPathResolver`, `SettingsFile`, `SettingsLocator`), `StartupCoordinator`, `StoreFile` (`Todo2026.db`): Change Data Path and the reload.
- `ItemPageViewModel` (partials) and `LinksView`: already mode-aware for Links (Phase 5); add the Viewing mode.
- `ActionRegistry`, `ActionKeyBindings`: the registry audited by D-29.
- `scripts/smoke-phase1.ps1`, `scripts/verify.ps1`: smoke and verification harness to extend.

### Established Patterns
- `CompositionRoot.Build(StartupResult)` registers the `LiteDatabase` and every store-dependent service as singletons only when the store is ready; page factories use `ActivatorUtilities`. D-28 reloads by rebuilding this root.
- `DataStore.InTransaction` is synchronous and per thread: Reopen and export-delete run inside it with materialized queries.
- Failure notices are three-part (`NotificationCenter.ShowError`); there is no informational notice yet (D-23 adds one).
- Executors work in worktrees with the wave-merge routine recorded in STATE.md (clear the line-ending-only `.claude/settings.local.json`, `worktree.cleanup-wave`, `scripts/verify.ps1` on main).

### Integration Points
- `CompositionRoot` page factory: the ARCHIVE entry gets real content; the ITEM PAGE factory takes the mode.
- `PageNavigator` / `DashboardViewModel`: open the ITEM PAGE from the ARCHIVE and return to it on Close.
- `App.xaml.cs` (`ShowMain`, disposal of services and database): home of the D-28 reloader.
- `Directory.Packages.props` and `THIRD-PARTY-LICENSES.txt`: the D-16 package.

</code_context>

<specifics>
## Specific Ideas

- The USER prefers minimal interruptions: hands-off smoke and UAT happen once, at the end of the phase, on the published build.
- Every package must be free and permissively licensed, with its licence recorded (Phase 5 D-11).
- Spec write-backs collected during the phase (marked above, plus anything executors list in their SUMMARYs) are presented to the USER as one batch of diffs at the end of the phase, as in Phases 4 and 5.

</specifics>

<deferred>
## Deferred Ideas

- Import of an exported JSON file (the spec names it as a possible future version).
- App-level PIN/password lock (architectural-decisions 1.6, out of scope).

</deferred>

---

*Phase: 06-archive-settings-completion*
*Context gathered: 2026-11-27*
