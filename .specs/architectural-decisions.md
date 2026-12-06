---
id: architectural-decisions
title: Todo26 Architectural Decisions Document
status: consolidated     # draft | in-review | consolidated | frozen
version: 1.18
owners: [Christian Melchiorre]
contributors: [Christian Melchiorre]
language: en
normative: true          # this document is the source of truth for the technical choices of the project
last-updated: 2026-12-03
---

# 0. Document Scope

## 0.1 Purpose

This document records the **significant technical and architectural choices** of the project: the architectural style, the technology stack, the main components and their responsibilities, the integration and deployment approach, the cross-cutting concerns, and the reasons behind each choice.

It answers the question *"how will the system be built, and why this way?"*, not *"what is required?"*.

## 0.2 Level of detail

This document fixes only the **non-negotiable decisions and general directives**. Detailed design (components, classes, data schema, testing, phasing) is the responsibility of the implementation process, which MUST stay within these decisions. Behavior is defined by `system-use-cases.md`; where this document and a use case disagree, flag the conflict and do not choose silently.


# 1. Architectural Decision

## 1.1 Constraints

- Todo26 is a standalone, single-user Windows desktop application. It is offline: no server, no cloud, no account.
- The build output is a self-contained executable.
- Native system integration is a primary feature (see 1.5).
- A failed operation never leaves partial state: data is as it was before (recurring postcondition of the use cases).

## 1.2 Technology stack

| Item | Decision |
| --- | --- |
| Platform | Windows Desktop, WPF |
| Target framework | `net10.0-windows` (.NET 10, LTS) |
| Output type | `WinExe`, self-contained publish |
| Language | C# 14 |
| MVVM | `CommunityToolkit.Mvvm` (`[ObservableProperty]`, `[RelayCommand]`) |
| Dependency injection | `Microsoft.Extensions.DependencyInjection`, composition root only |
| Database | `LiteDB` (embedded, single file) |
| YAML | `YamlDotNet`, only for `settings.yaml` |
| Rich text (ITEM Contents) | WPF built-in `RichTextBox` (FlowDocument); no third-party editor |
| ITEM clipboard export | In-house `HtmlWriter` and `MarkdownWriter` over one intermediate model read from the page and the serialized Contents; written to a single `DataObject` as `HTML Format` (CF_HTML) plus `UnicodeText`; no library, no RTF. |
| DOCX generation | `DocumentFormat.OpenXml` (Open XML SDK) 3.5.1, MIT, with its pinned dependency `DocumentFormat.OpenXml.Framework` 3.5.1; referenced by the App project only; output checked with `OpenXmlValidator` (Office 2019) in tests. |
| Fuzzy filter (BACKLOG) | In-house token-based scorer in a single service; no library |
| UI font | Inter, embedded as a WPF resource (OFL license); fallback `Segoe UI Variable` / `Segoe UI` |
| Outlook email conversion | MsgReader 6.2.1 (MIT) reads the dragged `.msg`; MimeKitLite 4.18.1 (MIT) writes the `.eml`. Their dependencies OpenMcdf 3.4.0 (MPL-2.0), UTF.Unknown 2.8.0 (MPL-1.1) and RtfPipe 2.0.7677.4303 (MIT per its repository; the package carries no licence) are shipped unmodified; all licence texts and source links are in `THIRD-PARTY-LICENSES.txt` next to the executable. |

Libraries not listed here are to be selected during the implementation process, within the constraints of the use cases. No external database server or cloud service may be introduced.

## 1.3 Architecture and code principles

- MVVM; business and storage logic live in services, not in Views or ViewModels. No duplicated logic across ViewModels: extract to a service.
- Favor clarity over cleverness: small, single-purpose classes and functions, descriptive names, consistent patterns across similar files.
- Avoid unnecessary abstraction layers and premature interfaces with a single implementation.
- Non-obvious logic (especially Outlook OLE interop) is commented with *why*, not *what*.
- Domain vocabulary of `entity-model.md` is used for names in code.
- The current date ("today") comes from an injected `TimeProvider` (BCL), never from `DateTime.Now` in services, so date rules are testable.
- Keyboard shortcuts are bound only from the Action Registry; XAML declares no key bindings. Pointer gestures (`MouseBinding`, e.g. double-click on a card) may be declared in XAML views. Window-level actions bind on the window, dialog-scoped actions in the dialog view.

## 1.4 Storage

- **Engine.** LiteDB, one `LiteDatabase` instance registered as a singleton in DI; repositories receive it as a constructor dependency and never open the file themselves.
- **Data Path.** All application data lives under the Data Path: the LiteDB file (ITEMs, TAGs with their colors, current BACKLOG ordering) and the managed LINK files. TAGs are not stored in `settings.yaml`.
- **`settings.yaml`.** It lives in `%APPDATA%\Todo2026\`, holds only the Data Path, and is kept outside the data folder to avoid circularity. Its location is resolved in exactly one place (e.g. a `SettingsLocator`); an existing file is migrated to a new location by a one-time copy.
- **Default Data Path.** It is relative to the executable folder, resolved with `AppContext.BaseDirectory` and not the current working directory. A path inside the executable folder is stored relative to it; any other path is stored absolute. The Data Path is not hardcoded elsewhere.
- **Managed LINK files.** Created by the application under `<DataPath>\Files\<YYYY>\<MM>\` as specified in `system-use-cases.md` §3; LINKs to them store a path relative to the Data Path, so the data folder can be moved as a whole.
- **Atomicity.** Multi-record changes are applied transactionally. Moving the data is all-or-nothing: the old data stays intact until the copy has fully succeeded.
- **ITEM Contents format.** Rich text is stored as the XAML serialization of the FlowDocument, in a single string field of the ITEM document. Plain text for the BACKLOG filter is derived from it by walking the stored XAML (an XML document) and skipping `Hyperlink` elements, without parsing a FlowDocument (their captions and targets are not searched, per *Filter BACKLOG*); `TextRange.Text` is not used, because it includes link captions. Stored Contents are checked against an allowlist of FlowDocument elements before they are parsed; the allowlist also admits the `TextDecorations` property element of an inline (`<Run.TextDecorations><TextDecoration Location="Underline"/>...`), because that is how the editor's underline is serialized, and every other property element stays refused. The allowlist also fixes, per element, which attributes may appear and the shape of their values: colours as #RGB, #ARGB, #RRGGBB, #AARRGGBB or one colour name; closed lists for font weights, font styles, typography variants, text alignment, list markers, decoration locations and the FlowDocument's `AllowDrop` and number-substitution source; plain numbers for font size, list start index and page padding; `xml:space` and a language tag in `xml:lang`; a `Hyperlink` carries only `NavigateUri` (at most 2048 characters). Any other attribute (`FontFamily`, `Command`, `TargetName`, `ToolTip`, `Style`, `Margin`, ...) is refused. Save checks a changed Contents against the same allowlist; unchanged stored Contents are written back as they are. Inline links are `Hyperlink` elements (caption as inline content, target as `NavigateUri` or a local path) and are opened through the operating system (§1.5). Any export (e.g. DOCX) converts from the stored FlowDocument XAML and is the exporter's concern. The JSON export writes Contents as two fields: `text` (plain text, link captions included) and `html` (a minimal HTML fragment: `<b>`, `<i>`, `<u>`, `<span style="color:…;background-color:…">`, `<a href="…">caption</a>`, with link targets verbatim). The same walker over the stored FlowDocument XAML (an XML walk; no FlowDocument is parsed) feeds the JSON and the DOCX export. The JSON file is UTF-8 without BOM and indented: `{ "format": "Todo2026 archive export", "formatVersion": 1, "exportedAt": ISO 8601 with offset, "from": "yyyy-MM-dd", "to": "yyyy-MM-dd", "itemCount": n, "items": [ ... ] }`. Each item has the camelCase fields title, description, contents { text, html }, tags, priority, deadline, reminder { date, intervalDays } or null, links [ { caption, target } ], createdDate, archivedDate, lastModifiedDate; no id and no status; dates are yyyy-MM-dd. Non-ASCII text is written unescaped. The `html` fragment also uses the block tags `<p>` (one per paragraph), `<br>` (line break) and `<ul>`, `<ol>`, `<li>` (lists, nested lists inside the parent `<li>`); text and attribute values are HTML-escaped (& < > "). `text` leaves out list markers. Colors in `html` are normalized to #RRGGBB (alpha dropped; a fully transparent color gives no color).
- **Changing the store at runtime.** The application changes its store only by reloading: the composition root and the database are disposed, startup runs again on `settings.yaml`, a new root is built and the same main window is rebound to it (position, size and state kept). A reload starts a new, empty session history; notices shown before the reload are dropped, and the reload's own notices appear after it.

## 1.4a Fuzzy matching contract (Filter BACKLOG)

The scorer is a single service, with no index and no external library. Its contract:

- **Normalization.** Query and fields are lowercased, stripped of diacritics, and split into word tokens on every code point that is not a letter or a digit. Contents is matched on its plain text without embedded links (§1.4).
- **Per-token match.** Each query token is scored against the best token of the field. A prefix or substring match scores 1.0 (partial words). Otherwise the score is the Damerau-Levenshtein similarity, with the allowed edit distance scaled to token length, so short tokens must match exactly (typos).
- **Word order.** A field score is the average of the per-token scores, independent of position. A query token below the per-token threshold means the ITEM is not a match.
- **Ranking.** The ITEM score is the maximum of the field scores, each multiplied by a field weight, with Title > Description ≥ Contents. Matches are sorted by score, descending.
- **Constants.** The threshold and the weights are named constants in one place. Their values are tuned during implementation; the spec fixes only their ordering and intent. As built: token threshold 0.70, field weights 1.00 (Title) / 0.85 (Description) / 0.70 (Contents), allowed edit distance 0 / 1 / 2 by token length.

## 1.5 System integration

- Targets are opened through the operating system (default browser, Windows Explorer, default associated application); no application is hardcoded. A target is opened only after a scheme and path check (URLs: http, https, mailto; a relative target must stay inside the `Files` folder of the Data Path; files of a type that runs code ask for confirmation first), as specified in *Open LINK*.
- Explorer drag-and-drop uses the standard Windows file-drop mechanism.
- Email items dragged from Outlook are persisted as a local `.eml` copy, as specified in the use cases (*Add LINK to ITEM (Drag and Drop)*). The `.eml` copy is rebuilt from the message (headers, bodies, attachments); it is not byte-identical to what the mail server delivered (transport headers other than Message-Id, In-Reply-To and References are dropped; of In-Reply-To the first id is kept).
- Privacy: a generated Message-Id uses the reserved domain `todo2026.invalid`; the copy never contains this computer's name, and attachments that only reference a file elsewhere are left out, never read.
- Classic Outlook is supported through its virtual `.msg` files; the new Outlook's drag data is undocumented and is reported as flow 5a of *Add LINK to ITEM (Drag and Drop)* until a format log shows otherwise. The real classic-Outlook drag was not verified on the development machine (no Outlook licence).

## 1.6 Authentication and security

- Not applicable: single-user, offline, local application. Data-at-rest protection relies on Windows file-system permissions.
- An optional app-level PIN/password lock is out of scope, to be considered for future versions. Do not build it unless explicitly requested; at most leave a marked stub/TODO.
- The executable is not code-signed. Windows protections that trust only signed or reputable binaries (for example Smart App Control), where enabled, can block it, including freshly built copies. Code signing is out of scope; do not add it unless explicitly requested.

## 1.7 Guidance for the implementation process

- Every implementation task cites the use case(s) it realizes; the use cases are the acceptance criteria.
- Do not guess: if a use case and this document disagree, or an undecided item blocks a task, raise a decision request instead of inventing behavior.
