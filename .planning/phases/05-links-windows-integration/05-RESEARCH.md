# Phase 5: LINKs & Windows Integration - Research

**Researched:** 2026-11-23
**Domain:** WPF (net10.0-windows) shell integration: OLE drag and drop (Explorer, browsers, Outlook), MSG to EML conversion, safe launching of targets, managed files, rich-text hit-testing
**Confidence:** MEDIUM overall. HIGH for everything proven by a probe in this session (marked VERIFIED); LOW for everything about the real Outlook (classic or new) and real browsers, which could not be exercised (marked SOURCE-CLAIM or UNVERIFIED).

> Evidence labels used below (as requested): **VERIFIED** = compiled and run in a probe on this machine, or read in a file this session; **SOURCE-CLAIM** = stated by a cited document, forum or source file, not reproduced here; **UNVERIFIED** = assumption or memory, listed again in the Assumptions Log. Scratch probes live in `C:\Users\chris\AppData\Local\Temp\claude\3264a922e07c5f74\006a6a5f-3157-4c88-ac80-ad47d5bb31d5\scratchpad\p5\` (msgprobe, dragprobe, convsamples, shellprobe, wpfprobe, xamlattrs, classify, analyzer-check); nothing in the repo was changed.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

Decided autonomously on 2026-11-23 under the USER's standing instruction (act as expert architect, senior developer and UI designer; ask only when strictly necessary). **D-01..D-04 were confirmed by the USER on 2026-11-23 and are recorded in the specs** (system-use-cases 1.57, ui-ux-specs 1.22, entity-model 1.6, architectural-decisions 1.15); D-11 carries the USER's answer. Everything else follows the specs as written.

#### Opening targets: safety policy (INTEG-01, ITEM-18; 04-REVIEW WR-02, 04-SECURITY R-2) - CONFIRMED BY THE USER 2026-11-23
- **D-01:** One `TargetOpener` (App service behind an interface, so tests never launch anything) classifies a stored target and launches only what passes. Classification: a string with an absolute-URI scheme of two or more letters is a URL; `file:` URIs become local paths; drive-letter, UNC (`\\server\share`) and rooted paths are local; anything else is a relative managed path. **URLs open only with scheme `http`, `https` or `mailto`**; every other scheme (`javascript:`, `ms-msdt:`, `search-ms:`, `vbscript:`, custom protocol handlers, ...) is refused with a notice and nothing is launched. A local file or folder must exist, otherwise the spec's alternate flow 2a applies. A relative target is resolved against the Data Path and must stay inside `<DataPath>\Files\` after `Path.GetFullPath`; otherwise it is refused (a tampered store must not reach `..\..\Windows\...`). Files of a type that runs code (.exe .com .bat .cmd .ps1 .vbs .vbe .js .jse .wsf .wsh .msi .msp .scr .hta .cpl .lnk .reg .jar .msix .appx; one list in one class) are not blocked but ask for confirmation first ("Open this file?", the file name, Cancel / Open). Folders open through the shell's default handler, files through their association, no application is hardcoded. — **Reversibility:** reversible — the policy lives in one class and one list; the alternatives (block executables outright, allow everything) change one branch.
- **D-02:** The same classification is the validation of the link dialog (embedded link of Phase 4 and the Links dialog of this phase), replacing the Phase 4 `Uri.TryCreate(RelativeOrAbsolute)` rule: hint "Enter a file path or an http, https or mailto address." Storage stays verbatim (the spec never verifies existence or reachability); the open-time check of D-01 is authoritative because stored data can be replaced. — **Reversibility:** reversible.
- **D-03 (SC-3, confirmed):** Embedded links in the **editable** Contents open with **Ctrl+Click**; a plain click places the caret (the editor's own meaning; Word's convention). While Ctrl is held over an embedded link the pointer is the hand cursor; every embedded link carries the tooltip "Ctrl+Click to open". In read-only mode a plain click opens. LINK captions in the Links list open with a plain click. The opener must read `Hyperlink.NavigateUri.OriginalString` (targets are stored verbatim). Alternative considered: plain click always opens; rejected because it makes placing the caret inside a link caption, and editing its text, impractical. — **Reversibility:** reversible.
- **D-04:** Opening is a page command, available in both page modes, that changes no ITEM field and is never a history step (spec *Open LINK*). Every failure (missing target, no association, launch failure, refused scheme or path) is a three-part notice in the established style ("The link could not be opened", the plain cause, "Your data is unchanged."). Launching uses `ProcessStartInfo { UseShellExecute = true }`; Win32 error 1155 (no association) and not-found map to the spec's alternate flows 3a / 2a. The draft is never touched.

#### The Links control and list (ITEM-11, ITEM-15, ITEM-16, ITEM-17)
- **D-05:** The Links control closes the ITEM PAGE column (Title, Description, Tags, Contents, Links; ui-ux-specs 1.11). Each row: grip handle (left), a kind icon, the caption as the clickable text, a circular small pencil (`EditItem.EditLink`, also Ctrl+Click on the row per the registry) and a circular small "x" (`EditItem.RemoveLink`), in the established small-button style (28 DIP, tag-bar x look). Below the list: secondary buttons "Add link" and "New document". The list scrolls. In read-only mode only opening is enabled.
- **D-06:** Kind icons (Heroicons v2.2.0 outline, pinned tag URL and recorded SHA-256 exactly as plan 04-04 did): web address -> globe, folder -> folder, file -> document, `email-` managed file -> envelope, `note-` managed file -> document-text. The kind is derived from the target text without touching the disk during layout (extension-less or trailing separator -> folder; the spec never verifies existence). Exact heuristic and glyph choice are Claude's discretion.
- **D-07:** Reordering reuses the existing reorder pattern (`CardReorderController`, `TagReorderController`, `DragAdorner`, `InsertionSlot`): vertical list, dimmed source, translucent copy, 2 DIP accent line, `Esc` cancels and is consumed, a dialog, Undo or Redo cancels with no change; drop at the current position changes nothing and does not mark the draft.
- **D-08:** Page-history step names for the Links list use the term LINK so they never collide with the embedded-link steps of Phase 4 ("Set link", "Edit link"): "Add LINK '<caption>'", "Edit LINK '<caption>'", "Remove LINK '<caption>'", "Move LINK '<caption>'" (caption cut to 39 characters like the others). *Create FILE and add LINK* empties the page history (spec, success criterion 3), so it has no step.

#### Drag and drop (ITEM-12, ITEM-13, INTEG-02)
- **D-09:** Only the Links control accepts drops. Detection order: (1) an Outlook mail item (virtual file group with `FileContents`), (2) exactly one file-drop path (file or folder; an `.eml` or `.msg` file from Explorer is a file, as the spec says), (3) a URL (`UniformResourceLocatorW` / `UniformResourceLocator` / `text/x-moz-url`, or text that is an http(s) address). Anything else, or more than one item, is rejected with a notice ("That item cannot be added as a LINK", "Drop one file, folder, web address or email at a time.", "Your data is unchanged."). Caption defaults as in the spec; the page title of a URL is taken only from what the drag source supplies (browsers often send title and URL): **no network access is ever made to fetch a title** (offline by constraint, architectural-decisions 1.2); otherwise the URL is the caption.
- **D-10:** Drag-over feedback: an acceptable single item shows an accent 2 DIP border and a pale blue fill on the Links control and the Copy cursor; anything else shows the None cursor and no highlight. The link dialog opens with the Target read-only and only the Caption editable (spec). Cancel or dismiss leaves no `.eml` copy.
- **D-11 - USER's answer 2026-11-23:** (1) the USER has **no Outlook license on this machine**, so nothing can be tried against a real Outlook here: do the best effort with synthetic fixtures (real `.msg` files are obtainable from the library's own test data or can be built; the drag data object is simulated behind a seam) and say plainly in the plan and the UAT that the real-Outlook drag is unverified; (2) **every library installed must be free to use** (permissive open-source license such as MIT, Apache-2.0 or BSD; no paid, trial or restrictively licensed component, and the license is recorded next to the package in the plan and the phase write-back); (3) the USER knows that dragging mails from the **new Outlook** (to Word) failed before and kept using classic Outlook, so the researcher must find out what the new Outlook actually puts on the drag data object (virtual `.msg` or `.eml` file, HTML, plain text, nothing) and whether any free library handles it; where nothing usable arrives, flow 5a ("message format cannot be converted") with a clear notice, never a crash or a partial `.eml`. The USER's answer lets the plan add a package that passes (2) without a further question; the spec record (architectural-decisions 1.5) goes into the phase write-back list. Original analysis: The Outlook email -> `.eml` conversion needs a library the specs do not fix (STATE.md concern "Libraries not fixed by the specs"). Classic Outlook delivers the dragged mail as a virtual `.msg` file (`FileGroupDescriptorW`, `FileContents` as `IStorage`); Outlook's own `SaveAs` has no EML format. Research must evaluate, first, reading the `.msg` with MsgReader and writing RFC 822 with MimeKit (both MIT; this adds NuGet packages, so supply-chain rows and an offline-feed check apply, and `Directory.Packages.props` is the only place for versions), against any no-package alternative, and must verify on the USER's real Outlook (classic or "new Outlook": the new one may deliver no usable data, which is the spec's flow 5a "message format cannot be converted"). **No package is added until the researcher's recommendation is confirmed by the USER and recorded in architectural-decisions 1.5** (CLAUDE.md spec-first rule). The `.eml` is created only after the dialog is confirmed and the Caption validated (spec).
- **D-12:** `.docx` creation needs **no package**: write the minimal valid empty Open XML package with `System.IO.Packaging` (in the base class library of the WPF target), content types plus one main document part with an empty body; a test checks the package structure and the USER opens it in Word during UAT. Check the `.docx` association before creating anything (spec step 4; `AssocQueryString`), through a seam. Phase 6's DOCX export library is a separate decision and must not be pre-empted here. Names: `note-<yyyyMMdd-HHmmss>-<slug>.docx` and `email-<yyyyMMdd-HHmmss>-<slug>.eml`, slug = lowercase ASCII-folded caption or subject, hyphens, at most 40 characters, numeric suffix on collision, in `Files\<YYYY>\<MM>\` created on demand under the Data Path.

#### Managed files and persistence (ITEM-16, ITEM-19, ITEM-20, BKLG-08)
- **D-13:** The page draft tracks two sets: files created in this draft session since the last save (deleted on Discard) and managed files of removed LINKs staged for deletion (deleted on Save). Save writes the ITEM first (one LiteDB transaction), then deletes the staged files; a file that cannot be deleted is reported in a notice and never fails or rolls back the save. Remove LINK of a managed file asks "also delete the file on Save" or keep it (spec). Delete ITEM with managed files offers "Delete ITEM and files", "Delete ITEM only" and "Cancel", deletes the record first and the files best effort, and reports files left on disk. Archiving never deletes files. Orphans after a crash are accepted (cleaning is out of scope in the specs).
- **D-14:** Links join `ItemDraft` with sequence equality (the Phase 3 comment says so), and `ItemEditService.Save` writes Title, Description, Contents, Tags, Priority, Deadline, Reminder **and Links** in the one transaction, with the same duplicate-free-input validation style as Tags (caption and target not blank).

#### Security prerequisites carried from Phase 4 (04-SECURITY R-1, R-4)
- **D-15:** Plan 05-01 (first wave, test first) hardens the stored-Contents allowlist before any link becomes active: a per-element attribute **value** allowlist (`Foreground` / `Background` only `#RGB`, `#AARRGGBB` or a named color; `FontFamily`, `Command` and every other attribute of unknown meaning refused), the reject corpus extended with the auditor's probes (`ContextColor http://...`, UNC and http `FontFamily`, `Hyperlink Command=...`), the misleading header comment of `ContentsXaml.cs` corrected, and `ItemEditService.Save` validating Contents too (R-4). Rationale: the auditor reproduced an outbound request and a UI hang from a stored `ContextColor` value; Phase 5 adds the first features that make stored Contents more important (Ctrl+Click opening). — **Reversibility:** reversible.
- **D-16:** No regression baseline smoke run is requested from the USER at the start of the phase: the end-of-phase hands-off run of `scripts/smoke-phase1.ps1 -Scenario All` covers the 18 existing scenarios plus the new Links scenario, so the USER is asked once. The Links smoke scenario covers add, edit, remove and reorder by real input and the refused-open notice for a missing file; it never launches an external application. Real drops from Explorer, a browser and Outlook, and opening a URL, a folder and a file, are human-check items for UAT (collected end of phase, as in Phase 4).

### Claude's Discretion
- Exact kind-icon heuristic and glyph mapping (D-06), the executable-type list contents (D-01), notice wording beyond the patterns above, the seams' names (`ITargetLauncher`, `IManagedFileStore`, `IFileAssociation`), the slug algorithm details (D-12), and how the Links control is split into view and view model.
- Whether Open runs on the UI thread (ShellExecute returns quickly) or on a worker, provided the draft is never touched and errors are marshalled back.

### Deferred Ideas (OUT OF SCOPE)
- Fetching a page title or favicon over the network for dropped URLs (offline constraint).
- A "clean up orphaned files" action (spec: out of scope unless requested).
- Dropping several items at once as several LINKs, drops anywhere on the ITEM PAGE, an existence indicator on LINK rows (spec: the SYSTEM never verifies existence).
- Phase 6 hardening list unchanged (see STATE.md): WR-03, WR-04, IN-01..IN-05, IN-02, UIA names, keyboard access of colour popups, SC-10.
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| ITEM-11 | Add a LINK manually, Caption and Target required, duplicates allowed | `LinkRules` + `TargetClassifier` (section Architecture, Pattern 2); dialog read-only-target mode; `Edit(...)` helper pattern of `ItemPageViewModel.Properties.cs` |
| ITEM-12 | Drop one file, folder, URL or Outlook email; multiple/unsupported rejected | `IDropReader` seam, verified COM reading path (Q1, Q3, Q4); classification order and traps (browser link drags also carry a virtual `.url` file) |
| ITEM-13 | Dropped Outlook email saved as `.eml` under `Files\<YYYY>\<MM>\`, relative path; cancel leaves no copy | MsgReader 6.2.1 + MimeKitLite 4.18.1 converter (verified on 12 real Outlook `.msg` files); bytes held until dialog confirm; atomic create |
| ITEM-14 | New `.docx` note, managed, opened, linked | Minimal package + `settings.xml` (verified in real Word: Compatibility Mode 12 without it, 15 with it); association pre-check |
| ITEM-15 | Edit Caption/Target keeping position | `Edit(...)` helper, `LinkList.Replace` |
| ITEM-16 | Remove LINK; managed file staged for deletion or kept | Staging set restored by Undo (decision needed, Open Question 6); delete semantics verified |
| ITEM-17 | Reorder by grip; Esc cancels | Reuse `InsertionSlot` / `CardReorderController` pattern |
| ITEM-18 | Open one click: URL, folder, file; failures show an error | `TargetOpener`; **verified: Process.Start does not report "no association", it opens the Open-with dialog; a pre-check is mandatory** |
| ITEM-19 | Save writes all fields incl. Links, deletes staged files | `ItemEditService.Save` extension; ordering D-13; `ArchitectureTests` constraints on `File.Delete(` (Pitfall 9) |
| ITEM-20 | Close with unsaved changes: Save/Discard/Cancel; Discard deletes created files | Created-files set on the page; delete errors reported (2b.3a) |
| BKLG-08 | Delete ITEM with managed files: Delete ITEM and files / only / Cancel | New three-choice dialog; one `DeletePermanently(` call site rule |
| INTEG-01 | Targets open through the OS, nothing hardcoded | `UseShellExecute=true`; policy in one class; no `explorer.exe` string |
| INTEG-02 | Explorer file/folder drop uses the standard file-drop mechanism | `DataFormats.FileDrop` verified: `string[]` of paths from a real cross-process drop |
</phase_requirements>

## Summary

The phase is feasible with the stack already in the repo plus **two NuGet packages** (MsgReader and MimeKitLite, both MIT at the top level) and no package for `.docx`. The riskiest part, reading an Outlook mail from the drag data object in WPF, was reproduced end to end with a **hand-written classic-Outlook-like COM data object dragged from a separate process with real mouse input**: WPF's `DragEventArgs.Data` is a `System.Windows.DataObject` that can be cast to `System.Runtime.InteropServices.ComTypes.IDataObject`; `FileGroupDescriptorW` (HGLOBAL) gives the names; `FileContents` as `TYMED_ISTORAGE` copies into an in-memory compound file in about 4 ms; MsgReader parses it and MimeKit writes RFC 822 that parses back. A real Outlook could not be exercised: classic Outlook is not installed (only the new Outlook 1.2026.1103.200 is), so the **classic format list and the new-Outlook behaviour remain source claims**. The sources conflict on the new Outlook: Microsoft Q&A (Nov 2025) says it does not offer `FileGroupDescriptor`/`FileContents` at all and exposes a "Chromium Web Custom MIME Data Format" (JSON metadata) plus an asynchronous drag (`IDataObjectAsyncCapability`); an open-source proof of concept says it offers `CF_HDROP` temp `.msg`/`.eml` files; a Microsoft moderator (Jun 2026) says dragging to Explorer saves `.eml`. Nobody documents it. The plan must therefore treat the new Outlook as "unknown, fail safe to flow 5a" and give the USER a ready logger to find out (the new Outlook is installed on this machine and works with a free outlook.com account, so the D-11 "no license" premise does not block a test).

Three findings **contradict assumptions in CONTEXT.md** and must be handled, not silently changed: (1) `Process.Start` with `UseShellExecute=true` does **not** throw Win32 error 1155 for a file without association or for an unknown URL scheme; it opens the Windows "Choose an app" dialog and returns success (verified), so D-04's "1155 maps to alternate flow 3a" cannot work and an `AssocQueryString` pre-check is mandatory for every launch; (2) the MsgReader dependency closure is not "both MIT": it brings **OpenMcdf (MPL-2.0), UTF.Unknown (MPL-1.1) and RtfPipe (no license in the package metadata, MIT on GitHub)**, which needs the USER's explicit acknowledgement against D-11(2); (3) System.IO.Packaging is available only in the `net10.0-windows` App project (via WindowsBase), not in `Todo2026.Core` (`net10.0`), and an empty package without `settings.xml` opens in Word in **Compatibility Mode**.

**Primary recommendation:** Core gets pure policy (`TargetClassifier`, `ExecutableTypes`, `ManagedPath`, `LinkRules`, `LinkList` in `ItemDraft`); App gets the seams (`ITargetLauncher` with a mandatory association pre-check, `IManagedFileStore`, `IDropReader` over `ComTypes.IDataObject`, `IEmailConverter`); the e-mail packages are added only after the USER confirms the licence note; the new Outlook is handled as "unsupported until the logger proves otherwise".

## Project Constraints (from CLAUDE.md)

- `.specs/` is normative and `frozen`/`consolidated` documents are authoritative; **never edit a spec silently**: every library choice or refinement is a decision request with a diff, applied only after the USER confirms, with a `version` bump. `.specs_raw/` is never cited.
- Conflicts between normative documents are flagged (cite both sections), never silently resolved. This research flags them under "Conflicts and flags".
- Stack: .NET 10, WPF, LiteDB, CommunityToolkit.Mvvm, central package management in `Directory.Packages.props`; `TreatWarningsAsErrors` is on with `AnalysisLevel latest-recommended` and `EnforceCodeStyleInBuild` (`Directory.Build.props`), NU1900 is the only tolerated NuGet warning.
- Architecture rules (architectural-decisions 1.3): MVVM, logic in services, no duplicated logic, comment the *why* (explicitly "especially Outlook OLE interop"), `TimeProvider` instead of `DateTime.Now`, keyboard shortcuts bound only from the Action Registry (no `KeyBinding` in XAML), pointer gestures may be in XAML.
- Memory: YOLO mode, decide minor things alone and document significant ones; spec edits still need a diff.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Target classification, scheme and path policy, executable list | Core (pure, `net10.0`) | App (launcher) | Pure string/`Path` logic, fully unit-testable, one class (D-01) |
| Launching (`Process.Start`, `AssocQueryString`) | App service behind `ITargetLauncher`/`IFileAssociation` | - | Windows-only P/Invoke and shell; tests fake it |
| Drop reading (OLE `IDataObject`, IStorage) | App (`net10.0-windows`, COM interop) behind `IDropReader` | Core (result types) | COM and WPF types; fake `ComTypes.IDataObject` in tests |
| MSG to EML conversion | Core-compatible library code (MsgReader and MimeKitLite target `net10.0`) in App or Core behind `IEmailConverter` | - | No WPF needed; keep it out of views; decide placement by `ArchitectureTests` |
| Managed file naming, atomic write, delete | App/Core `IManagedFileStore` (file system only) | - | Needs Data Path; must not live in a file that mentions `ItemRepository` (Pitfall 9) |
| DOCX package writer | App (`System.IO.Packaging` is in WindowsBase) | - | Not available to the `net10.0` Core project |
| Links draft (sequence equality, steps) | Core `ItemDraft` + App `ItemPageViewModel.Links.cs` | - | Same pattern as Tags |
| Save writes Links, deletes staged files | Core `ItemEditService` (record) then App page (files) | - | D-13: record first, files best effort |
| Delete ITEM with files | App `BacklogPageViewModel` + dialog | Core `BacklogService` | One `DeletePermanently(` call site (ArchitectureTests) |
| Links control, drag feedback, reorder | App views | - | WPF only |
| Ctrl+Click on embedded link | App `ContentsEditorView` | - | RichTextBox hit-testing |
| Stored Contents allowlist | Core `ContentsXaml` | - | Trust boundary, pure XML walk |

## Standard Stack

### Core (new packages, pending the USER's confirmation)

| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| MsgReader | 6.2.1 (published 2026-11-08) | Reads Outlook `.msg` (compound file) into subject, recipients, text/HTML/RTF bodies, attachments, nested messages | 11.7 M downloads; only mature free MSG reader found; MIT; has a `net10.0` target. [VERIFIED: nuspec of MsgReader 6.2.1 via nuget flatcontainer; downloads via NuGet search API] |
| MimeKitLite | 4.18.1 (published 2026-09-19) | Builds and writes the RFC 822 `.eml` and parses it back in tests | MIT, `net10.0` target with **no dependencies**; same `MimeKit` namespace as MimeKit. [VERIFIED: nuspec] |

Why MimeKitLite 4.18.1 and not MimeKit/MimeKit.Core 5.0.0: `MimeKit.Core 5.0.0` was published 2026-11-10, 13 days before this research, as the first version of a new package split with breaking changes; `MimeKit 5.0.0` additionally pulls `MimeKit.Cryptography`, BouncyCastle and Pkcs. The converter needs none of S/MIME. The same converter code compiled and produced identical results against both MimeKitLite 4.18.1 and MimeKit.Core 5.0.0 on all 12 real samples. [VERIFIED: convsamples probe, both runs]

Transitive packages that arrive with MsgReader 6.2.1 on `net10.0-windows` (restore result of the probe, `bin` listing): `OpenMcdf 3.4.0`, `UTF.Unknown 2.8.0`, `RtfPipe 2.0.7677.4303`, `Microsoft.IO.RecyclableMemoryStream 4.0.1`, `Microsoft.Maui.Graphics 10.0.120` (the plain `net10.0` asset, no Windows App SDK dependency was pulled). [VERIFIED: msgprobe build output + nuspec]. `System.Security.Cryptography.Pkcs` is in the shared framework (no DLL in the output).

### Supporting

| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| MsgKit | 3.1.0 (MIT) | Builds `.msg` fixtures | **Do not add to the repo.** It depends on `MimeKit.Core 5.0.0` (would clash with MimeKitLite types). Use it once offline to create synthetic fixtures and commit the `.msg` bytes (probe in scratchpad does this). [VERIFIED: nuspec] |
| DocumentFormat.OpenXml | 3.3.0 | Validates the minimal `.docx` | **Probe only**, never a product dependency (it returned 0 validation errors for the package below). |
| Heroicons (not a package) | v2.2.0 | Kind icons | `globe-alt`, `folder`, `document`, `document-text`, `envelope`; SHA-256 in Pattern 8. `globe` does **not** exist in v2.2.0 (404), D-06's "globe" is `globe-alt`. [VERIFIED: raw.githubusercontent HTTP status] |

### Alternatives Considered

| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| MsgReader + MimeKitLite | In-house MSG reader over the Windows `IStorage` COM API plus MimeKitLite | No MPL code at all (only MimeKitLite, MIT). Costs ~400 lines (MAPI property streams `__substg1.0_<tag><type>`, recipients/attachments sub-storages, LZFu RTF decompression, code pages). Use as the fallback if the USER rejects MPL. The reduced EML would carry: From, To, Cc, Subject, Date, Message-Id (transport headers when present), a text/plain and/or text/html body, attachments; no RTF-only bodies. |
| MsgReader | `OfficeIMO.Email` 3.6.2, `Bodu.Formats.Outlook.Msg` 1.3.0 | Not evaluated beyond metadata (48 k and 2.9 k downloads); no evidence they beat MsgReader. [VERIFIED: NuGet search API metadata only] |
| MsgReader | Aspose.Email, Independentsoft.Msg, Limilabs Mail.dll, MailBee | Excluded by D-11(2) (commercial). |
| Own MSG reader on OpenMcdf | OpenMcdf 3.4.0 alone | OpenMcdf is itself MPL-2.0; no licence gain over MsgReader. |

**Licence answer for the USER (D-11(2)):**

| Package | Licence | Evidence | Acceptable in the self-contained exe? |
|---------|---------|----------|----------------------------------------|
| MsgReader 6.2.1 | MIT | nuspec `license expression MIT` | Yes |
| MimeKitLite 4.18.1 | MIT | nuspec | Yes |
| Microsoft.IO.RecyclableMemoryStream 4.0.1, Microsoft.Maui.Graphics 10.0.120 | MIT | nuspec | Yes |
| **OpenMcdf 3.4.0** | **MPL-2.0** | nuspec `MPL-2.0` | MPL-2.0 is file-level weak copyleft: shipping the unmodified DLL next to the exe is allowed; obligations are to keep the licence notice and to make the (unmodified) source available (a link to the upstream repository is the usual way) and to publish changes only if the MPL files themselves are modified. Not "permissive" in the USER's own wording, so it needs an explicit yes. [SOURCE-CLAIM: general MPL-2.0 terms, not legal advice; ASSUMED] |
| **UTF.Unknown 2.8.0** | **MPL-1.1** | nuspec `MPL-1.1` | Same class, older licence text; same answer. [VERIFIED nuspec; terms ASSUMED] |
| **RtfPipe 2.0.7677.4303** | **none in the package metadata**; GitHub page says MIT | nuspec has no `license`; repo page "MIT license" | Record "MIT per upstream repository, package carries no licence file" and let the USER accept it. [VERIFIED nuspec; CITED github.com/erdomke/RtfPipe] |
| LGPL (not used) | - | - | Would also be acceptable technically for an unmodified separate DLL, but heavier (relinking); none is needed. |

**Installation (only after the USER confirms; versions in `Directory.Packages.props` only):**
```xml
<!-- Directory.Packages.props -->
<PackageVersion Include="MsgReader" Version="6.2.1" />
<PackageVersion Include="MimeKitLite" Version="4.18.1" />
<!-- CentralPackageTransitivePinningEnabled is on: pin the transitive ones so they cannot float -->
<PackageVersion Include="OpenMcdf" Version="3.4.0" />
<PackageVersion Include="UTF.Unknown" Version="2.8.0" />
<PackageVersion Include="RtfPipe" Version="2.0.7677.4303" />
<PackageVersion Include="Microsoft.IO.RecyclableMemoryStream" Version="4.0.1" />
<PackageVersion Include="Microsoft.Maui.Graphics" Version="10.0.120" />
```
Reference `MsgReader` and `MimeKitLite` from the project that hosts the converter (Core is `net10.0`; both packages have a `net10.0` asset; hosting them in Core keeps the converter unit-testable without WPF, but `ArchitectureTests` must be checked, see Pitfall 9).

**Version verification:** `nuget flatcontainer` index and nuspec fetched 2026-11-23; `dotnet list package --vulnerable --include-transitive` on the probe (feed reachable from this machine) reported **no vulnerable packages**. [VERIFIED]

**Publish footprint (self-contained probe, not trimmed, same as `scripts/publish.ps1`):** `MimeKitLite.dll` 944 KB (`MimeKit.Core.dll` is 1.6 MB), `MsgReader.dll` 441 KB, `UtfUnknown.dll` 256 KB, `RtfPipe.dll` 184 KB, `Microsoft.Maui.Graphics.dll` 180 KB, `OpenMcdf.dll` 89 KB, `Microsoft.IO.RecyclableMemoryStream.dll` 66 KB, plus **17 satellite-resource folders** from MsgReader (`cs`, `da`, `de`, ... `zh-TW`). Set `<SatelliteResourceLanguages>en</SatelliteResourceLanguages>` in the App project to drop them. The probe ran from the publish folder. [VERIFIED: pub-msg listing + run]

## Package Legitimacy Audit

The `package-legitimacy` seam only supports `npm|pypi|crates` (`gsd-tools package-legitimacy check --ecosystem <npm|pypi|crates>`, usage error printed for `nuget`) [VERIFIED: tool output], so NuGet evidence was gathered from the registry directly. Per the rule, names found via search are `[ASSUMED]` until the USER confirms; each install needs the `checkpoint:human-verify` the project already requires (D-11).

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| MsgReader 6.2.1 | NuGet | versions since 1.7.1 (many years) | 11.7 M | github.com/Sicos1977/MSGReader (MIT) | OK by evidence (seam n/a) | Recommended; USER confirmation + licence note |
| MimeKitLite 4.18.1 | NuGet | package since 0.29.0; 4.18.1 published 2026-09-19 | n/a in this check (MimeKit.Core 443 k, verified prefix) | github.com/jstedfast/MimeKit | OK | Recommended |
| OpenMcdf 3.4.0 (transitive) | NuGet | 1.5.x ... 3.4.0 | 26.5 M | github.com/openmcdf/openmcdf | OK | **MPL-2.0, USER must accept** |
| UTF.Unknown 2.8.0 (transitive) | NuGet | long history | 12.7 M | github.com/CharsetDetector/UTF-unknown | OK | **MPL-1.1, USER must accept** |
| RtfPipe 2.0.7677.4303 (transitive) | NuGet | first 2017-01-10, last 2021-01-07 | 13.8 M | github.com/erdomke/RtfPipe | OK but **no licence metadata, stale since 2021** | USER must accept; keep an eye |
| Microsoft.IO.RecyclableMemoryStream 4.0.1, Microsoft.Maui.Graphics 10.0.120 (transitive) | NuGet | years | n/a | github.com/Microsoft, dotnet/maui | OK | Approved (MIT, Microsoft) |
| MsgKit 3.1.0 | NuGet | 3.2 M downloads | - | github.com/Sicos1977/MsgKit | OK | **Not added** (fixtures made offline) |
| DocumentFormat.OpenXml 3.3.0 | NuGet | - | - | Microsoft | OK | **Probe only** |

**Packages removed due to [SLOP] verdict:** none (seam unavailable for NuGet; no name failed the registry check).
**Packages flagged as suspicious [SUS]:** none; `postinstall` scripts do not exist in NuGet.
Supply-chain notes for the plan (as 04-04 did for icons): pin exact versions, record licence next to each package in the plan and in the phase write-back, add `LICENSE-ThirdParty.txt` (or extend the Inter licence copy) to the publish output and to `$expectedFiles` of `scripts/publish.ps1` together with `MsgReader.dll`, `MimeKitLite.dll`, `OpenMcdf.dll`, `UtfUnknown.dll`, `RtfPipe.dll`; keep NU1901-NU1904 as errors (already so).

## Architecture Patterns

### System Architecture Diagram

```
                      (USER drags from another process, or clicks)
 Explorer (CF_HDROP) ─┐                                  ┌─ "Add link" / "New document" buttons, row click/pencil/x/grip
 Browser (URL formats)├─> OLE DoDragDrop ─> WPF drop ────┤
 classic Outlook      │   target of the     (e.Data is a │
   (FileGroupDescr.W  │   Links control     System.Windows.DataObject,
    + FileContents)  ─┤   (AllowDrop)        castable to ComTypes.IDataObject)
 new Outlook (?)     ─┘          │
                                 v  DragEnter: IDropReader.Inspect (formats only, cached per drag)
                     ┌───────────────────────────────┐   DragOver: Copy or None + accent border
                     │ Drop: IDropReader.Read        │   (never reads FileContents here)
                     │  1 virtual file .msg/.eml?    │
                     │  2 exactly one FileDrop path? │──> Rejected(reason) ──> notice (3 parts), nothing changes
                     │  3 URL formats / http(s) text │
                     └──────────────┬────────────────┘
        Email(subject, bytes) | LocalItem(path,isFolder) | Url(address,title?)
                                    v
        LinkDialog (Target read-only, Caption editable)  ── Cancel ──> bytes dropped, nothing on disk
                                    │ Confirm (Caption validated)
                                    v
   email: Task.Run( IEmailConverter.Convert(bytes) ) ─> IManagedFileStore.CreateUnique(Files\YYYY\MM\email-…eml)
                                    │  (failure ─> flow 5a notice, draft unchanged)
                                    v
        ItemPageViewModel.Links: Edit("Add LINK '<c>'", draft => draft with { Links = … })  [CreatedFiles += path]
                                    v
   Save ─> ItemEditService.Save (ONE LiteDB transaction: record incl. Links) ─> then delete StagedDeletions best effort
   Discard ─> delete CreatedFiles best effort, report leftovers      Delete ITEM ─> record first, files best effort

 Open (row click | Ctrl+Click in Contents | plain click read-only):
   Hyperlink.NavigateUri.OriginalString ─> TargetOpener.Classify ─> {Url | Local | Managed | Refused}
        Refused ─> notice      Local/Managed: containment check (+ final-path check), exists? (2a)
        runs-code extension ─> confirmation dialog      association pre-check (AssocQueryString) ─> 3a notice
        ─> ITargetLauncher.Start(Process.Start UseShellExecute) on a worker ─> failure ─> 3b notice
```

### Recommended Project Structure
```
src/Todo2026.Core/
├── Links/            TargetClassifier.cs, ExecutableTypes.cs, ManagedPath.cs (resolve + contain + slug + names),
│                     LinkRules.cs, LinkList.cs (sequence-equal list for ItemDraft, like Tags/TagList)
├── Contents/         ContentsXaml.cs (D-15 attribute-value allowlist)
└── Backlog/          ItemDraft.cs (+Links), ItemEditService.cs (+Links, +Contents validation)
src/Todo2026.App/
├── Services/Links/   ITargetLauncher/ShellTargetLauncher, IFileAssociation/ShellFileAssociation (AssocQueryString),
│                     IManagedFileStore/ManagedFileStore (NO mention of ItemRepository), DocxWriter (System.IO.Packaging)
├── Services/Drops/   IDropReader/OleDropReader, DropResult, OleInterop (internal COM + P/Invoke declarations)
├── Services/Email/   IEmailConverter/MsgEmailConverter (MsgReader + MimeKitLite)
├── ViewModels/       ItemPageViewModel.Links.cs, Dialogs/LinkDialogViewModel (read-only target), Dialogs/DeleteItemFilesDialogViewModel
└── Views/            LinksView.xaml(.cs), Reorder/LinkReorderController.cs (reuse InsertionSlot)
```

### Pattern 1: What an Outlook drag carries (Q1)

| Source | Formats offered | Evidence |
|--------|-----------------|----------|
| **Classic Outlook** (Win32) | 17 formats reported by a WPF developer; names given: `FileGroupDescriptorW`, `FileGroupDescriptor`, `FileContents` (the other 14 not listed). A mail is a virtual `.msg` file: group descriptor lists one entry per mail, `FileContents` offered per `lindex`, as `TYMED_ISTORAGE` for mail items (CONTEXT D-11 states it too). | [SOURCE-CLAIM: learn.microsoft.com/answers/questions/1667330, May 2024]. The `TYMED`/`lindex` details and the private `RenPrivate*` names are **UNVERIFIED**: none of the pages I could read names `RenPrivateMessages` (searched), the TYMED is from CONTEXT/memory. |
| **New Outlook** (WebView2) | Conflicting. (a) May 2024 WPF report: `GetFormats()` returns 4 items, no `FileGroupDescriptor(W)`. (b) Nov 2025 Q&A, "by design", no legacy COM formats, only `"Chromium Web Custom MIME Data Format"` (a JSON string with metadata about the mail, not the mail); real data needs an asynchronous drop (`IDataObjectAsyncCapability`); a 2026 answer says the same and links an open-source WinForms sample. (c) That sample's README: new Outlook supplies **`CF_HDROP` pointing to temp `.msg`/`.eml` files, asynchronously**; .NET 10 WinForms got `IAsyncDropTarget` for it (dotnet/winforms#13422, closed 2025-05-20). (d) Microsoft moderator, 2026-06-09: dragging a mail from the new Outlook to Explorer saves **`.eml`**; `Save as > Save as MSG` exists in the menu. (e) An AI-labelled Q&A answer claims ".eml file"; ignore. | [SOURCE-CLAIM: learn.microsoft.com/answers/questions/5626620, /5915469, /1458563; github.com/Nussbaum-Transportation/new-outlook-async-dragdrop; github.com/dotnet/winforms/issues/13422]. WPF has no equivalent of `IAsyncDropTarget` that I could find. **Nothing documented by Microsoft; nobody agrees.** |
| What was **verified** | WPF side only (see Pattern 2): with a hand-written classic-like source in another process, WPF receives the formats under the names `FileGroupDescriptorW`, `FileContents`, `Text`, `UnicodeText`, and an `IStorage` medium is readable. | [VERIFIED: dragprobe `msg` scenario, real mouse drag] |

**Consequences for the plan.**
1. Classic Outlook is implementable and testable against fixtures; its real behaviour stays UNVERIFIED and must be said so in the plan and in UAT (D-11 already requires it).
2. The new Outlook must be classified as *unknown*: the reader never assumes a format; when `FileGroupDescriptorW` is absent the drop falls to the next rule. A drop that carries `"Chromium Web Custom MIME Data Format"` and no usable data ends as the rejection "That item cannot be added as a LINK" (D-09 wording) or, better, an email-specific 5a notice ("The message format cannot be converted"), never a crash.
3. **Trap with the spec:** if the new Outlook does deliver `CF_HDROP` with a temp `.eml`, rule (2) of D-09 ("an `.eml` or `.msg` file from Explorer is a file, as the spec says") would make a LINK to a **temporary file that Outlook later deletes**. The reader should not pretend to distinguish them without evidence; log the decision as Open Question 2.
4. **The USER can settle it for free:** `olk.exe` (new Outlook 1.2026.1103.200, AppX `Microsoft.OutlookForWindows`) is installed here [VERIFIED: Get-AppxPackage]; it signs in with a free outlook.com/Gmail account, no Microsoft 365 licence. Give the USER the format logger: `dragprobe.exe target <logfile>` (scratchpad `p5\dragprobe\bin\Release\net10.0-windows\dragprobe.exe`) shows a "DROP HERE" window; dragging a mail onto it writes every format (`GetFormats`, `EnumFormatEtc` with TYMED and lindex), the FileDrop paths with existence and size, the first bytes of unknown formats, and tries the virtual-file path including MSG to EML. Plan a repo-owned equivalent (a script under `scripts/`, not shipped) so the finding becomes a test fixture and a spec note.

### Pattern 2: `IDropReader` seam and COM reading (Q3)

Reader depends on `System.Runtime.InteropServices.ComTypes.IDataObject`. Production passes `e.Data as ComTypes.IDataObject` (**verified**: for a real cross-process drop `e.Data` is `System.Windows.DataObject` and the cast succeeds; `EnumFormatEtc` lists the source's formats with tymed and lindex); tests pass a hand-written fake that implements the same interface (the probe's `FakeDataObject`, 90 lines, reusable). No clipboard, no real OLE in unit tests.

```csharp
// Result of reading one drop. Rejected carries a reason the view turns into the D-09 notice.
public abstract record DropResult
{
    public sealed record Email(string Subject, byte[] Bytes, EmailFormat Format) : DropResult;  // Msg or Eml
    public sealed record LocalItem(string FullPath, bool IsFolder) : DropResult;
    public sealed record Url(string Address, string? Title) : DropResult;
    public sealed record Rejected(DropRejection Reason) : DropResult;   // NotSingle, Unsupported, EmailUnreadable, TooLarge
}
public interface IDropReader
{
    bool CanAccept(ComTypes.IDataObject data);   // DragEnter only: QueryGetData on formats, no FileContents
    DropResult Read(ComTypes.IDataObject data);  // inside Drop; never throws, maps every failure to Rejected
}
```

Reading `FileContents` for index `i` (what the probe does, **verified** for `TYMED_ISTORAGE`, `TYMED_ISTREAM`, `TYMED_HGLOBAL`): try the tymeds in the order IStorage, IStream, HGLOBAL with `QueryGetData`, then `GetData`, always `ReleaseStgMedium` in `finally`.

```csharp
// IStorage -> bytes of a compound file, entirely in memory (no temp file with the mail in clear text).
static byte[] StorageToBytes(IntPtr pUnk)
{
    var src = (IStorage)Marshal.GetObjectForIUnknown(pUnk);         // own ComImport, GUID 0000000B-0000-0000-C000-000000000046
    ILockBytes? lb = null; IStorage? dst = null;
    try
    {
        Marshal.ThrowExceptionForHR(CreateILockBytesOnHGlobal(IntPtr.Zero, true, out lb));
        Marshal.ThrowExceptionForHR(StgCreateDocfileOnILockBytes(lb, StgmCreate | StgmReadWrite | StgmShareExclusive, 0, out dst));
        src.CopyTo(0, IntPtr.Zero, IntPtr.Zero, dst);                // copies every stream and sub-storage
        dst.Commit(0);
        lb.Stat(out var st, 1 /* STATFLAG_NONAME */);
        if (st.cbSize > MaxEmailBytes) throw new InvalidDataException("too large");
        Marshal.ThrowExceptionForHR(GetHGlobalFromILockBytes(lb, out var h));
        var p = GlobalLock(h);
        try { var b = new byte[st.cbSize]; Marshal.Copy(p, b, 0, b.Length); return b; } finally { GlobalUnlock(h); }
    }
    finally { if (dst != null) Marshal.ReleaseComObject(dst); if (lb != null) Marshal.ReleaseComObject(lb); Marshal.ReleaseComObject(src); }
}
```
[VERIFIED: 14 848-byte `.msg` round trip in 4 ms, two-item group read, `ReleaseComObject` leak-free by construction]. Declare `IStorage`, `ILockBytes`, the P/Invokes (`StgOpenStorage` only for tests/sources, `CreateILockBytesOnHGlobal`, `StgCreateDocfileOnILockBytes`, `GetHGlobalFromILockBytes`, `ReleaseStgMedium`, `GlobalLock/Unlock/Size`, `RegisterClipboardFormat`) as **`internal`** with PascalCase constants and no `StringBuilder` parameters: the repo build (`TreatWarningsAsErrors`, `latest-recommended`) failed my first declarations with **CA1401** (public P/Invoke, 30 hits), **CA1707** (underscore names, 14) and **CA1838** (StringBuilder marshalling, 2) [VERIFIED: analyzer-check build]. Use `GetClipboardFormatName` with a `char[]`/`Span` overload or avoid it (register the three names once with `RegisterClipboardFormat` and compare ids; ids are `ushort` in `FORMATETC.cfFormat` (a `short`): **compare after casting to `short`**, a plain `int` compare silently fails for registered formats, which cost me a failed run).

Group descriptor: `FILEGROUPDESCRIPTORW` = `UINT cItems` then `cItems` × `FILEDESCRIPTORW`, 592 bytes each (4+16+8+8+4+3×8+4+4+520), file name `WCHAR[260]` at offset 72 of each entry. [CITED: learn.microsoft.com FILEDESCRIPTORW / FILEGROUPDESCRIPTORW; arithmetic exercised by the probe, but both its source and reader are mine, so a real Outlook descriptor is still UNVERIFIED]. Read it once in `Drop` with `QueryGetData`+`GetData` (HGLOBAL, `lindex -1`).

**Threading and slow sources.** The data object is only guaranteed valid during `Drop` [ASSUMED: standard OLE contract], so read everything the dialog needs there: group names and the `FileContents` bytes (one `byte[]` per mail, held by the dialog view model until Confirm or Cancel). `GetData` on a cross-process object blocks the UI thread while Outlook renders the item; I could not measure it with a real Outlook (UNVERIFIED). Mitigations that cost nothing: `Mouse.OverrideCursor = Cursors.Wait` during the read, a size cap (`MaxEmailBytes`, suggest 100 MiB, enforced from `ILockBytes.Stat` before copying out), reject `cItems != 1` **before** reading any contents, and run the conversion MSG to EML later on a worker (`Task.Run`) at Confirm. Do **not** read `FileContents` in `DragOver` (it fires every few tens of ms and would call into Outlook each time); cache the cheap `CanAccept` answer from `DragEnter` for the duration of the drag and clear it on `DragLeave`/`Drop`.

### Pattern 3: MSG to EML with MsgReader + MimeKitLite (Q2)

No ready-made MSG-to-EML call exists: MsgReader has no EML writer (public API of `Storage.Message` listed by reflection: `Save(Stream)` writes MSG; README does not mention EML) [VERIFIED: reflection + README fetch]. The converter builds the message from MAPI properties and MimeKit writes it. The probe (`MsgToEml.cs`, ~70 lines) was run on **4 MsgKit fixtures** (HTML+inline image+attachment, text only, empty subject, RTF-only) and **12 real Outlook-authored `.msg` files** from the MsgReader repository's `SampleFiles` (MIT): all 16 converted and the `.eml` parsed back with MimeKit with subject, sender, recipients, bodies and attachment counts as expected, including a nested message attachment (`MessagePart`), RTF bodies, French and Russian text, an `.msg` whose sender is absent. [VERIFIED: msgprobe + convsamples runs, 3-317 ms each]

```csharp
public static void Convert(Stream msg, Stream eml)
{
    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);   // MANDATORY, see Pitfall 1
    using var m = new Storage.Message(msg, FileAccess.Read, false);
    if (!m.Type.ToString().StartsWith("Email")) throw new NotSupportedException();   // appointments, contacts, ...
    var mime = new MimeMessage { Subject = m.Subject ?? "" };
    if ((m.SentOn ?? m.ReceivedOn) is { } date) mime.Date = date;
    if (m.Sender is { Email: { Length: > 0 } a }) mime.From.Add(new MailboxAddress(m.Sender.DisplayName ?? "", a));
    foreach (var r in m.Recipients) { var box = new MailboxAddress(r.DisplayName ?? "", string.IsNullOrWhiteSpace(r.Email) ? "unknown@invalid" : r.Email);
        (r.Type == RecipientType.Cc ? mime.Cc : r.Type == RecipientType.Bcc ? mime.Bcc : mime.To).Add(box); }
    // Message-Id / In-Reply-To / References from the transport headers when present (received mail only)
    var html = m.BodyHtml;
    if (string.IsNullOrWhiteSpace(html) && !string.IsNullOrWhiteSpace(m.BodyRtf)) html = RtfPipe.Rtf.ToHtml(m.BodyRtf);   // RTF-only fallback
    var body = new BodyBuilder { TextBody = m.BodyText, HtmlBody = html };
    foreach (var o in m.Attachments)
        if (o is Storage.Attachment { IsExternalReference: false, Data: { } data } a2)      // never follow ExternalReferencePath
            (a2.IsInline && a2.ContentId is { Length: > 0 } && html != null ? body.LinkedResources : body.Attachments).Add(a2.FileName ?? "attachment", data, ContentType.Parse(a2.MimeType ?? "application/octet-stream"));
        else if (o is Storage.Message nested) body.Attachments.Add(new MessagePart { Message = Build(nested) });   // recursive
    mime.Body = body.ToMessageBody();
    mime.WriteTo(eml);
}
```
(the shown snippet is the shape; the probe file has the full null handling.)

Facts and limits to put in tests/notice texts:
- **RTF-only body:** `msg.BodyHtml` and `BodyText` are **empty** for a plain RTF body (MsgKit RTF fixture: `BodyRtf` 86 chars, html/text empty) and RtfPipe's `Rtf.ToHtml` converts it (`<strong>bold</strong>`, accented char preserved). For HTML-in-RTF and RTF bodies of the real samples MsgReader already returned HTML (37 KB for `RtfSampleEmail.msg`), so RtfPipe is only the fallback. RtfPipe's own README: output for "non-trivial documents" may differ from Word. [VERIFIED + CITED github.com/erdomke/RtfPipe]
- **Encrypted / signed mail:** `msg.Type` carries the S/MIME variants and `IsEncrypted`/`SignatureIsValid` exist; the probe did not exercise them (no fixture). Map any non-`Email*` type, `IsEncrypted == true`, or any exception to flow 5a. [VERIFIED: member list; behaviour UNVERIFIED]
- **Large attachments:** `Attachment.Data` is a `byte[]` (whole attachment in memory, 2 GB array ceiling) and the converter copies it again into MimeKit; enforce the byte cap before conversion (Pattern 2). [VERIFIED: API shape]
- **Message-Id:** if the MSG has none, MimeKit generates one **containing this machine's host name** (observed `...@cmelchiorrepc`). Set `mime.MessageId = MimeUtils.GenerateMessageId("todo2026.invalid")` so the managed copy does not leak the host name. [VERIFIED: probe output]
- **Round trip fidelity:** the `.eml` is rebuilt, not byte-identical to what the sender's server produced (`Received:` and other transport headers are dropped except the three ids). Say so in the write-back text.
- **Time and size:** 3-317 ms for files up to 270 KB; no UI blocking concern after the drop.

If MPL is refused: reduce to the in-house reader described under *Alternatives*; the fallback `.eml` carries From/To/Cc/Subject/Date/Message-Id, text and HTML bodies, attachments, and no RTF-only bodies.

### Pattern 4: Dropping from Explorer, browsers and text (Q4)

- **Explorer.** `e.Data.GetData(DataFormats.FileDrop)` returns `string[]` of full paths from a real cross-process `CF_HDROP` drop (here with mixed `/` and `\` exactly as the source wrote them; normalise with `Path.GetFullPath`). WPF also advertises `FileNameW`/`FileName` auto-conversions (`GetFormats(true)`); use only `FileDrop`. "Exactly one": `string[].Length == 1`; folder vs file by `Directory.Exists`. A virtual file (no path) has no `FileDrop` at all, so rule (2) only fires for real paths. [VERIFIED: dragprobe `hdrop`]
- **URL formats as WPF returns them.** For `UniformResourceLocatorW`, `UniformResourceLocator` and `text/x-moz-url`, `e.Data.GetData(name)` returns a **`MemoryStream`** (not a string); `UniformResourceLocatorW` is UTF-16 with a trailing NUL (60 bytes for a 29-char URL), `UniformResourceLocator` is ANSI with trailing NUL, `text/x-moz-url` is UTF-16 `"<url>\n<title>"` without NUL. `text/uri-list` returned `null`. `UnicodeText` returns a `string`. [VERIFIED: dragprobe `url`] Decode with `Encoding.Unicode`/`Encoding.Default` (ANSI code page) and trim `'\0'`.
- **Sources of the title with no network access.**
  - Firefox: `text/x-moz-url` second line is the page title, and the virtual `.url` file is named after the title. [SOURCE-CLAIM: mozilla gecko-dev `widget/windows/nsDataObj.cpp`: "`<url> <linefeed> <page title>`", `CreateURLFilenameFromTextW` appends `.url`, `GetFileDescriptorInternetShortcutW` sets `cItems=1`, file descriptors HGLOBAL, contents HGLOBAL (IStream only after the target started an async operation)]
  - Chrome/Edge: a WPF forum listing shows `FileGroupDescriptorW`, `FileContents`, `text/html`, `text/x-moz-url`, `UniformResourceLocatorW`, `DragContext`, `DragImageBits` for a Chromium link drag; so `text/x-moz-url` (title) and the `.url` file name are the title sources there too. [SOURCE-CLAIM: forum/PR summaries returned by search, not read in full]
  - **A real Edge/Chrome drag could not be captured here**: Chromium started a drag from my probe page but the drop never reached my target window (the text landed in the terminal under it), cause unknown. Real-browser drops are a UAT item; the probe `rundrag-browser.ps1` exists. [UNVERIFIED]
- **Trap:** a browser link drag also carries `FileGroupDescriptorW` (the `.url` virtual file). Rule (1) must accept only `.msg`/`.eml` names; a `.url` name falls through to the URL rule (read `UniformResourceLocatorW` first; the `.url` file contents `[InternetShortcut]\nURL=` are the fallback). Otherwise every link drop would be treated as an email.
- Plain text: accept only if the whole trimmed string is a single http(s) address (`TargetClassifier`), else reject.

### Pattern 5: Opening targets (Q5, INTEG-01, ITEM-18, D-01)

**Classification (pure Core code, one class).** Test results for the shape rules of D-01 [VERIFIED: classify probe]:

| Stored text | `Uri.TryCreate(Absolute)` | Needed decision |
|-------------|---------------------------|-----------------|
| `C:\x y\a.txt`, `c:/x/a.txt` | succeeds as **`file`** scheme | **Not a URL**: a single letter before `:` is a drive. Decide by string shape, not by `Uri.Scheme` |
| `//server/share/a.txt`, `\\server\share\a.txt` | `file`, `IsUnc` (the backslash form fails `Uri` but `IsPathFullyQualified` is true) | Local (UNC) |
| `file:///C:/x%20y/a.txt`, `FILE://server/share/a.txt` | `file`; `LocalPath` decodes to `C:\x y\a.txt` / `\\server\share\a.txt` | Local after `uri.LocalPath` (never store the decoded form) |
| `http://...`, `HTTPS://EXAMPLE.COM`, `mailto:a@b.c?subject=x` | succeed, scheme lower-cased | Allowed URLs |
| `javascript:`, `ms-msdt:`, `search-ms:`, `data:`, `tel:` | succeed | **Refused** (not http/https/mailto) |
| `https:example.com` | fails | Refused (not well-formed) |
| `a:b`, `C:Windows\x`, `\Windows\x` | `a:b` fails; rooted but **not fully qualified** | Refuse: they resolve against the current directory/drive (`C:Windows\x` resolved under the probe's working directory); "rooted" in D-01 must mean *fully qualified* |
| `\\?\C:\x`, `\\.\C:\x`, `//?/C:/x` | `IsPathFullyQualified` is **true** | Refuse by prefix (`\\?\`, `\\.\`, `//?/`, `//./`, `\??\`): they bypass normalization (STATE hardening note W1) |
| `Files\2026\11\a.eml`, `www.example.com` | fail | Relative: only valid if it resolves inside `Files\` (so `www.example.com` is refused at the dialog, see Open Question 3) |

Shape test for a URL: `^[A-Za-z][A-Za-z0-9+.\-]+:` (two or more characters before the colon), applied to the trimmed text.

**Containment of a relative target** (verified matrix against `<Data>\Files\`, `filesRoot` = `GetFullPath(Files) + "\"`) [VERIFIED: shellprobe]:
- `GetFullPath` normalises `/`, `\\`, `.`, `..`, trailing dots (`a.eml.` becomes `a.eml`) and trailing spaces; case differs (`files\...\A.EML` stays) so compare with `OrdinalIgnoreCase`.
- `Path.Combine(data, @"\Windows\x")` and `Path.Combine(data, @"C:\Windows\x")` **discard `data`** (verified): classify first, never `Combine` untrusted rooted input.
- `Files\2026\11\a.eml::$DATA` (alternate data stream) passes the prefix test: refuse any relative target containing `:`.
- `Files` alone is *outside* but `Files\` is *inside* and means the folder itself: require `full != filesRoot` (a managed target is a file).
- 8.3 alias: `GetFullPath` expands a real short name to the long name (`SHELLP~1` to `shellprobe-...`); `FILES~1\...` is simply not inside and is refused. No special handling needed beyond the prefix test.
- **Junction/reparse points escape the prefix test**: with `Files\2026\junc` a junction to a folder outside, `GetFullPath` says "inside", `File.Exists` is true, `FileInfo.ResolveLinkTarget(true)` returns `null` (it only looks at the last component), but `GetFinalPathNameByHandle` on a handle opened with `FILE_FLAG_BACKUP_SEMANTICS` returns the real outside path. Final check: open the handle, read the final path, require it to start with the final path of the `Files` folder + `\`. Residual risk is low (planting a junction needs write access to the Data Path), so a component walk rejecting `FileAttributes.ReparsePoint` is an acceptable cheaper alternative; pick one and test it. [VERIFIED matrix; the policy choice is a recommendation]
- UNC and device paths for *absolute* targets are only classified, not confined (D-01 confines relative targets only). A UNC target to an unreachable server makes `File.Exists` slow: run existence checks off the UI thread.

**The mandatory association pre-check** (contradicts D-04, see Conflicts): [VERIFIED: shellprobe, mta probe]
- `Process.Start(new ProcessStartInfo(zzzFile) { UseShellExecute = true })` for a file with an unknown extension **returned normally and opened `OpenWith.exe` ("Scegli un'app")**; the same for the URL `foo-nonexistent://x` (two `OpenWith.exe` windows were left on the desktop and had to be closed by PID). No `Win32Exception`, no error 1155. `ErrorDialog` defaults to false and made no difference.
- Real errors: a missing file, a path whose directory is missing, and a path with an invalid character all throw `Win32Exception` with `NativeErrorCode == 2` (not 3); an empty file name throws `InvalidOperationException`. Catch both for notice 3b.
- `AssocQueryString` (shlwapi) with `ASSOCF_NOTRUNCATE | ASSOCF_INIT_IGNOREUNKNOWN` and `ASSOCSTR_EXECUTABLE`: `.docx` gives `...\LibreOffice\program\swriter.exe` (Word is installed but is not the default), `.txt` gives VS Code, `.pdf` Acrobat, `.eml` and `.msg` give `olk.exe` (the new Outlook), `.html` and the protocols `https`/`http` give Chrome, `.exe` gives `%1`; **no association gives HRESULT `0x80070483`** (`HRESULT_FROM_WIN32(1155)`) for `.zzz9`, for the protocol `mailto` (no mail handler registered on this machine), `javascript` and unknown schemes. Without `ASSOCF_INIT_IGNOREUNKNOWN` the same query for `.zzz9` returns `OpenWith.exe` as the "executable". **Fail closed**: any failure of the query means "no application" (3a for files, a 3b-style notice for URLs), never a launch.
- Check order for a launch: classify (refuse) → resolve and contain → exists (2a) → runs-code extension? confirmation (3d) → association (3a) → start (3b on any exception).
- Folders need no association check (Explorer is the default handler); check `Directory.Exists`. The folder check comes first: a folder named `x.exe` must not trigger the code prompt.
- Thread: `Process.Start` with `UseShellExecute=true` **works from a thread-pool (MTA) thread** (127 ms including the Open-with window; probe). So `Task.Run` the existence check and the launch and marshal the notice back; this keeps the UI alive on a dead UNC share. [VERIFIED]
- Long paths: .NET file APIs handled a 357-character path (create and `File.Exists`) [VERIFIED], but `app.manifest` has no `longPathAware` [VERIFIED: file read], so the shell launch of a path above 260 characters is UNVERIFIED; the slug limit (40) keeps managed names short.

**List of code-running extensions (D-01 asks for the final list).** The official Microsoft tables (KB 883260 Attachment Manager, KB 925330, Outlook blocked attachments) could not be retrieved in machine-readable form (the pages fetched did not include the tables), so the list below is **[ASSUMED]** from the widely published high-risk/blocked sets. It extends D-01's list; it is a confirmation prompt, not a block, so a false positive costs one click:
```
.ade .adp .app .application .appinstaller .appref-ms .appx .appxbundle .bas .bat .chm .cmd .com .cpl .csh .diagcab .diagpkg
.exe .fxp .gadget .hlp .hta .inf .ins .isp .its .jar .jnlp .js .jse .ksh .library-ms .lnk .msc .msh .msh1 .msh2 .mshxml
.msh1xml .msh2xml .msi .msix .msixbundle .msp .mst .ops .pif .plg .prf .prg .ps1 .ps1xml .ps2 .ps2xml .psc1 .psc2 .psd1
.psm1 .reg .scf .scr .search-ms .searchconnector-ms .settingcontent-ms .sct .shb .shs .theme .themepack .url .vb .vbe
.vbp .vbs .vsmacros .vsw .website .ws .wsc .wsf .wsh .xbap .xll .xnk
```
Rules: compare the last extension after `GetFullPath`, `OrdinalIgnoreCase`; an extension-less file is not in the list; macro-enabled Office files (`.docm`, `.xlsm`, ...) are deliberately *not* listed (Office asks itself); keep it in one `static readonly HashSet<string>` with a test that D-01's list is a subset. The confirmation reuses `ConfirmationDialogViewModel(heading, message, confirmLabel)` ("Open this file?", the file name, "Open"); give the initial focus to Cancel for this dialog (decision for the planner; the existing dialog's focus default is not verified).

### Pattern 6: Ctrl+Click on an embedded link in the editable RichTextBox (Q6, D-03)

Everything below was measured in a WPF probe with **real mouse and keyboard input** (`mouse_event`, `keybd_event`, `GetCursorInfo`) on this machine. [VERIFIED: wpfprobe]
- **Hit test:** `rtb.GetPositionFromPoint(point, snapToText: false)` returns `null` for the empty area right of a line, below the text, or right of the last inline, and a position whose `TextElement` parent chain contains the `Hyperlink` over the link text. With `snapToText: true` a point to the right of a link at the end of a paragraph still resolves to that link (false positive): **use `false`**.
- **Events:** with `IsDocumentEnabled=False`, `Hyperlink.Click` and `RequestNavigate` never fire; `Hyperlink.MouseLeftButtonDown` and the editor's `PreviewMouseLeftButtonDown` do.
- **Cursor:** `Hyperlink.Cursor` is ignored; the cursor over a link is the I-beam with or without Ctrl. Setting **`Editor.Cursor`** (Hand while Ctrl is down over a link, else I-beam) and calling `Mouse.UpdateCursor()` after each change gave the hand cursor; pressing Ctrl while the pointer rests on the link works when the window's `PreviewKeyDown`/`PreviewKeyUp` for Ctrl trigger the same update (the editor has focus; the handler runs through the tunnel). Releasing Ctrl or leaving the link restores the I-beam.
- **Caret:** a plain click on the link moved the caret (offset 64 to 18); an unhandled Ctrl+Click also moved it. **Handling `PreviewMouseLeftButtonDown` (`e.Handled = true`) when Ctrl is down and the point is over a link left the caret (64 to 64), the selection empty and the keyboard focus in the editor.**
- **Tooltip: not proven.** `Hyperlink.ToolTip`, a dynamically assigned `Editor.ToolTip`, and even a static `Editor.ToolTip` produced no `ToolTipOpening` in my automated hover (so the harness itself is not trustworthy for tooltips). UNVERIFIED. Fallback that needs no framework tooltip: a `ToolTip` control (`PlacementTarget = editor`, `IsOpen` set from `PreviewMouseMove` after a short `DispatcherTimer`) or a `Popup`; test it by the state `IsOpen`, check the look in UAT.
- The target is `link.NavigateUri?.OriginalString` (already what `ContentsLinks.TargetOf` does) [VERIFIED: file read].

```csharp
// In ContentsEditorView: one place for the three behaviours of D-03.
private void OnEditorPreviewMouseDown(object s, MouseButtonEventArgs e)
{
    var link = LinkAt(e.GetPosition(Editor));                       // GetPositionFromPoint(p, false) + parent walk
    if (link is null) return;
    var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
    if (Editor.IsReadOnly || ctrl)                                   // read-only page: a plain click opens
    {
        _page?.OpenLinkCommand.Execute(ContentsLinks.TargetOf(link));
        e.Handled = true;                                            // caret and selection stay as they were
    }
}
private void RefreshLinkCursor() { Editor.Cursor = OverLink() && Ctrl() ? Cursors.Hand : null; Mouse.UpdateCursor(); } // null restores the editor default I-beam
```
(`Editor.Cursor = null` restoring the default is an assumption to test; the probe assigned `Cursors.IBeam`.) Wire `PreviewKeyDown/Up` of Ctrl on the owning window or editor; do it in the view (pointer gestures may live in views, architecture 1.3), the open itself goes through the page's `OpenLinkCommand`.

### Pattern 7: Minimal empty `.docx` with System.IO.Packaging only (Q7, ITEM-14, D-12)

Known-good layout, **three parts plus the package-level types** (1 696 bytes): [VERIFIED: shellprobe `docx`]
```
[Content_Types].xml   Default xml = ...wordprocessingml.document.main+xml  (System.IO.Packaging writes the FIRST part's
                      extension as the Default, so settings.xml gets an Override; harmless, validated)
                      Default rels = application/vnd.openxmlformats-package.relationships+xml
_rels/.rels           rId1 officeDocument -> /word/document.xml
word/document.xml     <w:document xmlns:w=".../wordprocessingml/2006/main"><w:body><w:p/><w:sectPr>(pgSz 11906x16838, pgMar 1440)</w:sectPr></w:body></w:document>
word/settings.xml     <w:settings><w:compat><w:compatSetting w:name="compatibilityMode" w:uri="http://schemas.microsoft.com/office/word" w:val="15"/></w:compat></w:settings>
word/_rels/document.xml.rels   rId1 settings -> /word/settings.xml
```
```csharp
using var package = Package.Open(path, FileMode.CreateNew, FileAccess.ReadWrite);      // WindowsBase (App project only)
var doc = package.CreatePart(new Uri("/word/document.xml", UriKind.Relative), MainContentType, CompressionOption.Normal);
WriteUtf8(doc, "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:document xmlns:w=\"" + W + "\"><w:body><w:p/><w:sectPr>…</w:sectPr></w:body></w:document>");
package.CreateRelationship(doc.Uri, TargetMode.Internal, OfficeDocumentRel, "rId1");
var settings = package.CreatePart(new Uri("/word/settings.xml", UriKind.Relative), SettingsContentType, CompressionOption.Normal);
WriteUtf8(settings, "…<w:settings …><w:compat><w:compatSetting …w:val=\"15\"/></w:compat></w:settings>");
doc.CreateRelationship(settings.Uri, TargetMode.Internal, SettingsRel, "rId1");
```
Results: `Package.Open` reads it back (2 listed parts, relationships part is implicit); the Open XML SDK validator (probe only, `DocumentFormat.OpenXml 3.3.0`, Office2019) reports **0 errors**; **real Word 16** opened it hidden via COM (`Documents.Open` read-only): 1 paragraph, no repair prompt, and **`CompatibilityMode` 12 without `settings.xml`, 15 with it**: without the settings part the USER would see "[Compatibility Mode]" in Word's title bar; **LibreOffice** (headless, separate profile) converted it to PDF. [VERIFIED] WordPad and the Windows shell preview were not tried. D-12 says "content types plus one main document part with an empty body": add the settings part as well (a refinement, goes into the write-back list).

Write to `<name>.tmp` in the target folder, dispose the package (the file must be closed before Word launches), then `File.Move(tmp, final, overwrite: false)`. `System.IO.Packaging` is in **WindowsBase** (part of the WPF reference): the writer cannot live in `Todo2026.Core` (`net10.0`); put it in the App project and test it from the test project (which references App and has `UseWPF`). Do **not** add the NuGet package `System.IO.Packaging` (it would shadow the WindowsBase type and is not needed).

### Pattern 8: Managed file lifecycle (Q8, D-12, D-13, D-14)

- **Name:** `note-<yyyyMMdd-HHmmss>-<slug>.docx` / `email-<yyyyMMdd-HHmmss>-<slug>.eml` from the injected `TimeProvider` local time (architecture 1.3), in `<DataPath>\Files\<YYYY>\<MM>\` (`Directory.CreateDirectory` on demand). The fixed prefix means a name never starts with a reserved device name. **.NET happily created files named `CON`, `NUL.txt`, `aux`, `LPT9.eml`, `con.eml` (and Windows cannot easily delete them)** [VERIFIED], so the slug function still needs a test and the empty slug (all characters stripped) needs a fallback word ("untitled"). Slug: Unicode normalisation FormD, drop non-spacing marks, lower-case, keep `[a-z0-9]`, other runs become one `-`, trim `-`, cut at 40, never end with `.` or space (`note.` became `note`, `note ` collided with `note`: trailing dot/space are stripped by Win32).
- **Unique and atomic:** write the content to `<final>.tmp` in the same folder, then `File.Move(tmp, final, overwrite: false)`; an existing target throws `IOException` (HRESULT `0x800700B7`), so a collision (same second, same slug) is retried with `-2`, `-3`. `FileMode.CreateNew` on an existing path also throws `IOException` (`0x80070050`). Both verified. This reserves the name atomically; there is no check-then-create race.
- **Delete (`File.Delete`):** a missing file raises nothing (matches "a file that no longer exists is ignored"); a missing directory raises `DirectoryNotFoundException` (treat as gone); a **read-only** file raises `UnauthorizedAccessException`; a file held open by another process (Word keeps the `.docx` open) raises `IOException` with HRESULT `0x80070020` (sharing violation), also when the other handle only allows reading. [VERIFIED] Report these as "left on disk" per 3a/2b.3a. **Never clear the read-only attribute**: `SafetyScanTests` fails the build if any source file contains `File.SetAttributes`, `SetAccessControl`, `FileSystemAclExtensions`, `DirectorySecurity` or `FileSecurity`, **even in a comment** [VERIFIED: file read].
- **Save ordering (D-13):** `ItemEditService.Save` (one transaction incl. Links) then the page deletes the staged files; a failed Save deletes nothing; the deletion errors never fail the Save. Discard deletes the created-in-this-draft files best effort and closes anyway (2b.3a).
- **Where the sets live:** `CreatedFiles` and `StagedDeletions` belong to the page, not to the persisted ITEM. Spec *Undo Last Change* says a page-history step includes "the staging of a LINK removal", so an Undo of a Remove-with-delete must also unstage: the cleanest model is to carry `StagedDeletions` (immutable list of relative paths) in the `ItemDraft` snapshot (equality, not persisted by `ApplyTo`) so `Restore(snapshot)` already handles it, and `HasChanges` is true while anything is staged (Close spec: "including staged file deletions"). `CreatedFiles` is not undoable (Create FILE empties the page history; an email copy created by Add LINK stays on disk if that Add is undone, until Discard): record this as Open Question 6. After a successful Save both sets are cleared and the baseline re-based.
- **BKLG-08:** the managed files of an ITEM are those `Links` whose target classifies as managed (relative and inside `Files\`), each listed once; show file name and caption; three choices; `DeletePermanently(` is called once in `BacklogPageViewModel` (the architecture test counts it); the files are deleted afterwards, best effort, errors reported with the standard three-part notice.
- **Data Path source:** `StartupResult.DataPath` is registered as a singleton (`services.AddSingleton(startup)`) [VERIFIED: CompositionRoot read]; inject it into `IManagedFileStore`/`TargetOpener`, never re-resolve.

### Pattern 9: Links list UI (Q9, D-05, D-07, D-10)

- **Reorder:** `InsertionSlot.Compute(IReadOnlyList<(Top, Height)> cards, pointerY, sourceIndex)` returns `(Slot, TargetIndex)` and `LineY`, `AutoScrollStep` are pure [VERIFIED: file read]; they serve a vertical row list unchanged. Write a `LinkReorderController` with the structure of `TagReorderController` (read in part: press takes `CaptureMouse`, drag starts beyond `SystemParameters.MinimumHorizontalDragDistance`, `DragAdorner`-style ghost and 2 DIP line, a single `EndDrag` for every exit: drop, release outside, `Esc` consumed, lost capture, unloaded, list change, restored draft, dialog opened). `CardReorderController` (382 lines) was **not read in full**; the planner should open both and copy the closer one. The "x" and the pencil are buttons and never start a drag (same rule as the badge "x").
- **Page step:** `MoveLink(from, target)` calls `Edit($"Move LINK '{Short(caption)}'", draft => draft with { Links = draft.Links.Move(from, target) })`: `Edit` already makes an equal result a no-op, which is exactly the "drop at the current position does not mark the draft" rule [VERIFIED: `ItemPageViewModel.Properties.cs` read].
- **Drop target feedback (D-10):** `AllowDrop="True"` on the Links control only; `DragEnter` classifies once (`IDropReader.CanAccept`) and sets a view-model flag that drives the accent 2 DIP border and pale blue fill from tokens (no literals in XAML; `DesignTokenTests` pins `Tokens.xaml`, so new tokens need that test updated); `DragOver` sets `e.Effects` and `e.Handled = true`; `DragLeave`/`Drop` clear it. With real cross-process OLE drags WPF delivered `DragEnter`, `DragOver` and `Drop` and honoured `e.Effects` (the drop completed with `DoDragDrop effect=7` after I set `Effects = AllowedEffects`) [VERIFIED]; the Copy/None cursor appearance itself I did not inspect (UNVERIFIED, UAT).
- **D-09 vs D-10 inconsistency (flag):** when `DragOver` returns `DragDropEffects.None` OLE never calls `Drop`, so the "Drop one file, folder, web address or email at a time." notice of D-09 can never appear for a rejected drop, and the spec (*Add LINK (Drag and Drop)* 1a/1b) says the SYSTEM "rejects the drop and shows a message". Recommendation: return Copy without highlight for recognisable-but-invalid drops (several items, an unsupported virtual file) so `Drop` fires and shows the notice; return None only for data with none of the known formats. Needs one sentence in CONTEXT/spec (Open Question 3).
- **Keyboard map and Tab stops:** ui-ux-specs 1.10 ("Only interactive controls are Tab stops; pages, cards, lists and hosts never are") and 2.4 (Up/Down only among Title, Description, Tags, Contents) [VERIFIED: file read]. The row container and the list host are `Focusable=False`; the caption (a link-styled Button so Space/Enter open it), the pencil, the "x" and the two bottom buttons are Tab stops; the grip is a drag handle with `Focusable=False`; do **not** extend the Up/Down map to the Links. In read-only mode the pencil, "x", grip and both buttons are disabled (and a disabled Button is skipped by Tab), the caption stays enabled. Extend `TabStopTests`' walk to a page with links and `NoFocusableElement_KeepsTheDefaultFocusVisual` to the new styles (both existing tests audit the live visual tree [VERIFIED: file read]).
- **Dynamic UIA:** STATE records that UI Automation exposure is lazy for dynamic lists (a raw-view walk is needed after inserts); give rows automation ids (`ItemPage.Link.Open`, `.Edit`, `.Remove`) and let the smoke helper walk the raw view as in Phase 4.
- **Registry rows to add** (with `ActionRegistryConformanceTests`/`Phase4ActionRowsTests` pattern): `EditItem.AddLink:Manual`, `EditItem.AddLink:CreateAndLink`, `EditItem.EditLink` (trigger text includes "Ctrl-click on the row"), `EditItem.RemoveLink`, `EditItem.MoveLink` (shortcut `Esc` while dragging), `EditItem.OpenLink`; existing rows for comparison use `new ActionDefinition(Id, Surface, Label, Shortcuts, Trigger)` and are listed in `All` [VERIFIED: ActionRegistry read].

### Anti-Patterns to Avoid
- **"Has `FileGroupDescriptorW` therefore an email."** Browser link drags carry a `.url` virtual file; decide on the file name extension (`.msg`, `.eml`).
- **Reading `FileContents` in `DragOver`/`DragEnter`**, or off the UI thread through the WPF `DataObject` (the RPC proxy is bound to the STA that received it).
- **Deciding "no association" from an exception.** There is none (verified); the Open-with dialog appears instead.
- **`Uri.Scheme == "file"` as the test for a local path** (a drive letter parses as `file`) and **`Path.Combine` with untrusted text**.
- **A temp file with the mail in clear text** to bridge IStorage to MsgReader; copy in memory.
- **Hardcoding `explorer.exe`, `winword.exe`, `outlook.exe`** anywhere (INTEG-01); the string-scan style tests of this repo would be a natural place to add a check.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Parse a `.msg` | A compound-file + MAPI property reader | MsgReader 6.2.1 | Code pages, RTF/HTML bodies, nested messages, recipients tables; 12/12 real files converted |
| Write RFC 822 | String-concatenated headers and MIME parts | MimeKitLite 4.18.1 (`BodyBuilder`, `MessagePart`, `WriteTo`) | RFC 2047 encoded words (verified for `è`, `日本`), boundaries, inline `cid:` parts |
| RTF to HTML | A converter | RtfPipe via MsgReader (`Rtf.ToHtml`) for RTF-only bodies | Deceptively large grammar |
| IStorage to bytes | Walking the storage by hand | `IStorage.CopyTo` into an `ILockBytes`-backed docfile | Two OS calls; keeps streams and sub-storages intact |
| Is there an app for this file/URL | Registry reads under `HKCR` | `AssocQueryString` (`ASSOCF_INIT_IGNOREUNKNOWN`) | UserChoice hashes, per-user defaults, UWP handlers |
| Launch | `explorer.exe`/`cmd /c start` | `Process.Start` with `UseShellExecute=true` | INTEG-01; no quoting or `&` injection |
| Real path of a possibly junctioned file | `GetFullPath` alone | `GetFinalPathNameByHandle` (or a reparse-point walk) | Verified bypass |
| Unique file name | `File.Exists` loop | `File.Move(tmp, final, overwrite:false)` + retry on `IOException` | Atomic, no race |
| `.docx` validation in the product | OpenXML SDK | Nothing; the three-part package is validated once in the probe and pinned by a structure test | Avoids a dependency (D-12) |
| Drag ghost, insertion line, slot maths | New drag code | `InsertionSlot`, `DragAdorner`, the `TagReorderController` structure | Already tested in Phase 2 and 4 |
| Confirmation, three-part notice | New dialog chrome | `ConfirmationDialogViewModel`, `NotificationCenter`, `StoreFailure.Describe` | Established look and focus rules |

**Key insight:** every part of this phase that touches the outside world fails in ways the happy path hides (code pages, Open-with dialogs, junctions, virtual files that look like emails). Each needs a test that uses the *real* failing input, not a synthetic one.

## Common Pitfalls

### Pitfall 1: MsgReader throws on real Outlook messages unless the code-page provider is registered
**What goes wrong:** `TypeInitializationException: The type initializer for 'MsgReader.Rtf.Font' threw an exception` with inner `ArgumentException: 'Windows-1252' is not a supported encoding name`. 11 of 12 real Outlook `.msg` files failed; only a fixture without RTF/ANSI content passed. [VERIFIED: convsamples, first run]
**Why:** .NET Core has no Windows code pages until `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` is called (the provider is in the shared framework, no package).
**How to avoid:** register once in the converter's static constructor (and a test that converts a **real** Outlook-authored sample in a fresh process state). MsgKit-made fixtures hide this bug.
**Warning signs:** only some mails fail; HTML-only synthetic mails pass.

### Pitfall 2: "Open with" instead of an error
**What goes wrong:** a file without association or an unknown scheme opens a Windows dialog, success is reported, nothing is opened, and the planned alternate flow 3a never runs. [VERIFIED]
**How to avoid:** pre-check with `AssocQueryString`, fail closed; a test per outcome with the fake `IFileAssociation`; a hands-on UAT step with an extension nobody handles.

### Pitfall 3: Link drags from browsers classified as emails
See Anti-Patterns. A test with a fake data object that has `FileGroupDescriptorW` (`page.url`) + `UniformResourceLocatorW`.

### Pitfall 4: `cfFormat` is a `short`
Registered clipboard formats are ids ≥ 0xC000, which are **negative** as `short`; comparing with an `int`/`uint` id never matches (my source object silently returned `DV_E_FORMATETC` until I cast). Compare `(short)id == formatetc.cfFormat`.

### Pitfall 5: Path policy gaps
`C:Windows\x` (drive-relative), `\Windows\x`, `\\?\`/`\\.\`/`//?/` prefixes, `a.eml::$DATA`, `Files\` (the folder itself), `Path.Combine` discarding its first argument, junction inside `Files`, UNC targets that hang `File.Exists`. All verified above; each becomes a row of the `TargetClassifier`/`ManagedPath` test corpus (extend the Phase 4 style reject corpus).

### Pitfall 6: Rejected drops can show no message
`DragDropEffects.None` in `DragOver` suppresses `Drop` (see Pattern 9, Open Question 3).

### Pitfall 7: Stale hand cursor and tooltip
The editor's `Cursor` stays Hand if Ctrl is released after focus left the window; reset it on `LostKeyboardFocus`, `Deactivated`, `MouseLeave`. Tooltip behaviour was not proven; test by `IsOpen`, check by eye.

### Pitfall 8: The first `.docx` opens in Compatibility Mode
Without `word/settings.xml` (compat 15) Word shows "[Compatibility Mode]" (verified: mode 12). Include the settings part; a structure test pins the three parts and the compat value.

### Pitfall 9: Existing architecture and safety tests constrain new code
- `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath`: the set of `src` files that contain both `ItemRepository` and `.Delete(` must stay exactly `BacklogService.cs, ItemRepository.cs`, the set containing `DeletePermanently(` exactly `BacklogPageViewModel.cs, BacklogService.cs`, and the page has exactly one `DeletePermanently(` call [VERIFIED: file read]. `File.Delete(` contains `.Delete(`: **any new file that mentions `ItemRepository` and deletes a file breaks the test** (for example putting file deletion into `ItemEditService.cs`). Keep `ManagedFileStore` free of the word `ItemRepository`; call it from the page view model (file already in the expected list for `DeletePermanently(` but it must not mention `ItemRepository`; check by running the test).
- `OnlyStoreFile_ConstructsTheDatabase`, `Repositories_ReceiveTheDatabaseByConstructor`, `ViewModels_DoNotUseAServiceLocator` stay valid (no `IServiceProvider` in view models).
- `SafetyScanTests`: no `File.SetAttributes`/ACL APIs/`DirectorySecurity` text anywhere in `src`, `app.manifest` stays `asInvoker`.
- Analyzer set (`latest-recommended`, warnings as errors): internal P/Invokes, PascalCase constants, no `StringBuilder` in P/Invoke signatures (CA1401, CA1707, CA1838 observed).

### Pitfall 10: `ItemDraft` equality and the Save no-op test
`ItemEditService.Save` skips the write when `ItemDraft.From(current) == normalized` (read). `Links` must compare by sequence (a `LinkList` like `TagList`), and `StagedDeletions` (if carried in the draft) must be ignored by `From(item)` but still make the draft unequal, otherwise a Save with only a staged deletion would be treated as "no change" and delete nothing; decide and test it.

### Pitfall 11: The stored Contents allowlist (D-15) must match what the editor writes
`XamlWriter` output for the editor's own features (probe with bold, italic, underline, named and RGB colours, background, link, list) [VERIFIED: xamlattrs]: `FlowDocument` has `AllowDrop="True"` and `NumberSubstitution.CultureSource="User"`; `Run` has `FontWeight="Bold"`, `FontStyle="Italic"`, `Foreground="#FFB02020"`, `Background="#80FFEE99"` and `xml:space="preserve"`; **named brushes are written as `#AARRGGBB` too** (`Brushes.Red` became `#FFFF0000`); `Hyperlink` has `NavigateUri` only; `TextDecoration` has `Location="Underline"`. Recommended value grammars: colours `^#(?:[0-9A-Fa-f]{3}|[0-9A-Fa-f]{4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$` (plus a named-colour list if D-15's "named color" is kept; a bare word without space, colon or slash cannot become a `ContextColor` URI); enums by closed lists (`FontWeight`, `FontStyle`, `Location`, `CultureSource`, `AllowDrop`, `space`); `NavigateUri` any string up to a length cap with no leading `{`, validated again at open time. Refuse `FontFamily`, `Command`, `CommandParameter`, `CommandTarget`, `TargetName` and every unknown attribute. Drive the list from `ContentsCorpus` (every case must still pass) plus the auditor's probes, as D-15 says. Attributes the editor could emit for lists/paragraph formatting (`MarkerStyle`, `StartIndex`, `Margin`, `TextIndent`, `TextAlignment`, listed in 04-REVIEW WR-01) did not appear in my sample; derive them from a list-and-indent probe before refusing them (a stored document the editor wrote must never be refused).

### Pitfall 12: Message-Id leaks the host name
Observed `...@cmelchiorrepc`. Set a fixed domain when the MSG has no Message-Id.

### Pitfall 13: The new Outlook may hand over a temp file path
If `CF_HDROP` of a temp `.eml` arrives, rule (2) would create a LINK to a file Outlook deletes later. See Open Question 2.

### Pitfall 14: Publish output
`scripts/publish.ps1` asserts a fixed file list; add the new DLLs and the licence file, set `SatelliteResourceLanguages` to `en`, and re-run publish (the probe proved the exe works from the publish folder).

## Conflicts and flags (not silently changed)

| # | Where | Conflict / risk | Proposed handling |
|---|-------|-----------------|-------------------|
| F1 | CONTEXT D-04 vs verified behaviour | "Win32 error 1155 maps to alternate flow 3a" cannot happen: `Process.Start` shows the Open-with dialog and returns | Association pre-check (Pattern 5); wording of D-04 goes into the write-back list; no spec change needed (the spec says "no application is associated" without a mechanism) |
| F2 | CONTEXT D-11 ("both MIT") vs nuspec data | MsgReader's closure includes OpenMcdf MPL-2.0, UTF.Unknown MPL-1.1, RtfPipe without licence metadata | Decision request to the USER with the licence table (above); fallback: in-house reader |
| F3 | CONTEXT D-12 vs fact | `System.IO.Packaging` is in WindowsBase (App/tests), not in `net10.0` Core; no `settings.xml` means Compatibility Mode | Writer in App; add the settings part; write-back note |
| F4 | CONTEXT D-09 vs D-10, spec 1a/1b | None effect prevents Drop, so no rejection notice | Copy-without-highlight for recognisable-but-invalid drops (Open Question 3) |
| F5 | CONTEXT D-06 | Heroicons v2.2.0 has no `globe`; use `globe-alt` | Pin `globe-alt` (hashes below) |
| F6 | CONTEXT canonical refs | `Icons.README.md` is at `src/Todo2026.App/Resources/Icons.README.md` (not `Resources/Tokens/`) [VERIFIED: find] | Use the real path; extend the same README |
| F7 | CONTEXT D-11(1) | "No Outlook on this machine" is true for classic Outlook; the **new Outlook is installed** and needs only a free account, so the new-Outlook behaviour *can* be observed by the USER | Offer the logger (Pattern 1) |
| F8 | spec *Add LINK (Manual)* / *Edit LINK* vs D-02 | "A Target that is neither a local path nor such a URL keeps the dialog open": a managed LINK's relative target (`Files\2026\11\x.eml`) is shown in the Edit dialog and must be accepted unchanged | Accept a relative target iff it resolves inside `Files\`; refuse other relative text (Open Question 3 covers the wording) |
| F9 | spec 1.5 / architectural-decisions 1.2 | The library line "Outlook email conversion ... to be selected" is still open | Write-back after the USER confirms: MsgReader + MimeKitLite, versions, licences |

## Code Examples

The load-bearing snippets are inline in Patterns 2, 3, 6 and 7. Two more that the planner will want:

```csharp
// AssocQueryString (App, internal). hr 0x80070483 = HRESULT_FROM_WIN32(ERROR_NO_ASSOCIATION). Verified values: Pattern 5.
[LibraryImport("shlwapi.dll", EntryPoint = "AssocQueryStringW", StringMarshalling = StringMarshalling.Utf16)]
private static partial int AssocQueryString(uint flags, int str, string assoc, string? extra, Span<char> output, ref uint length);
internal bool HasHandler(string extensionOrProtocol)        // ".docx" or "https"
{
    uint len = 1024; Span<char> buffer = stackalloc char[1024];
    return AssocQueryString(AssocfNotTruncate | AssocfInitIgnoreUnknown, AssocStrExecutable, extensionOrProtocol, null, buffer, ref len) == 0;
}
```
```csharp
// Containment of a relative managed target (Core + a thin file-system part). Rejects ':' (ADS), rooted text, the folder itself.
public static string? ResolveManaged(string dataPath, string relative)
{
    if (relative.Length == 0 || relative.Contains(':') || Path.IsPathRooted(relative)) return null;
    var root = Path.GetFullPath(Path.Combine(dataPath, "Files")).TrimEnd('\\') + "\\";
    var full = Path.GetFullPath(Path.Combine(dataPath, relative));
    return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) && full.Length > root.Length ? full : null;
    // then, off the UI thread: compare GetFinalPathNameByHandle(full) with that of the Files folder (junction check)
}
```
(`LibraryImport` needs `AllowUnsafeBlocks`? The source generator does not require it for these signatures; if the build complains, use `DllImport` with `internal` + the analyzer fixes.)

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| Classic Outlook, virtual `.msg` via `IStorage` | New Outlook (WebView2): Chromium drag, async, formats unclear | 2023-2026 | Cannot assume the classic formats; keep the reader tolerant |
| WinForms/WPF cannot take async drops | .NET 10 WinForms `IAsyncDropTarget`; WPF none found | .NET 10 (May 2025 PR) | A WPF fix would need a custom `IDropTarget`; out of scope |
| MimeKit single package | MimeKit 5.0.0 splits into `MimeKit.Core` + `MimeKit.Cryptography` (2026-11-10) | Nov 2026 | Pin MimeKitLite 4.18.1 now, revisit |
| MsgReader on .NET Standard | MsgReader 6.2.1 has a `net10.0` asset, depends on OpenMcdf 3.x (MPL-2.0) | Nov 2026 | Licence note |
| `UseShellExecute` errors for no association (older assumption) | Open-with dialog, success returned (this machine, Windows 11 26300 build) | n/a | Pre-check |

**Deprecated/outdated:** `UCOMIStorage` (removed from .NET; declare `IStorage` yourself); `Process.Start(string)` with `UseShellExecute=false` defaults (not applicable on .NET Core).

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | MPL-2.0/1.1 obligations summarised as "ship unmodified DLL, keep notices, offer source" | Standard Stack | Legal misreading; mitigated by asking the USER and optionally a quick licence review |
| A2 | Classic Outlook offers `FileContents` as `TYMED_ISTORAGE` per `lindex`, with a `FileGroupDescriptorW` of N entries; private `RenPrivate*` formats exist | Pattern 1 | The reader tries ISTORAGE, ISTREAM, HGLOBAL in turn and does not depend on the `RenPrivate*` names, so impact is small |
| A3 | The source data object is valid only during `Drop` | Pattern 2 | If it stays valid, reading could be deferred; reading in `Drop` is still correct |
| A4 | A slow Outlook blocks the UI thread during `GetData` | Pattern 2 | Wait cursor plus size cap already mitigate; could need a progress hint |
| A5 | Contents of the executable-extension list | Pattern 5 | A missing extension skips a confirmation; low |
| A6 | Chromium/Edge/Chrome offer `text/x-moz-url` and a `.url` virtual file; Firefox per its source | Pattern 4 | Titles missing for some browsers: caption falls back to the URL (spec allows) |
| A7 | `Editor.Cursor = null` restores the I-beam | Pattern 6 | Assign `Cursors.IBeam` explicitly (that is what the probe did) |
| A8 | Copy/None cursor look and `DragOver` feedback visuals | Pattern 9 | UAT item |
| A9 | Shell launch of paths over 260 characters fails without `longPathAware` | Pattern 5 | Managed names are short; absolute LINK paths are the USER's |
| A10 | New Outlook behaviour (all of it) | Pattern 1 | Drops from it end as a notice instead of a LINK; the USER's logger run resolves it |
| A11 | MsgReader on encrypted/signed/S-MIME mail | Pattern 3 | Mapped to flow 5a by exception/type check; no fixture exists |
| A12 | Thunderbird/Windows Mail virtual `.eml` (IStream/HGLOBAL) works through the `.eml` branch | Pattern 2 | Bonus path; only affects non-Outlook clients |
| A13 | The 64-bit-only publish (`win-x64`) is the only target | Pattern 2 | COM interop shapes assume x64 pointers (probe ran x64) |

## Open Questions (RESOLVED)

1. **MPL/unlicensed dependencies (D-11(2)).** Known: OpenMcdf MPL-2.0, UTF.Unknown MPL-1.1, RtfPipe MIT only per its GitHub page. Unclear: whether the USER counts weak copyleft as "free". Recommendation: ask once with the table; otherwise the in-house reader (MimeKitLite only), accepting ~400 lines and no RTF-only bodies. RESOLVED: D-20 accepts MsgReader + MimeKitLite with OpenMcdf, UTF.Unknown and RtfPipe as "free to use" and keeps the in-house reader as the alternative; the USER confirms or overrules at the blocking checkpoint of plan 05-07 Task 3 before plan 05-10 installs anything (D-20).
2. **New Outlook.** Known: sources conflict; WPF has no async drop; the app is installed here. Unclear: formats, whether a temp `.eml` arrives through `CF_HDROP`. Recommendation: ship classic-only with a fail-safe notice; ask the USER to run the logger with a free account (10 minutes); decide the temp-file rule from the log. RESOLVED: classic-Outlook support with the fail-safe 5a notice, the temp-folder rule for a single .eml/.msg file, and the logger run as an optional UAT item (D-21).
3. **D-09 vs D-10 vs spec 1a/1b, and relative targets in the dialog (F4, F8).** Recommendation as in Pattern 9 and F8; record one line in the specs. RESOLVED: Copy effect without highlight for a recognisable but unacceptable drag, the rejection notice at Drop, and relative targets accepted only inside Files\ (D-09, D-10, D-18, D-23).
4. **When to parse the MSG.** Spec 5a is worded under "creating the copy"; the caption default needs the subject, so the MSG is parsed at Drop (cheap). Recommendation: if parsing at Drop fails, show the 5a notice at once and open no dialog (same observable outcome: no LINK, draft unchanged). RESOLVED: parsed at Drop; a failure shows the 5a notice at once and opens no dialog (D-22).
5. **Dialog target text for an email.** The `.eml` does not exist until Confirm; show "Email (saved as an .eml copy)" or the planned relative path; compute the final name at Confirm. RESOLVED: the read-only Target text "Email (saved as an .eml copy)"; the final name is computed at Confirm (D-22).
6. **Undo and the file sets.** Recommendation: staged deletions travel in the draft snapshot (Undo unstages); created files do not (Discard deletes them all; an undone Add leaves an orphan until then). Confirm. RESOLVED: staged deletions travel in the draft snapshot, created files do not (D-24).
7. **Initial focus of the "Open this file?" dialog** (Cancel recommended). RESOLVED: Cancel has the initial focus (D-17).
8. **Tooltip implementation** (Pattern 6): try the framework tooltip in a real window first, else the manual `ToolTip`. RESOLVED: framework tooltip in a real window first, else a manual ToolTip; the tooltip is a UAT item (D-25).

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | build, probes | yes | 10.0.403 (`global.json` 10.0.100, `latestFeature`) | - |
| nuget.org | restore of MsgReader, MimeKitLite | yes (restore and `dotnet list package --vulnerable` worked) | - | The build machine's vulnerability feed may be unreachable (NU1900 tolerated) |
| Microsoft Word | UAT of "New document", compat check | yes (Office16 click-to-run); **not** the default `.docx` handler here (LibreOffice is) | 16 | LibreOffice |
| LibreOffice | `.docx` smoke conversion | yes | `C:\Program Files\LibreOffice` | - |
| Classic Outlook | real drag | **no** | - | Fixtures + fake data object (D-11) |
| New Outlook (`olk.exe`) | observe new-Outlook drag | yes, 1.2026.1103.200 | free account needed | - |
| Edge, Chrome | URL drag UAT | yes (both); Firefox no | - | - |
| Windows | Open-with behaviour | Windows 11 10.0.26300, Italian UI | - | - |

**Missing with no fallback:** none. **Missing with fallback:** classic Outlook (fixtures), Firefox (source claim).

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | MSTest 4.5.2 (`Directory.Packages.props`), categories `Unit` and `Wpf` |
| Config file | `tests/Todo2026.Tests/Todo2026.Tests.csproj` (`net10.0-windows`, `UseWPF`, references Core and App) |
| Quick run command | `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --filter "FullyQualifiedName~Links|FullyQualifiedName~Target|FullyQualifiedName~Managed|FullyQualifiedName~Drop|FullyQualifiedName~Msg|FullyQualifiedName~Docx|FullyQualifiedName~ContentsXaml"` (name the new classes accordingly) |
| Full suite command | `scripts/verify.ps1` (build + all tests); then `scripts/publish.ps1`; then `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All` by the USER, hands off |

Known flake class on a live desktop (STATE): some WPF tests depend on real focus; run on an idle desktop.

### Phase Requirements to Test Map
| Req ID | Behavior | Test Type | Automated Command / Method | Exists? |
|--------|----------|-----------|----------------------------|---------|
| ITEM-11 | Caption/Target required, duplicates allowed, append at end, history step name | unit (Core `LinkRules`, `LinkList`, `ItemDraft`), WPF (view model + dialog) | `…~LinkList`, `…~LinkDialog` | Wave 0 (new) |
| ITEM-12 | One file/folder/URL/email accepted; several/unsupported rejected; `.url` virtual file is not an email | unit with fake `ComTypes.IDataObject`; WPF: Links control drop handler called with a `DataObject` (no OLE) | `…~DropReader` | Wave 0 (fake data object from the probe) |
| ITEM-12 (real) | A real OLE drop of a file and a URL reaches the control | smoke: helper process with WinForms `DoDragDrop`, real mouse | `smoke-phase1.ps1 -Scenario Links` (optional extra) | no; recommended |
| ITEM-13 | `.eml` created at Confirm only, under `Files\YYYY\MM`, relative target; Cancel leaves nothing; converter on real and synthetic `.msg`, RTF-only, nested | unit (temp folder, fixtures) | `…~MsgEml`, `…~ManagedFileStore` | Wave 0 (fixtures with provenance) |
| ITEM-13 (real) | A real Outlook drag | **UAT only, unverified** (classic: not available; new: logger run) | - | - |
| ITEM-14 | `.docx` structure (3 parts, compat 15), association pre-check abort leaves nothing, launch failure deletes file, page history emptied | unit + WPF with fake launcher | `…~Docx`, `…~CreateFile` | Wave 0 |
| ITEM-14 (real) | Word/LibreOffice opens it, no "Compatibility Mode" | UAT | - | - |
| ITEM-15/16/17 | Edit keeps position; Remove 2-choice vs 3-choice dialog, staged deletion; reorder, Esc, equal drop = no change | WPF (view models, controller with scripted pointer as in `TagReorderControllerTests`), smoke (real grip drag, Esc) | `…~LinkReorder`, smoke `Links` | Wave 0 |
| ITEM-18 / INTEG-01 | Classification table; refused schemes and paths; 2a, 3a, 3b, 3c, 3d; nothing launched on refusal; no hardcoded app | unit with fake `ITargetLauncher`/`IFileAssociation`; a scan test for `explorer.exe`/`winword` strings | `…~TargetClassifier`, `…~TargetOpener` | Wave 0 |
| ITEM-18 (real) | URL, folder, file really open; no-association shows a notice, not Open-with | UAT (the USER, with an unhandled extension) | - | - |
| Ctrl+Click (D-03) | Hit test, handled click keeps caret, cursor state, read-only plain click | WPF test calling the handlers with constructed events (hit test is geometric, as in my probe) + real-input check in smoke | `…~ContentsEditorLink` | Wave 0 |
| ITEM-19 | Save writes Links in one transaction, then deletes staged files; failed Save deletes none; delete failure is reported, Save stands | unit (temp folder, locked file via `FileShare.None`) | `…~ItemEditService`, `…~SaveFiles` | extend existing |
| ITEM-20 | Close/Discard deletes created files, leftovers reported (2b.3a) | WPF + unit | `…~ItemPageClose` | extend existing |
| BKLG-08 | 3-choice dialog, record first then files, leftovers reported, one `DeletePermanently(` call | WPF + the architecture tests | `…~ArchiveDeleteFlow`, `…~ItemDeletion_HasExactlyOneUserPath` | extend existing |
| INTEG-02 | FileDrop `string[]` handled | unit (fake) + smoke helper (real) | as ITEM-12 | Wave 0 |
| D-15 (05-01) | Attribute-value allowlist; corpus still passes; auditor probes rejected; `Save` validates Contents | unit | `…~ContentsXaml`, `…~ItemEditService` | extend existing |
| Registry rows | Six new rows match the spec table | unit | `ActionRegistryConformanceTests`, `Phase4ActionRowsTests` pattern | extend |

### Sampling Rate
- **Per task commit:** the quick filter above for the touched area (seconds).
- **Per wave merge:** `scripts/verify.ps1`.
- **Phase gate:** `verify.ps1` green, `publish.ps1` green, USER's hands-off `smoke … -Scenario All` (D-16), then UAT.

### Wave 0 Gaps
- [ ] `tests/Todo2026.Tests/Support/FakeDataObject.cs`: the probe's `FakeDataObject` (formats with TYMED/lindex, IStorage from a `.msg` file) as a test helper; plus `FakeTargetLauncher`, `FakeFileAssociation`, `FakeManagedFileStore` failures.
- [ ] Fixtures: 3 to 4 real Outlook-authored `.msg` (nested message, RTF, HTML+attachment, special characters) from the MsgReader repository `MsgReaderTests/SampleFiles` (MIT) committed under a fixtures folder with a README recording URL, commit, SHA-256 and licence; they contain third-party sample names and addresses, so the USER may prefer to author synthetic ones (they will *not* reproduce Pitfall 1) [decision for the USER]; synthetic ones come from MsgKit run once outside the repo.
- [ ] Test for the code-page registration through a real sample.
- [ ] Drop-format logger script (`scripts/`, not shipped) based on the probe.
- [ ] Smoke scenario `Links` in `scripts/smoke-phase1.ps1`.

**UAT-only / unverifiable here:** real classic-Outlook drag, new-Outlook drag, Edge/Chrome/Firefox link drags and their titles, real Word/LibreOffice launch from "New document", opening a URL, a folder and a file, the Open-with absence for an unhandled extension, hand cursor and tooltip look, Word title bar without "Compatibility Mode".

## Security Domain

`security_enforcement` is enabled (absent in config = enabled; ASVS level 1, block on high) [VERIFIED: `.planning/config.json` read].

### Applicable ASVS Categories
| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication / V3 Session | no | single-user offline (architecture 1.6) |
| V4 Access Control | no | - |
| V5 Input Validation | **yes** | `TargetClassifier` scheme/shape allowlist; `ManagedPath` containment; D-15 attribute-value allowlist; caption/target rules in Core before any write (same style as `TagRules`) |
| V6 Cryptography | no | none implemented (S/MIME mail is refused, not decrypted) |
| V12 Files and Resources | **yes** | path traversal (`..`, ADS, device paths, junctions), untrusted file execution (confirmation list, no blocking), no network access for titles, size cap on dropped mail, no clear-text temp copy |
| V14 Configuration / dependencies | **yes** | pinned versions, licences recorded, `dotnet list package --vulnerable` clean, NU1901-NU1904 stay errors |

### Known Threat Patterns
| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Stored link target `javascript:`/`ms-msdt:`/`search-ms:` opened by Ctrl+Click | Elevation of privilege | scheme allowlist http/https/mailto, nothing else launched (D-01) |
| Tampered store with `..\..\Windows\...` or a junction under `Files` | Tampering | containment + final-path check |
| Stored XAML attribute value triggers outbound request/UI hang (R-1) | Info disclosure / DoS | value allowlist, refuse `FontFamily`, `Command`; `Save` validates Contents (R-4) |
| Dropped `.msg` crafted to exhaust memory or crash the parser | DoS | byte cap, exception to flow 5a, conversion off the UI thread |
| `ExternalReferencePath` attachments in a `.msg` | Info disclosure | never call `ResolveExternalReference`; skip those attachments |
| Mail copy left in `%TEMP%` | Info disclosure | in-memory IStorage copy; temp `.tmp` only in `Files\YYYY\MM` and moved |
| Message-Id with local host name in a managed `.eml` | Info disclosure | fixed domain |
| Open-with dialog or code execution through a surprising association | Spoofing/EoP | pre-check, confirmation list, `.lnk`/`.url`/`.library-ms` included |
| Hostile `.docx` name (reserved device name) | Tampering | fixed prefix + slug tests |

## Sources

### Primary (HIGH confidence: reproduced here or read in the repo)
- Probes in `...\scratchpad\p5\`: `msgprobe` (MsgKit fixtures, MsgReader, MimeKit, RTF fallback, self-contained publish), `convsamples` (12 real `.msg`, MimeKitLite and MimeKit.Core), `dragprobe` (cross-process OLE drag, FakeDataObject, URL/FileDrop/virtual-file reading), `shellprobe` (AssocQueryString, ShellExecute behaviour, path matrix, junction, file lifecycle, reserved names, minimal docx + OpenXml validator), `mta` (thread-pool launch), `wpfprobe` (hit test, cursor, caret, tooltip), `xamlattrs`, `classify`, `analyzer-check`, `word-open.ps1` (real Word), LibreOffice headless conversion.
- Repo files read this session: `Directory.Packages.props`, `scripts/publish.ps1`, `.specs/*` sections listed in the task, `ItemEditService.cs`, `ItemDraft.cs`, `Link.cs`, `ContentsEditorView.xaml(.cs)`, `ContentsLinks.cs`, `LinkDialogViewModel.cs`, `ContentsXaml.cs`, `ItemPageViewModel*.cs`, `ItemPageView.xaml`, `InsertionSlot.cs`, `TagReorderController.cs` (first 200 lines), `ArchitectureTests.cs`, `SafetyScanTests.cs`, `ActionRegistry.cs` (lines 255-394), `CompositionRoot.cs`, `04-SECURITY.md`, `.planning/config.json`.
- NuGet flat container nuspecs and search API (versions, licences, dependencies, download counts, publish dates).

### Secondary (MEDIUM confidence: cited, not reproduced)
- github.com/Sicos1977/MSGReader (README: MIT, readers, no EML export); github.com/erdomke/RtfPipe (MIT, `Rtf.ToHtml`); github.com/openmcdf/openmcdf (MPL-2.0, net10 target).
- gecko-dev `widget/windows/nsDataObj.cpp` (Firefox URL formats, `.url` virtual file, title after the linefeed).
- learn.microsoft.com/answers/questions/1667330, /5626620, /5915469, /5805861, /1458563 (new vs classic Outlook drag reports); github.com/Nussbaum-Transportation/new-outlook-async-dragdrop; github.com/dotnet/winforms/issues/13422; github.com/tonyfederer/OutlookFileDrag (classic Outlook offers virtual files, Edge/Chrome accept them).
- learn.microsoft.com FILEGROUPDESCRIPTORW / IDataObjectAsyncCapability pages (surfaced by search).

### Tertiary (LOW confidence, marked UNVERIFIED above)
- Chromium link-drag format list from forum summaries; Windows Attachment Manager and Outlook blocked-file lists (pages fetched did not contain the tables); Microsoft Q&A AI-labelled answers (ignored).

## Plan decomposition (recommendation; plan 05-01 is fixed by D-15)

| Wave | Plans (files they own) | Notes |
|------|------------------------|-------|
| 1 | **05-01** ContentsXaml allowlist + `ItemEditService` validates Contents (R-1, R-4). **05-02** Core policy: `TargetClassifier`, `ExecutableTypes`, `ManagedPath` (+ slug/naming), `LinkRules`, `LinkList`, with the full reject/accept corpus | 05-02 touches no file of 05-01; both Core-only, tests first |
| 2 | **05-03** `ItemDraft.Links` (+ optional `StagedDeletions`), `ItemEditService.Save` with Links and link validation, step names, Registry rows + conformance tests. **05-04** App seams: `ITargetLauncher`/`IFileAssociation`/`TargetOpener`, `IManagedFileStore`, `DocxWriter`; link dialog D-02 and read-only target | 05-03 after 05-01 (same `ItemEditService.cs`) |
| 3 | **05-05** USER decision checkpoint (licence table, Open Questions 1 and 2) then packages, `IEmailConverter` with fixtures, publish list and licence file. **05-06** `IDropReader`/`OleDropReader`, interop, fake data object, URL/FileDrop/virtual-file logic | 05-05 is gated by `checkpoint:human-verify` (D-11) and does not block 05-06 (the reader returns bytes, the converter is called later) |
| 4 | **05-07** Links control: view, `ItemPageViewModel.Links.cs` (add/edit/remove/move/open/create-file/drop flow, staged and created sets), icons (pinned), reorder controller, tab stops | one owner of `ItemPageView.xaml` and the page view model partials |
| 5 | **05-08** Ctrl+Click, cursor, tooltip in `ContentsEditorView` + opener wiring. **05-09** Save/Close/Discard file lifecycle and BKLG-08 (`BacklogPageViewModel`, new dialog, architecture-test check) | disjoint files |
| 6 | **05-10** smoke scenario `Links` (+ optional real file/URL drop via a helper process), publish assertions, `verify.ps1`/`publish.ps1`, spec write-back list, UAT file (USER hands-off run) | as Phase 4's last plan |

Icons (plan 05-07), pinned like 04-04 (`https://raw.githubusercontent.com/tailwindlabs/heroicons/v2.2.0/src/24/outline/<name>.svg`, SHA-256 of the unchanged SVG, same URL form as `Icons.README.md`; the Phase 4 `link` hash was reproduced as a control) [VERIFIED]:

| Key | Heroicons name | SHA-256 |
|-----|----------------|---------|
| Icon.Globe | globe-alt | fd47ddbb27cc2b269d6a40dbc0901f2bfeb5231e4d9253858b8622a669b737d2 |
| Icon.Folder | folder | ebe2e0f2365eef2bf1b704604bd3633dd95a080b6fc33500f9fb2f9c62fbba11 |
| Icon.Document | document | b9a787769610b50d5e03930dddd06e10cea83ece9f953a002e3230d3cce7f85f |
| Icon.DocumentText | document-text | 2a060078cf0f8feadab550fd50d6be9647c71060a0f7e40e831ebda70e910cf8 |
| Icon.Envelope | envelope | 4874809507f817c633a7f1059ad8d5262b42af6d92d7cdbe585ad4681cfe672f |

`Icon.Pencil`, `Icon.Close` and `Icon.Grip` already exist [VERIFIED: Icons.xaml read].

**Spec write-back candidates for the end-of-phase list (never applied without the USER's confirmation):** architectural-decisions 1.2/1.5 (MsgReader + MimeKitLite, versions, licences incl. MPL note; association pre-check; new-Outlook status), system-use-cases (*Create FILE*: settings part; *Add LINK (Drag and Drop)* 1a/1b effect handling; *Open LINK* 3a pre-check wording), ui-ux-specs 2.4/1.11 (Links layout, step names of D-08), the executable-extension list location.

## Metadata

**Confidence breakdown:**
- Standard stack: MEDIUM-HIGH. Versions, licences, dependency closure and behaviour on 12 real Outlook files are verified; the MPL/unlicensed transitive packages need the USER's decision, MimeKit 5 is brand new (hence MimeKitLite 4.18.1).
- Architecture / COM reading: MEDIUM. The WPF side is verified end to end with a faithful imitation; the real Outlook (classic or new) is not.
- Opening and path policy: HIGH for what was probed on this Windows build (Italian Windows 11 26300); the extension list is assumed.
- Ctrl+Click: HIGH except the tooltip.
- Pitfalls: HIGH (most were hit while probing).

**Research date:** 2026-11-23
**Valid until:** about 2026-12-07 for package versions (MimeKit 5 and MsgReader moved within the last month); the rest is stable for 30 days.

