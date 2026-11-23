# Phase 5: LINKs & Windows Integration - Context

**Gathered:** 2026-11-23
**Status:** Ready for planning (D-01..D-04 confirmed by the USER and written to the specs on 2026-11-23; D-11 has the USER's constraints, see it)

<domain>
## Phase Boundary

The USER attaches files, folders, web pages and Outlook emails to an ITEM by drag and drop or by hand (or creates a new Word note), manages the LINKs (edit, remove, reorder) and opens any LINK or embedded link with one click. Requirements: ITEM-11..ITEM-20, BKLG-08, INTEG-01, INTEG-02 (ROADMAP Phase 5, five success criteria).

In scope: the Links control on the ITEM PAGE (Add LINK manual and drag and drop, Create FILE and add LINK, Edit, Remove, Order, Open), managed LINK files under `Files\<YYYY>\<MM>\` with their staging and deletion at Save, Close-Discard and Delete ITEM, opening embedded links of the Contents, and the security prerequisites listed in D-15.

Out of scope (own phase or deferred): ARCHIVE PAGE and read-only page mode wiring (Phase 6; only keep the Links code mode-aware), DOCX/JSON export (Phase 6), Change Data Path (Phase 6), fetching web page titles over the network, drops anywhere but the Links control.

</domain>

<decisions>
## Implementation Decisions

Decided autonomously on 2026-11-23 under the USER's standing instruction (act as expert architect, senior developer and UI designer; ask only when strictly necessary). **D-01..D-04 were confirmed by the USER on 2026-11-23 and are recorded in the specs** (system-use-cases 1.57, ui-ux-specs 1.22, entity-model 1.6, architectural-decisions 1.15); D-11 carries the USER's answer. Everything else follows the specs as written.

### Opening targets: safety policy (INTEG-01, ITEM-18; 04-REVIEW WR-02, 04-SECURITY R-2) - CONFIRMED BY THE USER 2026-11-23
- **D-01:** One `TargetOpener` (App service behind an interface, so tests never launch anything) classifies a stored target and launches only what passes. Classification: a string with an absolute-URI scheme of two or more letters is a URL; `file:` URIs become local paths; drive-letter, UNC (`\\server\share`) and rooted paths are local; anything else is a relative managed path. **URLs open only with scheme `http`, `https` or `mailto`**; every other scheme (`javascript:`, `ms-msdt:`, `search-ms:`, `vbscript:`, custom protocol handlers, ...) is refused with a notice and nothing is launched. A local file or folder must exist, otherwise the spec's alternate flow 2a applies. A relative target is resolved against the Data Path and must stay inside `<DataPath>\Files\` after `Path.GetFullPath`; otherwise it is refused (a tampered store must not reach `..\..\Windows\...`). Files of a type that runs code (.exe .com .bat .cmd .ps1 .vbs .vbe .js .jse .wsf .wsh .msi .msp .scr .hta .cpl .lnk .reg .jar .msix .appx; one list in one class) are not blocked but ask for confirmation first ("Open this file?", the file name, Cancel / Open). Folders open through the shell's default handler, files through their association, no application is hardcoded. — **Reversibility:** reversible — the policy lives in one class and one list; the alternatives (block executables outright, allow everything) change one branch.
- **D-02:** The same classification is the validation of the link dialog (embedded link of Phase 4 and the Links dialog of this phase), replacing the Phase 4 `Uri.TryCreate(RelativeOrAbsolute)` rule: hint "Enter a file path or an http, https or mailto address." Storage stays verbatim (the spec never verifies existence or reachability); the open-time check of D-01 is authoritative because stored data can be replaced. — **Reversibility:** reversible.
- **D-03 (SC-3, confirmed):** Embedded links in the **editable** Contents open with **Ctrl+Click**; a plain click places the caret (the editor's own meaning; Word's convention). While Ctrl is held over an embedded link the pointer is the hand cursor; every embedded link carries the tooltip "Ctrl+Click to open". In read-only mode a plain click opens. LINK captions in the Links list open with a plain click. The opener must read `Hyperlink.NavigateUri.OriginalString` (targets are stored verbatim). Alternative considered: plain click always opens; rejected because it makes placing the caret inside a link caption, and editing its text, impractical. — **Reversibility:** reversible.
- **D-04:** Opening is a page command, available in both page modes, that changes no ITEM field and is never a history step (spec *Open LINK*). Every failure (missing target, no association, launch failure, refused scheme or path) is a three-part notice in the established style ("The link could not be opened", the plain cause, "Your data is unchanged."). Launching uses `ProcessStartInfo { UseShellExecute = true }`; Win32 error 1155 (no association) and not-found map to the spec's alternate flows 3a / 2a. The draft is never touched.

### The Links control and list (ITEM-11, ITEM-15, ITEM-16, ITEM-17)
- **D-05:** The Links control closes the ITEM PAGE column (Title, Description, Tags, Contents, Links; ui-ux-specs 1.11). Each row: grip handle (left), a kind icon, the caption as the clickable text, a circular small pencil (`EditItem.EditLink`, also Ctrl+Click on the row per the registry) and a circular small "x" (`EditItem.RemoveLink`), in the established small-button style (28 DIP, tag-bar x look). Below the list: secondary buttons "Add link" and "New document". The list scrolls. In read-only mode only opening is enabled.
- **D-06:** Kind icons (Heroicons v2.2.0 outline, pinned tag URL and recorded SHA-256 exactly as plan 04-04 did): web address -> globe, folder -> folder, file -> document, `email-` managed file -> envelope, `note-` managed file -> document-text. The kind is derived from the target text without touching the disk during layout (extension-less or trailing separator -> folder; the spec never verifies existence). Exact heuristic and glyph choice are Claude's discretion.
- **D-07:** Reordering reuses the existing reorder pattern (`CardReorderController`, `TagReorderController`, `DragAdorner`, `InsertionSlot`): vertical list, dimmed source, translucent copy, 2 DIP accent line, `Esc` cancels and is consumed, a dialog, Undo or Redo cancels with no change; drop at the current position changes nothing and does not mark the draft.
- **D-08:** Page-history step names for the Links list use the term LINK so they never collide with the embedded-link steps of Phase 4 ("Set link", "Edit link"): "Add LINK '<caption>'", "Edit LINK '<caption>'", "Remove LINK '<caption>'", "Move LINK '<caption>'" (caption cut to 39 characters like the others). *Create FILE and add LINK* empties the page history (spec, success criterion 3), so it has no step.

### Drag and drop (ITEM-12, ITEM-13, INTEG-02)
- **D-09:** Only the Links control accepts drops. Detection order: (1) an Outlook mail item (virtual file group with `FileContents`), (2) exactly one file-drop path (file or folder; an `.eml` or `.msg` file from Explorer is a file, as the spec says), (3) a URL (`UniformResourceLocatorW` / `UniformResourceLocator` / `text/x-moz-url`, or text that is an http(s) address). Anything else, or more than one item, is rejected with a notice ("That item cannot be added as a LINK", "Drop one file, folder, web address or email at a time.", "Your data is unchanged."). Caption defaults as in the spec; the page title of a URL is taken only from what the drag source supplies (browsers often send title and URL): **no network access is ever made to fetch a title** (offline by constraint, architectural-decisions 1.2); otherwise the URL is the caption.
- **D-10:** Drag-over feedback: an acceptable single item shows an accent 2 DIP border and a pale blue fill on the Links control and the Copy cursor; anything else shows the None cursor and no highlight. The link dialog opens with the Target read-only and only the Caption editable (spec). Cancel or dismiss leaves no `.eml` copy.
- **D-11 - USER's answer 2026-11-23:** (1) the USER has **no Outlook license on this machine**, so nothing can be tried against a real Outlook here: do the best effort with synthetic fixtures (real `.msg` files are obtainable from the library's own test data or can be built; the drag data object is simulated behind a seam) and say plainly in the plan and the UAT that the real-Outlook drag is unverified; (2) **every library installed must be free to use** (permissive open-source license such as MIT, Apache-2.0 or BSD; no paid, trial or restrictively licensed component, and the license is recorded next to the package in the plan and the phase write-back); (3) the USER knows that dragging mails from the **new Outlook** (to Word) failed before and kept using classic Outlook, so the researcher must find out what the new Outlook actually puts on the drag data object (virtual `.msg` or `.eml` file, HTML, plain text, nothing) and whether any free library handles it; where nothing usable arrives, flow 5a ("message format cannot be converted") with a clear notice, never a crash or a partial `.eml`. The USER's answer lets the plan add a package that passes (2) without a further question; the spec record (architectural-decisions 1.5) goes into the phase write-back list. Original analysis: The Outlook email -> `.eml` conversion needs a library the specs do not fix (STATE.md concern "Libraries not fixed by the specs"). Classic Outlook delivers the dragged mail as a virtual `.msg` file (`FileGroupDescriptorW`, `FileContents` as `IStorage`); Outlook's own `SaveAs` has no EML format. Research must evaluate, first, reading the `.msg` with MsgReader and writing RFC 822 with MimeKit (both MIT; this adds NuGet packages, so supply-chain rows and an offline-feed check apply, and `Directory.Packages.props` is the only place for versions), against any no-package alternative, and must verify on the USER's real Outlook (classic or "new Outlook": the new one may deliver no usable data, which is the spec's flow 5a "message format cannot be converted"). **No package is added until the researcher's recommendation is confirmed by the USER and recorded in architectural-decisions 1.5** (CLAUDE.md spec-first rule). The `.eml` is created only after the dialog is confirmed and the Caption validated (spec).
- **D-12:** `.docx` creation needs **no package**: write the minimal valid empty Open XML package with `System.IO.Packaging` (in the base class library of the WPF target), content types plus one main document part with an empty body; a test checks the package structure and the USER opens it in Word during UAT. Check the `.docx` association before creating anything (spec step 4; `AssocQueryString`), through a seam. Phase 6's DOCX export library is a separate decision and must not be pre-empted here. Names: `note-<yyyyMMdd-HHmmss>-<slug>.docx` and `email-<yyyyMMdd-HHmmss>-<slug>.eml`, slug = lowercase ASCII-folded caption or subject, hyphens, at most 40 characters, numeric suffix on collision, in `Files\<YYYY>\<MM>\` created on demand under the Data Path.

### Managed files and persistence (ITEM-16, ITEM-19, ITEM-20, BKLG-08)
- **D-13:** The page draft tracks two sets: files created in this draft session since the last save (deleted on Discard) and managed files of removed LINKs staged for deletion (deleted on Save). Save writes the ITEM first (one LiteDB transaction), then deletes the staged files; a file that cannot be deleted is reported in a notice and never fails or rolls back the save. Remove LINK of a managed file asks "also delete the file on Save" or keep it (spec). Delete ITEM with managed files offers "Delete ITEM and files", "Delete ITEM only" and "Cancel", deletes the record first and the files best effort, and reports files left on disk. Archiving never deletes files. Orphans after a crash are accepted (cleaning is out of scope in the specs).
- **D-14:** Links join `ItemDraft` with sequence equality (the Phase 3 comment says so), and `ItemEditService.Save` writes Title, Description, Contents, Tags, Priority, Deadline, Reminder **and Links** in the one transaction, with the same duplicate-free-input validation style as Tags (caption and target not blank).

### Security prerequisites carried from Phase 4 (04-SECURITY R-1, R-4)
- **D-15:** Plan 05-01 (first wave, test first) hardens the stored-Contents allowlist before any link becomes active: a per-element attribute **value** allowlist (`Foreground` / `Background` only `#RGB`, `#AARRGGBB` or a named color; `FontFamily`, `Command` and every other attribute of unknown meaning refused), the reject corpus extended with the auditor's probes (`ContextColor http://...`, UNC and http `FontFamily`, `Hyperlink Command=...`), the misleading header comment of `ContentsXaml.cs` corrected, and `ItemEditService.Save` validating Contents too (R-4). Rationale: the auditor reproduced an outbound request and a UI hang from a stored `ContextColor` value; Phase 5 adds the first features that make stored Contents more important (Ctrl+Click opening). — **Reversibility:** reversible.
- **D-16:** No regression baseline smoke run is requested from the USER at the start of the phase: the end-of-phase hands-off run of `scripts/smoke-phase1.ps1 -Scenario All` covers the 18 existing scenarios plus the new Links scenario, so the USER is asked once. The Links smoke scenario covers add, edit, remove and reorder by real input and the refused-open notice for a missing file; it never launches an external application. Real drops from Explorer, a browser and Outlook, and opening a URL, a folder and a file, are human-check items for UAT (collected end of phase, as in Phase 4).

### Claude's Discretion
- Exact kind-icon heuristic and glyph mapping (D-06), the executable-type list contents (D-01), notice wording beyond the patterns above, the seams' names (`ITargetLauncher`, `IManagedFileStore`, `IFileAssociation`), the slug algorithm details (D-12), and how the Links control is split into view and view model.
- Whether Open runs on the UI thread (ShellExecute returns quickly) or on a worker, provided the draft is never touched and errors are marshalled back.

### Spec changes (P1-P5 applied after the USER's confirmation; the rest waits for the end-of-phase write-back list)
- **P1 (APPLIED 2026-11-23, system-use-cases 1.57) `system-use-cases.md` *Open LINK*:** add alternate flows "3c. The Target is a URL whose scheme is not http, https or mailto, or a relative target that resolves outside the managed files folder: the SYSTEM displays an error notification and aborts the operation." and "3d. The target is a file of a type that can run code (for example .exe, .bat, .cmd, .ps1, .vbs, .js, .msi, .scr, .lnk): the SYSTEM asks for confirmation, naming the file; if the USER cancels, nothing is launched." Add to Additional Information: "A relative Target is resolved against the Data Path and must stay inside its `Files` folder."
- **P2 (APPLIED 2026-11-23) same file, *Add LINK (Manual)*, *Edit LINK*, *Edit ITEM Contents* (embedded link dialog):** replace "The SYSTEM does not verify that a local path exists or that a URL is reachable or well-formed" by "... exists or that a URL is reachable; the only rule applied to a URL is its scheme: http, https or mailto" and add the dialog hint to the alternate flows (a Target that is neither a local path nor such a URL keeps the dialog open).
- **P3 (the `EditItem.OpenLink` row APPLIED 2026-11-23, ui-ux-specs 1.22; the step names of D-08 and the Links layout of D-05 stay in the phase write-back list) `ui-ux-specs.md` 2.4 `EditItem.OpenLink`:** trigger becomes "Click on the caption of a LINK in the Links list. On an embedded link in the Contents: Ctrl+Click while the Contents are editable (a plain click places the caret; the pointer is a hand and the tooltip reads "Ctrl+Click to open"), a plain click in read-only mode." Also the page-history step names of D-08 in 2.1, and the Links control layout of D-05 in 1.11.
- **P4 (first sentence APPLIED 2026-11-23, architectural-decisions 1.15; the library line goes into the phase write-back list) `architectural-decisions.md` 1.5:** add "Targets are opened only after a scheme and path check (see *Open LINK*)" and, after the USER confirms D-11, the e-mail conversion library.
- **P5 (APPLIED 2026-11-23, entity-model 1.6) `entity-model.md` 2.3 LINK:** Target rule gains "A URL Target uses the scheme http, https or mailto."

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Specs (source of truth; `.specs/` is never edited without the USER's confirmation)
- `.specs/system-use-cases.md` - *Add LINK to ITEM (Manual)*, *Add LINK to ITEM (Drag and Drop)*, *Create FILE and add LINK*, *Edit LINK*, *Remove LINK from ITEM*, *Order LINKS, Manual Ordering*, *Open LINK*, *Save ITEM* (3a), *Close ITEM PAGE* (2b.3, 2b.3a), *Delete or Archive ITEM* (Delete with managed files, 3a.2-3a.5, 3a.3a), and §3 shared behavior ("Managed LINK files", page mode)
- `.specs/ui-ux-specs.md` 1.7, 1.10, 1.11 (ITEM PAGE column, dialogs, failure notices), 2.1 (page-history names), 2.4 (rows EditItem.AddLink / EditLink / RemoveLink / MoveLink / OpenLink)
- `.specs/architectural-decisions.md` 1.2 (stack, offline), 1.4 (storage, Data Path, managed files), 1.5 (system integration)
- `.specs/entity-model.md` 2.3 LINK
- `.specs/requirements.md`, `.planning/REQUIREMENTS.md` (ITEM-11..20, BKLG-08, INTEG-01, INTEG-02), `.planning/ROADMAP.md` Phase 5

### Phase 4 results this phase builds on
- `.planning/phases/04-rich-contents-tags-filter/04-SECURITY.md` - R-1 (attribute values), R-2 (link targets), R-4 (Save does not validate Contents)
- `.planning/phases/04-rich-contents-tags-filter/04-REVIEW.md` and `04-REVIEW-DISPOSITION.md` - WR-02 gate, WR-01
- `.planning/phases/04-rich-contents-tags-filter/04-VERIFICATION.md`, `04-UAT.md`, `04-11-SUMMARY.md` (smoke helpers and findings), `04-08-SUMMARY.md` (link dialog, ContentsLinks, SC-3)
- `.planning/STATE.md` - concerns and Phase 6 hardening list

### Process
- `.planning/phases/04-rich-contents-tags-filter/04-04-SUMMARY.md` and `src/Todo2026.App/Resources/Tokens/Icons.README.md` - how icons are pinned (tag URL plus SHA-256)

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `Core/Domain/Link.cs` (Caption, Target) and `Item.Links`: the domain shape exists; `ItemDraft` and `ItemEditService.Save` do not carry Links yet (comment in `ItemDraft.cs`).
- `App/ViewModels/Dialogs/LinkDialogViewModel.cs` + `Views/Dialogs/LinkDialogView.xaml`: the link dialog (480 DIP, Caption and "File path or URL", "Set link"); needs a read-only-Target mode and the D-02 validation.
- `App/Services/ContentsLinks.cs` (FindLink, CaptionOf, TargetOf, Insert, Replace) and `Views/ContentsEditorView.xaml(.cs)`: embedded links, `IsDocumentEnabled=False`; Ctrl+Click hit-testing goes here.
- `App/Views/Reorder/` (`CardReorderController`, `TagReorderController`, `DragAdorner`, `InsertionSlot`, `TagSlot`): the drag pattern for D-07.
- `Core/Settings/DataPathResolver.cs`, `DataStore.InTransaction`, the failure-notice helper `StoreFailure.Describe`, the dialog host (`DialogOverlay`) and the confirmation dialog: managed-file paths, atomic Save, notices, confirmations.
- `Core/Contents/ContentsXaml.cs` (allowlist, `TryValidate`) and its reject corpus tests: D-15.
- `Core/Actions/ActionRegistry.cs`: only `EditItem.EditContent:EditLink` exists; rows for AddLink (Manual, CreateAndLink), EditLink, RemoveLink, MoveLink and OpenLink must be added with the conformance tests (`ActionRegistryConformanceTests`, `Phase4ActionRowsTests` pattern).
- Tests: `WpfTestHost`, `BacklogFixture`, `ToolbarHost`/`PageHost` patterns; `scripts/smoke-phase1.ps1` helpers (`Assert-Foreground`, `Assert-PointReachable`, sandboxes).

### Established Patterns
- Pure Core logic with tests first; App seams behind interfaces so tests never touch the clipboard, the shell or the network.
- Spec write-backs are collected in the plan SUMMARY and applied only after the USER confirms the list (versions bumped per file).
- Three-part failure notices; small circular icon buttons; tokens only (no literals in XAML; `DesignTokenTests` pins `Tokens.xaml`).
- Hands-off real-input smoke scenarios in sandboxes; the authoritative run and the visual checks are the USER's, collected at the end of the phase.

### Integration Points
- ITEM PAGE column (`ItemPageView.xaml`, `ItemPageViewModel*.cs`), page history (`History`), Save/Close flows (`ItemPageViewModel.cs`, `.Close.cs`), `ItemEditService`, BACKLOG delete flow for BKLG-08 (`BacklogPageViewModel`), `ContentsEditorView` for Ctrl+Click.

</code_context>

<specifics>
## Specific Ideas

- The USER's machine has the secondary 4K monitor issue (first window oversized when the pointer is on it at launch): smoke and UAT launch with the pointer on the primary monitor.
- No Outlook is installed on the USER's machine: the real-Outlook drag cannot be a UAT item here. It stays an explicit "unverified" caveat in the summary; the USER used classic Outlook in the past and the new Outlook's drag has been unreliable.

</specifics>

<deferred>
## Deferred Ideas

- Fetching a page title or favicon over the network for dropped URLs (offline constraint).
- A "clean up orphaned files" action (spec: out of scope unless requested).
- Dropping several items at once as several LINKs, drops anywhere on the ITEM PAGE, an existence indicator on LINK rows (spec: the SYSTEM never verifies existence).
- Phase 6 hardening list unchanged (see STATE.md): WR-03, WR-04, IN-01..IN-05, IN-02, UIA names, keyboard access of colour popups, SC-10.

### Reviewed Todos (not folded)
None - no pending todos matched this phase.

</deferred>

---

*Phase: 05-links-windows-integration*
*Context gathered: 2026-11-23*
