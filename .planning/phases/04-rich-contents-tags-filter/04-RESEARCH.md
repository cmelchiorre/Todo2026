# Phase 4: Rich Contents, TAGs & Filter - Research

**Researched:** 2026-11-18
**Domain:** WPF (.NET 10) RichTextBox/FlowDocument persistence in LiteDB, TAG model and session history, in-house fuzzy scorer, tag bar drag reorder
**Confidence:** HIGH for storage format, WPF behaviors (measured by spikes in this session) and Phase 3 extension points; MEDIUM for scorer constants and UI composition (tunable, spec leaves them open)

<user_constraints>
## User Constraints (from CONTEXT.md)

There is **no CONTEXT.md** for this phase: `/gsd-discuss-phase` was not run. The consolidated specs in `.specs/` are the design decisions, and everything they leave open is Claude's discretion, to be raised as decision requests with a spec diff (CLAUDE.md "Spec-first"). `.specs_raw/` is not cited.

### Locked Decisions (the normative specs, not negotiable)
- Contents are stored as the XAML serialization of the FlowDocument in one string field of the ITEM; plain text for the filter skips `Hyperlink` inlines and never uses `TextRange.Text` (architectural-decisions §1.4).
- Rich text uses the WPF built-in `RichTextBox`, no third-party editor; the fuzzy filter is an in-house token-based scorer in a single service, no library, no index (architectural-decisions §1.2, §1.4a).
- TAGs live in the LiteDB file with their colors, never in `settings.yaml`; ITEMs reference TAGs by name (architectural-decisions §1.4, entity-model §2.2).
- Keyboard shortcuts are bound only from the Action Registry; XAML declares no key bindings (architectural-decisions §1.3).
- Badge text is `Color.TextPrimary` or `Color.SurfaceRaised`, whichever has the higher WCAG contrast against the TAG color, on every badge (ui-ux-specs §1.2).
- TAG operations on the SETTINGS PAGE are steps of the session history; renaming/deleting a TAG never changes LastModifiedDate or BACKLOG position (system-use-cases Edit TAG, Delete TAG, Undo Last Change).

### Claude's Discretion (open in the specs)
Scorer constants and algorithm details, color picker UI and random-color generation, step names of page-history edits for tags and contents, link dialog texts, paste policy of the Contents editor, tag-bar behaviors the use cases do not describe, plan decomposition.

### Deferred Ideas (OUT OF SCOPE)
LINKs and every Windows integration (Phase 5, including opening an embedded link on click, ITEM-18), ARCHIVE page and Filter ARCHIVE, Reopen re-creating TAGs, neutral badge on the ARCHIVE PAGE (Phase 6), JSON/DOCX export walkers (Phase 6), Change Data Path.
</user_constraints>

## Project Constraints (from CLAUDE.md)

- Specs in `.specs/` are normative; code contradicting them is a defect. Two normative documents that disagree: **flag**, cite both sections, propose a resolution, never pick silently (see "Spec Conflicts and Gaps" below).
- Decisions the specs leave open are recorded back into the specs **after USER confirmation**, as a diff with a `version` bump; a `frozen` document is never changed. This research proposes three such diffs (SW-1..SW-3); none has been applied.
- MVVM with `CommunityToolkit.Mvvm`, DI only in the composition root, logic in services not ViewModels, `TimeProvider` instead of `DateTime.Now`, domain vocabulary of `entity-model.md` in names (architectural-decisions §1.3). `ArchitectureTests` enforce: only `StoreFile` constructs a `LiteDatabase`, one deletion path for ITEMs, repositories take the database by constructor, no service locator in ViewModels.
- Design tokens only: `DesignTokenTests.Colors_MatchTheSpecPaletteExactly` pins `Tokens.xaml` to exactly 13 colors, and `Views_AndStyles_HardcodeNoStyleValues` forbids any hex in XAML outside `Tokens/` [VERIFIED: tests/Todo2026.Tests/DesignTokenTests.cs:22-50, 168-193]. **Consequence: TAG palettes and the text-color palette of the editor must live in C# data, never in `Tokens.xaml` or a view.**
- Every `<Action:...>` the phase realizes needs a registry row identical to `ui-ux-specs.md` (enforced by `ActionRegistryConformanceTests.EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts`, which parses the spec tables) [VERIFIED: ActionRegistryConformanceTests.cs:74-84].

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| ITEM-03 | Add TAG with `#name`, suggestion or terminator; unknown name creates TAG with unused random color | Tag bar pattern, `TagService.EnsureForItem`, `TagColorSource`, Pitfalls 8-9 |
| ITEM-04 | Remove TAG with badge "x", global set untouched | Draft `Edit("Remove tag ...")`, no TagService call |
| ITEM-05 | Reorder TAGs by dragging badges | `TagReorderController` (pointer capture, row-aware slot maths), Pitfall 10 |
| ITEM-06 | Rich text, Ctrl+K embedded link, intact after Save and relaunch | `ContentsCodec` (XamlWriter/XamlReader + whitelist), RTB pitfalls, spike data |
| ITEM-23 | Up/Down focus between Title, Description, Tags, Contents | Explicit focus map, first/last visual line test (spike-verified) |
| SETT-01 | Data Path + alphabetical TAG badges or empty state | `SettingsPageViewModel` extension, DI optional parameter |
| SETT-05 | Create TAG (no spaces, unique case-insensitive, existing name recolors) | `TagService.CreateOrRecolor`, `TagEditorDialogViewModel` |
| SETT-06 | Rename/recolor, items update without LastModifiedDate/position change | `TagService.Edit` single transaction, snapshot step |
| SETT-07 | Delete TAG, confirm when active ITEMs carry it, archived untouched | `TagService.Delete`, `ConfirmationDialogViewModel`, `RedoRemoves` |
| BKLG-11 | Fuzzy free text + `#tag` AND tokens, ranked, Title above others | `FilterQuery`, `FuzzyScorer`, `BacklogFilter` |
| BKLG-12 | TAG suggestions on `#` in the filter field | shared `TagSuggestions` component |
| BKLG-13 | Clear/Esc; move and default order disabled while filtered | `IsFiltered`, command CanExecute, grip hidden |
| BKLG-14 | "no matching items" distinct from empty BACKLOG | `TotalCount` vs `Items.Count` states |
| BKLG-15 | Leaving the page resets the filter | Pages are transient (verified), test only |
| STORE-04 | Contents = FlowDocument XAML, plain text skips Hyperlink | `ContentsXaml.ToPlainText` (XmlReader), SW-1 |
| INTEG-04 | Single in-house scorer, named constants, Title > Description >= Contents | `FuzzyScorer` constants block |
| UI-05 | Badge text color by WCAG contrast | `TagContrast.PickTextColor`, generator avoiding the weak band |
</phase_requirements>

## Summary

Phase 4 needs **no new package**. Everything is built from what the repo already has: WPF `RichTextBox`, `System.Windows.Markup.XamlWriter/XamlReader`, `System.Xml.XmlReader`, LiteDB 5.0.21 and MVVM Toolkit 8.4.2 [VERIFIED: Directory.Packages.props]. The foundations are already in place from earlier phases: `Tag` (Id, Name, NameKey, Color) with a unique `NameKey` index, `Item.Tags : List<string>`, `Item.Contents : string`, a bounded `ChangeHistory` with `OriginPage`/`UndoRemoves`/`RedoRemoves` confirmation metadata, transient pages (so the filter resets on navigation for free), and the immutable `ItemDraft` whose own comment says Phase 4 adds Tags and Contents "with sequence equality".

The decisive technical findings come from measurements run in this session (spike `scratchpad/spike1`, WPF on .NET 10): (1) `XamlWriter.Save(FlowDocument)` is compact (a 4-paragraph rich sample is 701 characters), keeps `Hyperlink.NavigateUri` verbatim including paths with spaces, relative and UNC paths, and is idempotent through `XamlReader.Parse`; whereas `TextRange.Save(DataFormats.Xaml)` bakes in the control's font, size and `#FF000000` foreground plus ~60 Typography attributes (2.7 KB for the same sample) and must not be used for storage. (2) `XamlWriter.Save` is **slow**: 17 ms for 2.6 KB, 120 ms for 25 KB, 557 ms for 250 KB, so it must never run per keystroke. (3) `XamlReader.Parse` costs about 3.2 ms per 1.2 KB document, so deriving filter text by parsing a FlowDocument for 500 ITEMs takes about 1.6 s; an `XmlReader` walk of the same XAML string takes 0.02 ms per document (11 ms for 500). (4) `XamlReader.Parse` happily instantiates a `Button` from stored XAML, so stored Contents must pass an element/attribute whitelist before parsing.

**Primary recommendation:** Build Phase 4 bottom-up in this order: pure Core pieces first (ContentsXaml whitelist and plain-text walker, FilterQuery/FuzzyScorer, TagColors/contrast, TagService + history steps, ItemDraft Tags/Contents), then the three UI slices (SETTINGS TAG list and dialogs, BACKLOG filter with a shared tag-suggestion component, ITEM PAGE tag bar and Contents editor), with the RichTextBox editor spiked first because it carries the most risk. Derive filter text with an XML walk of the stored XAML (spec refinement SW-1), serialize the editor on demand with a dirty flag and a debounce, and store TAG and text-color palettes in C# data.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Contents editing, formatting, Ctrl+K dialog | View + ViewModel (App) | Core (codec rules) | RichTextBox/FlowDocument are WPF types; Core stays WPF-free (`net10.0`, no UseWPF) [VERIFIED: Todo2026.Core.csproj] |
| Contents whitelist validation and plain-text walk | Core (XmlReader over the XAML string) | App (FlowDocument codec) | Pure, STA-free, 0.02 ms per document; testable without a dispatcher |
| Fuzzy scorer, query parsing, ranking | Core service | App ViewModel (calls it) | Arch §1.3: logic in services; scorer is "a single service" |
| TAG CRUD, uniqueness, rename/delete propagation | Core service + repository (one transaction) | Settings ViewModel | Multi-record change must be transactional (STORE-02) |
| Session-history steps for TAG operations | Core (steps built beside the write, like `BacklogService.Record`) | Dashboard (confirmation metadata) | Same pattern as Phase 2 |
| Draft with Tags/Contents, page history | Core `ItemDraft` (value) + App `ItemPageViewModel` | - | Phase 3 pattern: immutable draft compared by value |
| Tag bar, suggestions, badge drag | View (App) with a pure geometry helper | Core `TagSuggestions` filter | Same split as `CardReorderController` + `InsertionSlot` |
| Badge colors and contrast | Core pure function (`TagContrast`) + App converter | - | UI-05 is arithmetic; converter only maps hex to brushes |
| Filter state | `BacklogPageViewModel` (transient) | - | Page is re-created on every navigation, so reset is structural |

## Standard Stack

### Core (all already referenced; no installation)
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| WPF `RichTextBox`, `FlowDocument`, `EditingCommands` | net10.0-windows (SDK 10.0.403) | Contents editor | Mandated (arch §1.2); built-in B/I/U commands and undo |
| `System.Windows.Markup.XamlWriter` / `XamlReader` | in-box | Serialize/restore FlowDocument | Mandated storage format (arch §1.4); spike-verified round trip |
| `System.Xml.XmlReader` | in-box | Whitelist check and plain-text walk of the stored XAML | XAML is XML; avoids a 3 ms/doc parse and an STA requirement |
| LiteDB | 5.0.21 | TAG collection, ITEM documents | Already the store; `NameKey` unique index exists [VERIFIED: Directory.Packages.props, StoreFile.cs:44-47] |
| CommunityToolkit.Mvvm | 8.4.2 | `[ObservableProperty]`, `[RelayCommand]` | Project standard |
| MSTest | 4.5.2 | Tests (`[TestCategory("Unit")]`, `WpfTestHost.Run` for STA) | Existing suite: 653 passed, 2 skipped at Phase 3 close [CITED: 03-VERIFICATION.md] |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| `XamlWriter.Save(doc)` | `TextRange.Save(DataFormats.Xaml)` | Rejected: bakes font/size/black foreground and ~60 Typography attributes (spike), would violate the font and "no pure black" tokens |
| XML walk of stored XAML for plain text | Parse FlowDocument, walk blocks/inlines (arch §1.4 wording) | Literal spec, but 1.6 s for 500 ITEMs on the UI thread (spike). Needs USER confirmation: SW-1 |
| Pointer-capture drag for badges | `DragDrop.DoDragDrop` (OLE) | OLE gives Esc and cursor free but blocks in a modal loop and is hard to test; Phase 2 already chose capture-based drag. Use capture |
| Swatch palette for TAG colors | Full HSV picker | A picker is a large hand-built control; a palette plus hex field covers "selects a color". Decision D-OPEN-2 |

**Installation:** none. **Package Legitimacy Audit:** no external package is added in this phase, so no `package-legitimacy` run is needed. Packages removed (SLOP): none. Flagged (SUS): none.

**Version verification:** versions above were read from `Directory.Packages.props` this session; nothing new is resolved from a registry.

## Architecture Patterns

### System Architecture Diagram

```
 ITEM PAGE (editable)                                  BACKLOG PAGE                         SETTINGS PAGE
 ┌──────────────────────────────────────┐             ┌──────────────────────┐            ┌─────────────────────┐
 │ Title ─Up/Down─ Description ─ Tag bar │             │ filter field (Enter) │            │ TAG badges A..Z     │
 │   │               │            │ typed│             │  Esc/x = Clear       │            │ New TAG (Ctrl+N)    │
 │   │               │            ▼ #name │             └─────────┬────────────┘            │ pencil / x per badge│
 │   │               │     TagSuggestions◄─── TagService.GetAll   │ text                    └─────────┬───────────┘
 │   │               │            │ term. │                       ▼                                   │ dialogs
 │   │               │            ▼       │             FilterQuery.Parse ─► tags[] (AND)             ▼
 │   │               │   TagService.EnsureForItem        + freeText ─► FuzzyScorer ◄── ContentsXaml.ToPlainText
 │   │               │     (create + random color,        (Title 1.0 > Description > Contents)    TagEditorDialogVM
 │   ▼               ▼      NOT undoable)                          ranked, stable on current order      │
 │  ┌─────────── ItemDraft (immutable record) ─────────┐                   │                            ▼
 │  │ Title Description Priority Deadline Reminder      │                   ▼                      TagService.CreateOrRecolor
 │  │ Tags: TagList (sequence equality)                 │            BacklogPageViewModel.Items      / Edit / Delete
 │  │ Contents: string (canonical XAML or "")           │            (reconcile as in Phase 2)        one DataStore.InTransaction:
 │  └───────────────┬───────────────────────────────────┘                                              tags + items' Tags
 │     Contents editor (RichTextBox)                    │                                                    │
 │       TextChanged ─► dirty flag ─► debounce/flush ─► ContentsCodec.Serialize ──► Draft.Contents           ▼
 │       Ctrl+K ─► LinkDialog ─► insert/replace Hyperlink                                            HistoryStep (OriginPage=Settings,
 └──────────────┬───────────────────────────────────────┘                                             UndoRemoves/RedoRemoves)
                │ Save (Ctrl+S) = ItemEditService.Save (one transaction; empties session history)      │
                ▼                                                                                        ▼
        LiteDB: items(Tags[], Contents) ◄────────── tags(Name, NameKey unique, Color) ───────── session ChangeHistory
```

### Recommended Project Structure
```
src/Todo2026.Core/
├── Contents/ContentsXaml.cs        # whitelist validation, ToPlainText (XmlReader), IsEmpty, Canonical empty = ""
├── Tags/TagService.cs              # CreateOrRecolor, Edit, Delete, EnsureForItem, GetAllSorted; builds HistoryStep
├── Tags/TagColors.cs               # palette data, random unused color, hex parse/format
├── Tags/TagContrast.cs             # WCAG luminance, PickTextColor
├── Tags/TagNameRules.cs            # no spaces, blank, collision messages
├── Tags/TagSuggestions.cs          # prefix match, highlight index (shared by tag bar and filter)
├── Search/FilterQuery.cs           # parse "#tag" tokens + free text
├── Search/FuzzyScorer.cs           # constants block + token scoring (Damerau-Levenshtein, OSA)
├── Search/BacklogFilter.cs         # Apply(items, query) -> ranked list, stable on current ordering
├── Backlog/ItemDraft.cs            # + Tags (TagList), Contents (string); ApplyTo, From
src/Todo2026.App/
├── Services/ContentsCodec.cs       # FlowDocument <-> string (uses Core whitelist), empty normalization
├── Services/TagBrushes.cs          # hex -> frozen SolidColorBrush cache (+ converter)
├── ViewModels/TagBadgeViewModel.cs, TagBarViewModel (inside ItemPage partial), Dialogs/TagEditorDialogViewModel.cs,
│   Dialogs/LinkDialogViewModel.cs, SettingsPageViewModel (extended), BacklogPageViewModel (filter)
├── Views/ContentsEditorView.xaml(.cs) # RichTextBox + toolbar, IContentsEditor seam
├── Views/TagBarView.xaml(.cs), Views/TagBadgeView.xaml, Views/Reorder/TagReorderController.cs + TagSlot.cs
```

### Pattern 1: Immutable draft extended with value-equal collections (Phase 3 pattern)
`ItemDraft` is a positional record compared by value (`Draft != _baseline` is the whole "has changes" test, ItemPageViewModel.cs:50). A `List<string>` or `ImmutableArray<string>` member would compare by reference, so add Tags through a small sealed value type with ordinal sequence equality, and keep Contents a canonical string.
```csharp
// Core. Sequence equality, ordinal, order-sensitive (reordering is a change).
public sealed class TagList(IEnumerable<string> names) : IEquatable<TagList>
{
    public IReadOnlyList<string> Names { get; } = [.. names];
    public bool Equals(TagList? other) => other is not null && Names.SequenceEqual(other.Names, StringComparer.Ordinal);
    public override bool Equals(object? obj) => Equals(obj as TagList);
    public override int GetHashCode() => Names.Aggregate(17, (h, n) => HashCode.Combine(h, n));
}
// ItemDraft(..., TagList Tags, string Contents) ; From(item) copies; ApplyTo writes item.Tags = [.. Tags.Names]; item.Contents = Contents.
```
`ItemEditService.Save` already skips the write when `ItemDraft.From(current) == normalized` (ItemEditService.cs:35); it keeps working unchanged. Add Core validation there: no duplicate names ignoring case (entity-model §2.1 "No duplicates"), reject before any write (ASVS V5, same style as the interval check).

### Pattern 2: Edits are always `Edit(stepName, change)` (Phase 3)
Tag add/remove/reorder and link edits go through `ItemPageViewModel.Edit(...)` (ItemPageViewModel.Properties.cs:35-50): it flushes pending typing, computes `after`, treats an equal result as no change (this is exactly the "drop at the same position does not mark the draft changed" rule of *Order TAGs* 1a), then pushes one named step. Proposed names (spec silent, SW-3): `Add tag '<name>'`, `Remove tag '<name>'`, `Move tag '<name>'`, `Edit contents`, `Set link` / `Edit link`. Page-history steps carry no `OriginPage` and remove nothing, so they never ask for confirmation (ItemPageViewModel.History.cs:14-17).

### Pattern 3: Contents focus visit = one page-history step, serialized on demand
Treat the editor like Title/Description: `BeginTextEdit(ItemTextField.Contents)` on focus, `EndTextEdit()` on blur, one step "Edit contents" per visit, native `RichTextBox.Undo()/Redo()` while it has focus (extend `FocusedField()` in ItemPageView.xaml.cs:105-106 and `NativeUndoRequested` handlers). Because `XamlWriter.Save` costs 17-557 ms (spike), do **not** call it in `TextChanged`:
1. `TextChanged` sets `ContentsDirty = true`, raises `HasChanges`/`SaveCommand` can-execute (a dirty editor counts as changed), and restarts a 300 ms debounce timer.
2. Timer, `FlushTextEdit`, Save, Close-check, Undo/Redo and `EndTextEdit` call `SyncContents()`: `Draft = Draft with { Contents = editor.Serialize() }`, `ContentsDirty = false`. After a sync the draft is compared by value again, so typing a character and deleting it clears `HasChanges`.
3. A page Undo/Redo restores `Draft`, and the existing `DraftRestored` event makes the view reload the document from `Draft.Contents` and reset native undo (toggle `IsUndoEnabled`, as `ResetNativeUndo` does for TextBoxes).
Hide the editor behind a seam so the ViewModel is testable without WPF: `interface IContentsEditor { string Serialize(); void Load(string xaml); LinkContext GetLinkContext(); void ApplyLink(LinkResult r, LinkContext c); }`.

### Pattern 4: Canonical Contents string
`ItemDraft.From(item)` runs in Core and cannot call WPF, so the comparison only works if the stored string is already canonical. Spike facts: `Save(Parse(Save(doc))) == Save(doc)` is true, also after assigning the parsed document to a RichTextBox [VERIFIED: spike1]. An empty editor serializes to `<FlowDocument ...><Paragraph /></FlowDocument>`, while a new ITEM has `Contents == ""`. Rule: `ContentsCodec.Serialize` returns `""` when the document has no text and no non-text inline (single empty Paragraph, no Hyperlink/LineBreak/list); anything else is the `XamlWriter.Save` string verbatim. Never normalize on load (do not rewrite what is stored); add a corpus test asserting `Serialize(Load(s)) == s` for strings produced by the codec.

### Pattern 5: TAG operations are whole-state snapshot steps (Phase 2 pattern)
Mirror `BacklogService`: capture `before`/`after` snapshots inside `DataStore.InTransaction`, write through one `Restore(target, current)` that is also the Undo/Redo body, and `history.Push` only after the commit. A TAG snapshot is `(Tag? tag, IReadOnlyList<(Guid ItemId, string[] Tags)> items)`; `Restore` inserts/updates/deletes the tag and sets exactly those ITEMs' `Tags` lists, touching no other field (so LastModifiedDate and ordering are untouched). Use `RequireMatch` semantics (throw, roll back, history unchanged: BacklogService.cs:221-253) when a precondition fails, e.g. undoing a Delete TAG when a TAG with that name now exists (the unique `NameKey` index would also reject it). Step metadata, from HistoryStep.cs:22-31:
- Create TAG (new name): description `Create TAG '<name>'`, `OriginPage = SessionPage.Settings`, `UndoRemoves = new RemovedEntity(RemovedEntityKind.Tag, name)`.
- Edit TAG and Create-with-existing-name (recolor): `Edit TAG '<name>'`, no removal metadata.
- Delete TAG: `Delete TAG '<name>'`, `RedoRemoves = new RemovedEntity(RemovedEntityKind.Tag, name)`. The `ui-ux-specs.md` §2.1 example `Redo "Delete TAG 'work'"? The TAG 'work' will be removed.` fixes this wording.
Affected ITEMs are located in memory (`items.GetAll()` filtered by `Status != Archived` and `Tag.KeyOf(t) == key`), **not** with a LiteDB query, because the store collation is `CompareOptions.Ordinal` (case-sensitive) [VERIFIED: StoreFile.cs:34-39].

### Pattern 6: One router for a shared shortcut
`ui-ux-specs.md` §2.3 and §2.6 both assign `Ctrl+N` (Backlog.CreateItem, Settings.CreateNewTag), legal because a shortcut must be unique only within its surface. `MainWindow` adds one `KeyBinding` per registry shortcut (MainWindow.xaml.cs:19-22). WPF resolves a gesture to the **first** matching `InputBinding`; whether it falls through to a second binding when the first cannot execute is not something this research could confirm headlessly `[ASSUMED]`, so do not rely on it. Make the existing `Backlog.CreateItem` proxy in `DashboardViewModel` (lines 77-81) a router (NewItem on the BACKLOG page, NewTag on the SETTINGS page, enabled in either case, never behind a dialog) and register `Settings.CreateNewTag` in `ActionRegistry.All` but not in `WindowLevel` (or have `ActionKeyBindings.Create` skip a gesture already bound). Update `ExpectedWindowLevelIds` accordingly. This is the same approach Phase 3 used for Undo/Redo.

### Pattern 7: Shared tag-suggestion component
Tag bar and filter field both need "TAGs whose name starts with the typed prefix, case-insensitive, highlight with Up/Down, Enter or click completes" (use cases Add TAG step 3, Filter BACKLOG 1a). Build `TagSuggestions` once (Core: prefix filter and highlight index; App: a `Popup` hosting a `ListBox` that never takes focus: `StaysOpen=True`, `IsOpen` bound to "has suggestions and the input has focus", `AllowsTransparency=True` like the Phase 3 popups). Arch §1.3 forbids duplicating logic across ViewModels.

### Anti-Patterns to Avoid
- **Serializing per keystroke** (`XamlWriter.Save` is 17-557 ms): use dirty flag + debounce + forced flush.
- **`TextRange.Text` or `TextRange.Save(Xaml)`** for plain text or storage (arch §1.4; also bakes fonts/black).
- **Parsing a FlowDocument per ITEM per filter run** (1.6 s per 500 ITEMs).
- **Using `Uri.AbsoluteUri`/`LocalPath` for an embedded link target**: it percent-encodes and treats `#` as a fragment. The verbatim target is `NavigateUri.OriginalString` (spike: `C:\My Docs\a b.docx`, `Files\2026\11\note-1.docx`, `\\server\share\x y.txt` all round-trip). Phase 5's opener must read `OriginalString`.
- **LiteDB queries for case-insensitive tag search** (collation is Ordinal): filter in memory with `Tag.KeyOf`.
- **TAG palettes in `Tokens.xaml`** (breaks the 13-color test) or hex in XAML.
- **Duplicating suggestion/slot logic** between the tag bar and the filter or between cards and badges: share pure helpers.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Rich-text editing, B/I/U shortcuts, caret, selection, native undo | A custom editor | `RichTextBox` + `EditingCommands.ToggleBold/Italic/Underline`, `Selection.ApplyPropertyValue(TextElement.ForegroundProperty/BackgroundProperty, brush)` | Spec mandates it; `Ctrl+B/I/U` come free |
| FlowDocument serialization | Custom XAML writer | `XamlWriter.Save` + `XamlReader.Parse` behind the whitelist | Round trip verified, preserves `NavigateUri` verbatim |
| XML reading of the stored XAML | Regex over the string | `XmlReader` (entity decoding, `xml:space`) | Contents contain `&lt;&amp;&gt;` and nested elements |
| WCAG relative luminance | Ad-hoc "brightness" | The standard formula (sRGB linearization, 0.2126/0.7152/0.0722) | Spec says "WCAG relative luminance" |
| String similarity | A library (forbidden by arch §1.2) | ~30 lines of Optimal-String-Alignment Damerau-Levenshtein | Contract §1.4a requires Damerau-Levenshtein and no library |
| Diacritic stripping | Manual char tables | `string.Normalize(NormalizationForm.FormD)` + drop `UnicodeCategory.NonSpacingMark` | BCL |
| TAG uniqueness | Application-side scan only | The existing unique `NameKey` index plus `Tag.KeyOf` | Race-free, already created in `StoreFile.InitializeNew` |
| Transactions | Manual rollback | `DataStore.InTransaction` | Existing, synchronous, joins an open transaction |
| Dialogs | New overlay mechanism | `DialogHost`, `DialogViewModel<T>`, `ConfirmationDialogViewModel`, `DialogOverlay` data templates | Phase 2/3 infrastructure |

**Key insight:** every deceptively hard piece (focus choreography, undo, dialogs, drag feedback, confirmations) already has a Phase 2/3 mechanism; Phase 4's risk is integration, not invention.

## Common Pitfalls

### Pitfall 1: Slow serialization freezes typing
**What goes wrong:** calling `XamlWriter.Save` in `TextChanged` stalls the UI (120 ms at 25 KB).
**How to avoid:** Pattern 3. **Warning signs:** typing latency grows with note length; a test typing 5,000 characters into a 25 KB document exceeds a time budget.

### Pitfall 2: Empty or untouched editor makes the draft "changed"
**What goes wrong:** `<Paragraph />` document string differs from `""`, so Save lights up after merely typing and deleting, and `ItemEditService` bumps LastModifiedDate.
**How to avoid:** Pattern 4 (empty -> `""`), compare only through the draft.

### Pitfall 3: Stored XAML is code, not data
**What goes wrong:** `XamlReader.Parse` instantiated a `Button` from stored XAML in the spike. A damaged or foreign `Todo2026.db` could carry any CLR type via `xmlns:...="clr-namespace:..."`.
**How to avoid:** `ContentsXaml.Validate(string)` in Core before every parse. Allowed elements: `FlowDocument, Section, Paragraph, Run, Span, Bold, Italic, Underline, Hyperlink, LineBreak, List, ListItem` (the RTB can produce lists via its built-in commands). Reject: any other element, element-property syntax (`.` in a name), any `xmlns` other than the presentation namespace, any attribute value containing `{` (markup extensions), event-handler attributes (`Click`), `x:`-prefixed attributes. On failure: show the extracted plain text, keep the raw stored string untouched until the USER edits, and show a calm notice (never silently lose data, requirements §1.4). ASVS V5/V10.

### Pitfall 4: Pasting from Word or the web
**What goes wrong:** RichTextBox accepts HTML/RTF/images: runs get `FontFamily`/`FontSize`, `InlineUIContainer` images do not serialize (bitmap is lost), documents bloat.
**How to avoid:** `DataObject.AddPastingHandler(rtb, ...)`: accept only `DataFormats.UnicodeText`/`Text`, replace the data object with a text-only one (decision D-OPEN-4 for USER confirmation; formatting from other apps is dropped by design). Also keep `AllowDrop` off for files (Phase 5 owns drops on the Links control).

### Pitfall 5: Caret and focus rules
- `GotKeyboardFocus` fires before a mouse click places the caret. "Caret goes to the start when focus enters Contents" (§2.4 Rules) must apply only to keyboard entry; check `Mouse.LeftButton != MouseButtonState.Pressed`, otherwise a click is hijacked to the start (gap SC-5).
- **Up/Down at Contents' edges** (ITEM-23): with an empty selection and no modifiers, `caret.GetLineStartPosition(-1, out int moved)` returns `moved == 0` on the first visual line, `-1` otherwise (spike: doc start -> 0, end of a wrapped first paragraph -> -1); `GetLineStartPosition(+1, out moved)` returns 0 on the last line. Handle in `PreviewKeyDown` and set `Handled` only when moving focus. The RTB must have been laid out; before layout `moved` is unreliable (call `UpdateLayout()` in tests).
- Title/Description/Tag bar use explicit `Focus()` calls on the named controls, not `MoveFocus(Next)`: the badge "x" buttons are Tab stops and would be hit by traversal.
- `Ctrl+T` (Title) coexists with the RTB's `EditingCommands.IncreaseIndentation`: in the spike its `CanExecute` was `False` for plain paragraphs, so the key should bubble to the window binding `[ASSUMED]`; verify in the smoke scenario and inside a list.
- Ctrl+Y/Ctrl+Z inside the RTB must be native-only (D-04); `IsTextFieldFocused` must therefore be true while Contents or the tag input has focus.

### Pitfall 6: Typing next to a Hyperlink extends it
WPF keeps typed text inside an adjacent `Hyperlink` `[ASSUMED, standard RTB behavior]`. After inserting a link, move the caret after `link.ElementEnd` using `GetNextInsertionPosition(LogicalDirection.Forward)`. Document it as a known limitation if typing at the very end of a link still extends it.

### Pitfall 7: Hyperlinks are not clickable in an editable RichTextBox
Clicks on a `Hyperlink` inside an editable RTB only fire with `IsDocumentEnabled="True"` and Ctrl held, a fact that matches widely reported behavior [CITED: learn.microsoft.com/dotnet/api/system.windows.controls.richtextbox.isdocumentenabled; community Q&A found by web search]. This phase only creates and edits embedded links (Ctrl+K); opening is ITEM-18 (Phase 5). Do not wire `RequestNavigate` now. Event handlers are not serialized by `XamlWriter` (spike output has none), so Phase 5 must attach them after every load. See gap SC-3.

### Pitfall 8: Implicit TAG creation versus session history
The ITEM PAGE creates a missing TAG in the global set at add time, even if the draft is later discarded (use case Add TAG, Additional Information), and the session history is unavailable on the ITEM PAGE. So implicit creation is not an undoable step, but it can collide with an earlier `Delete TAG 'x'` step: Undo would re-insert `x` and hit the unique `NameKey` index. Handle by letting `Restore` throw (rolled back; the user sees "Undo failed ... Your data is unchanged."); do not clear the history (D-OPEN-6).

### Pitfall 9: Random colors and the contrast rule
The "higher of two contrasts" rule is not an accessibility guarantee: the crossover is relative luminance ≈ 0.228 (computed: text `#1F2A44` L=0.0236, white L=1.0), where both choices give only ≈ 3.8:1. Examples computed this session: `#FF0000` -> white at 4.0:1, `#808080` -> white at 3.95:1, `#E57373` -> TextPrimary at 4.77:1. To keep "badge text is always readable" true in practice, generate and offer only colors with luminance ≥ 0.45 or ≤ 0.10 (pastels and deep tones); the rule itself is implemented exactly as the spec says (UI-05). Ties (equal ratios) are astronomically rare; pick `TextPrimary`.

### Pitfall 10: Tag drag specifics
Badges wrap in rows, so slot maths must be row-aware (compare `(row, x)` in reading order, not Y only); the "x" button inside a badge must stay clickable (start the drag only from the badge body after `SystemParameters.MinimumHorizontalDragDistance`); `Esc` must be consumed by the drag first (use case 1b) and not close the ITEM PAGE; a dialog or a draft change must end the drag (copy `CardReorderController`'s single `EndDrag` cleanup); a drop outside the tag bar aborts (1b). A no-move drop must push no step (Pattern 2).

### Pitfall 11: Filter semantics that look right but are not
- Not live: the filter runs on `Enter` or the search button only (§2.3 `Backlog.Filter`). Do not re-filter per keystroke.
- `Enter` with a highlighted suggestion completes the token instead of filtering; the first `Esc` closes an open suggestion list, otherwise `Esc` clears the filter (§2.3 `Backlog.Filter:Clear`; priority between the two is not spelled out, SC-9).
- `BacklogPageViewModel.IsEmpty` currently means `Items.Count == 0` (BacklogPageViewModel.cs:71); with a filter it must become `TotalCount == 0`, and a new `HasNoMatches` drives the "no matching items" message (BKLG-14).
- `Refresh()` after Undo/Redo, status toggle, archive must re-apply the active query on fresh data (Undo Last Change: "An active filter ... is re-evaluated on the restored data"); a status toggle must keep the ITEM at its result position.
- Hide the grip (card VM property bound to the page's `IsFiltered`) and disable `ApplyDefaultOrderCommand` and the `MoveItem` command while filtered; `CardReorderController.OnListChanged` already cancels a drag when the list changes.
- A badge click on a card must not open the ITEM PAGE (ui-ux §2.3 `Backlog.OpenEditItem`): today a badge is a plain `Border`, so a double-click on it bubbles to the card's `MouseBinding`. Mark the badge's left button down handled (like the card's buttons) in this phase.

### Pitfall 12: DI when the store is unavailable
`SettingsPageViewModel` is `AddTransient` and resolved even when the store is not ready; `TagService` is only registered when `ready` (CompositionRoot.cs:24-33), and `ValidateOnBuild = true`. Give the new constructor parameter a default (`TagService? tags = null`), or create the page with `ActivatorUtilities` like the BACKLOG page. When `tags is null`, hide the TAG section.

### Pitfall 13: Test blast radius
`ItemPageViewModel` is constructed in `CompositionRoot` only (1 src site) and through `BacklogFixture`/page tests; `SettingsPageViewModel` has one test site (DashboardViewModelTests.cs:558). Extend `BacklogFixture` (add `TagRepository`, `TagService`) rather than editing each test.

## Code Examples

### Plain text from the stored XAML, skipping Hyperlink (spike-verified, 0.02 ms per document)
```csharp
// Core. XAML is XML; skip a Hyperlink subtree entirely (caption and target are not searched, arch §1.4).
public static string ToPlainText(string xaml)
{
    if (string.IsNullOrEmpty(xaml)) return "";
    var sb = new StringBuilder();
    using var r = XmlReader.Create(new StringReader(xaml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
    var skipDepth = -1;
    while (r.Read())
    {
        if (r.NodeType == XmlNodeType.Element)
        {
            if (skipDepth < 0 && r.LocalName == "Hyperlink" && !r.IsEmptyElement) skipDepth = r.Depth;
            else if (skipDepth < 0 && r.LocalName is "Paragraph" or "LineBreak" or "ListItem") sb.Append(' ');
        }
        else if (r.NodeType == XmlNodeType.EndElement && r.Depth == skipDepth) skipDepth = -1;
        else if (skipDepth < 0 && r.NodeType is XmlNodeType.Text or XmlNodeType.SignificantWhitespace or XmlNodeType.Whitespace)
            sb.Append(r.Value);
    }
    return sb.ToString();
}
```
Note `Run` text can also be an attribute-less text node; `XamlWriter` writes plain runs as bare text and formatted ones as `<Run Foreground="#FFFF0000">red</Run>` [VERIFIED: spike1 output].

### Link dialog support: detect and apply (spike-verified on a laid-out RichTextBox)
```csharp
// Hyperlink containing the caret/selection start, or null (3b vs 3a of Edit ITEM Contents).
static Hyperlink? FindLink(TextPointer p)
{
    var el = p.Parent as TextElement;
    while (el is not null and not Hyperlink) el = el.Parent as TextElement;
    return el as Hyperlink;
}
// 3a: replace the selection by the link. The caption defaults to the selected text.
var caption = rtb.Selection.Text; rtb.Selection.Text = "";
var link = new Hyperlink(new Run(dialogCaption), rtb.Selection.Start) { NavigateUri = new Uri(target, UriKind.RelativeOrAbsolute) };
// 3b: edit in place: link.NavigateUri = ...; link.Inlines.Clear(); link.Inlines.Add(new Run(dialogCaption));
```
Wrap both in `rtb.BeginChange()/EndChange()` so native undo sees one unit `[ASSUMED]`. Validate the target with `Uri.TryCreate(target, UriKind.RelativeOrAbsolute, out _)` in the dialog (caption and target mandatory, plus parseable); keep the typed text verbatim.

### Serialization with canonical empty
```csharp
public static string Serialize(FlowDocument doc) =>
    IsEmpty(doc) ? "" : XamlWriter.Save(doc);
static bool IsEmpty(FlowDocument d) =>
    d.Blocks.Count == 0 || d.Blocks.Count == 1 && d.Blocks.FirstBlock is Paragraph { Inlines.Count: 0 };
public static FlowDocument Load(string xaml)
{
    if (string.IsNullOrEmpty(xaml)) return new FlowDocument(new Paragraph());
    ContentsXaml.EnsureAllowed(xaml);                 // Core whitelist, throws on violation
    return (FlowDocument)XamlReader.Parse(xaml);
}
```

### Fuzzy scorer contract (arch §1.4a) with named constants
```csharp
public static class FuzzyScorer
{
    public const double TokenThreshold = 0.70;        // [ASSUMED] tunable
    public const double TitleWeight = 1.00, DescriptionWeight = 0.85, ContentsWeight = 0.70; // Title > Description >= Contents
    // Allowed edits scale with token length: short tokens must match exactly.
    public static int AllowedEdits(int length) => length <= 3 ? 0 : length <= 7 ? 1 : 2;

    public static double Token(string q, string t)
    {
        if (t.StartsWith(q, StringComparison.Ordinal) || t.Contains(q, StringComparison.Ordinal)) return 1.0;
        var allowed = AllowedEdits(q.Length);
        if (allowed == 0 || Math.Abs(q.Length - t.Length) > allowed) return 0;        // cheap prune
        var d = DamerauLevenshtein(q, t, allowed);                                      // OSA with early exit
        var sim = 1.0 - (double)d / Math.Max(q.Length, t.Length);
        return d <= allowed && sim >= TokenThreshold ? sim : 0;
    }
    // Field score: mean over query tokens of best field token; any token below threshold => 0.
    // Item score: max over fields of weight * fieldScore; > 0 means a match.
}
```
Normalization: lowercase invariant, `FormD` and drop non-spacing marks, split on non-letter/digit. Rank with a stable sort (`OrderByDescending` is stable) over the persisted ordering so ties keep the current order. Pruning by length difference keeps a 500-ITEM x 1,000-token-Contents search small.

### Contrast (UI-05)
```csharp
static double Lin(byte c8) { var c = c8 / 255.0; return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
public static double Luminance(byte r, byte g, byte b) => 0.2126 * Lin(r) + 0.7152 * Lin(g) + 0.0722 * Lin(b);
public static double Ratio(double l1, double l2) => (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
// PickTextColor(tag, textPrimary, surfaceRaised): the two colors come from the resource dictionary (App), not literals in Core.
```

### Filter token parsing
```csharp
// "#" starts a tag token only at the start or after whitespace and needs >= 1 non-space char; "C#" or a lone "#" stay free text (SC-8).
static readonly Regex TagToken = new(@"(?<!\S)#(\S+)", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
```

## State of the Art

| Old Approach | Current Approach | Impact |
|--------------|------------------|--------|
| `TextRange.Save(Xaml)` as the RichTextBox storage | `XamlWriter.Save(FlowDocument)` | 4x smaller here and font-neutral |
| `XamlReader.Parse` on trusted-by-assumption XAML | Whitelist then parse | Stored XAML is attacker-controllable if the DB is swapped |
| Parse documents to search them | XML walk of the stored string | 160x faster in the spike |

**Deprecated/outdated:** none in play; `XamlReader` restrictive loading used internally for paste is not exposed as a public safe API, and the spike's `TextRange.Load(Xaml)` accepted an `InlineUIContainer`/`Button`, so it is not a safe loader either.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | WPF resolves a key gesture to the first matching `InputBinding` without falling through when its command cannot execute | Pattern 6 | None if the router is used anyway; if wrong, two bindings would also work |
| A2 | `Ctrl+T` bubbles to the window binding from the RTB because `IncreaseIndentation.CanExecute` is false on plain text | Pitfall 5 | Ctrl+T inside Contents indents instead of focusing Title; fix by handling `PreviewKeyDown` |
| A3 | Typing adjacent to a Hyperlink extends it | Pitfall 6 | Only affects polish |
| A4 | `BeginChange()/EndChange()` makes a link insert one native undo unit | Code Examples | Native Ctrl+Z needs two presses |
| A5 | Scorer constants (threshold 0.70, weights 1.0/0.85/0.70, edit table 0/1/2) | Code Examples | Wrong ranking feel; they are named constants, tuned in tests |
| A6 | Neutral badge color is `Color.Pastel.Lavender` (the existing badge) | Pitfall 11 / SC | Cosmetic; spec only says "neutral" |
| A7 | LiteDB 5 document limit is 16 MB | Pitfalls | Official page says 16 MB while a search snippet said 1 MB; typed text never approaches either |
| A8 | Step names `Add tag '<n>'`, `Remove tag`, `Move tag`, `Edit contents`, `Create/Edit/Delete TAG '<n>'` (Create/Edit assumed by analogy to the Delete example) | Pattern 2/5 | Cosmetic; SW-3 |
| A9 | Contents paste restricted to plain text | Pitfall 4 | USER may want rich paste (D-OPEN-4) |

## Spec Conflicts and Gaps (flagged, not resolved)

| # | Where | Issue | Proposed resolution |
|---|-------|-------|---------------------|
| SC-1 | `architectural-decisions.md` §1.4 ("walking the FlowDocument") vs measurements | Literal FlowDocument walk costs ~1.6 s per 500 ITEMs on the UI thread; XML walk of the same stored XAML is equivalent and 160x faster | SW-1: reword to "walking the stored XAML (an XML document)"; Phase 6 export walkers may reuse it |
| SC-2 | `ui-ux-specs.md` §2.6 `Settings.CreateNewTag` `Ctrl+N` vs §2.3 `Backlog.CreateItem` `Ctrl+N` | Same gesture on two surfaces; legal by the "unique within its surface" rule, but both are window-level in this app | Router (Pattern 6); no spec change |
| SC-3 | `ui-ux-specs.md` §2.4 `EditItem.OpenLink` ("Click on ... an embedded link in the Contents") and `system-use-cases.md` Open LINK step 1 vs *Edit ITEM Contents* | In an editable RichTextBox a plain click places the caret; WPF only follows links with `IsDocumentEnabled` and Ctrl+Click | Phase 5 decision: Ctrl+Click in editable mode, plain click in read-only; raise then. Phase 4 keeps `NavigateUri` verbatim |
| SC-4 | `ui-ux-specs.md` §2.3 `Backlog.OpenEditItem` and `system-use-cases.md` Open ITEM for Editing 1a ("a TAG badge ... its action is performed instead") | No registry row or use case defines any action of a card TAG badge | Treat the badge as an inert, non-opening element; ask whether a click should add `#tag` to the filter (would need a row) |
| SC-5 | `ui-ux-specs.md` §2.4 Rules "When focus enters Contents, the caret goes to its start" vs `EditItem.EditContent` "Click in the Contents editor" | A click must place the caret where clicked | Apply caret-to-start to keyboard entry only |
| SC-6 | `system-use-cases.md` Create new TAG/Edit TAG ("selects a color"), `entity-model.md` §2.2 vs `ui-ux-specs.md` §1.2 (semantic colors soft pastels) | No color-selection control is specified | D-OPEN-2: swatch palette + hex field |
| SC-7 | `ui-ux-specs.md` §1.2 contrast rule vs UI-05 "always readable" | Rule yields ≥ 3.8:1, not WCAG AA 4.5:1, for mid-luminance colors | Palette/generator avoid the band (Pitfall 9) |
| SC-8 | `system-use-cases.md` Filter BACKLOG 3 ("`#` followed by non-whitespace") | `C#`, `a#b`, a lone `#` are ambiguous | `#` opens a token only at start or after whitespace and needs a character; else free text |
| SC-9 | `ui-ux-specs.md` §2.3 `Backlog.Filter:Clear` `Esc`, §2.4 `AddTag:Cancel` `Esc`, §2.4 `EditItem.Close` `Esc` | Priority among Esc consumers is not stated | Order: close suggestion list, else cancel tag entry (only if the bar has text), else clear filter / close page |
| SC-10 | `architectural-decisions.md` §1.4a vs Filter BACKLOG 3 | "Field score ... each query token against the best token of the field" is per field: a query whose words sit in Title and Description separately matches neither | Keep the literal per-field contract; mention to the USER |
| SC-11 | `system-use-cases.md` Undo Last Change (verbs: Create, Archive, Move, Default order, Schedule, Unschedule) vs `ui-ux-specs.md` §2.1 example `Delete TAG 'work'` | TAG verbs are only implied | SW-3 adds Create/Edit/Delete TAG |
| SC-12 | `system-use-cases.md` Add TAG (types `#` + name) | Text typed without `#`, Backspace on an empty bar, `Tab` on an empty bar, focus after a terminator are unspecified | Proposal: text without `#` is accepted as if `#` were typed; terminators commit and keep focus in the bar; an empty bar lets Tab/Backspace behave natively; no keyboard removal of badges (the "x" is a Tab stop) |
| SC-13 | `ui-ux-specs.md` §1.7 (40 DIP minimum) vs the small circular "x" on badges (§2.4 `RemoveTag`, §2.6 `EditTag`/`DeleteTag`) | Same tension as Phase 3 C2 (`Size.IconButtonSmall` = 28) | Reuse `Style.IconButton.CircularSmall`; settle with the C2 decision |

Spec write-back candidates (diffs to present to the USER, nothing edited): **SW-1** arch §1.4 wording (SC-1); **SW-2** entity-model/ui-ux note that TAG colors for random assignment are pastel/deep tones and the palette is the color selection control (SC-6/7); **SW-3** `system-use-cases.md` Undo Last Change verbs and `ui-ux-specs.md` §2.1 page-history step names for tags and contents (SC-11, A8).

## Open Questions (RESOLVED)

All six were decided by the orchestrator on 2026-11-18 (the USER delegated minor decisions; spec changes remain proposals awaiting the USER's confirmation).

1. **D-OPEN-1 (SW-1):** accept the XML walk of the stored XAML instead of a FlowDocument walk? RESOLVED: yes (measured); spec refinement stays a proposal.
2. **D-OPEN-2:** TAG color selection control. RESOLVED: swatch palette (C# data) plus a `#RRGGBB` field. Research recommendation: a grid of ~16 palette swatches (pastel and deep, outside the weak-contrast band) plus an optional `#RRGGBB` field; when editing a TAG whose current color is not in the palette, show it as an extra selected swatch. Random assignment draws an unused palette color first, then a random pastel HSL until the hex is unused.
3. **D-OPEN-3:** text-color/background palette for the editor (same C# palette mechanism, plus a "default" entry that removes the property). RESOLVED: fixed palette as C# data.
4. **D-OPEN-4:** paste policy for Contents: plain text only (recommended) versus keeping external formatting. RESOLVED: plain text only.
5. **D-OPEN-5:** page-history step names for tags/contents (A8) and the Phase 5 click-versus-Ctrl+Click decision for embedded links (SC-3). RESOLVED: use the research step names; link opening belongs to Phase 5.
6. **D-OPEN-6:** Undo of `Delete TAG` after an implicit creation of the same name: fail gracefully (recommended) or empty the session history. RESOLVED: fail gracefully.
7. **Plan size:** STATE.md says to split the phase if planning shows it is too large. The seams are clean (Core pieces / SETTINGS slice / BACKLOG filter / ITEM PAGE tag bar / Contents editor); see the suggested decomposition below. Recommendation: keep one phase, spike the editor first.

## Suggested Plan Decomposition (for the planner)

| Wave | Plan | Content | Reqs |
|------|------|---------|------|
| 1 | 04-01 Spike | RichTextBox editor in the ITEM PAGE: codec, whitelist, empty normalization, debounce, native undo reset, Ctrl+K seam; proves round trip through LiteDB and relaunch | ITEM-06, STORE-04 |
| 1 | 04-02 Core search | `FilterQuery`, `FuzzyScorer`, `ContentsXaml.ToPlainText`, `BacklogFilter`, constants block, exhaustive unit tests | BKLG-11, INTEG-04, STORE-04 |
| 1 | 04-03 Core TAGs | `TagRepository` (Update/Delete/FindById/GetAll), `TagService`, `TagColors`, `TagContrast`, `TagNameRules`, snapshot steps + confirmation metadata, tests | SETT-05..07, UI-05 |
| 2 | 04-04 SETTINGS TAG list | badges, empty state, New TAG (Ctrl+N router), edit/delete dialogs, undo/redo wiring, registry rows, icons (`pencil`, `plus`) | SETT-01, 05, 06, 07 |
| 2 | 04-05 BACKLOG filter | filter field, search/clear buttons, suggestions, `IsFiltered` gating, no-match message, badge colors on cards, inert badge click, tests for reset on navigation | BKLG-11..15, UI-05 |
| 3 | 04-06 ITEM PAGE draft + tag bar | `ItemDraft` Tags/Contents, `ItemEditService` validation, tag bar, suggestions, implicit creation, remove | ITEM-03, 04 |
| 3 | 04-07 Badge reorder | `TagReorderController`, `TagSlot`, Esc/dialog handling | ITEM-05 |
| 4 | 04-08 Contents integration | toolbar (B/I/U, colors, link), `LinkDialogViewModel`, page-history steps, focus rules and Up/Down map | ITEM-06, ITEM-23 |
| 5 | 04-09 Smoke + write-back | new scenarios in `scripts/smoke-phase1.ps1`, USER-run checkpoint, SW-1..SW-3 list | all |

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | build, tests, spikes | yes | 10.0.403 | none needed |
| WPF desktop runtime | RichTextBox spikes and view tests | yes (spikes ran) | net10.0-windows | none needed |
| LiteDB | store | yes | 5.0.21 (package cache) | none needed |
| Interactive desktop | smoke scenarios (real keyboard/mouse) | USER-run, idle desktop | - | tests in `WpfTestHost` cover most; real drag/focus items go to the smoke checkpoint |

No missing dependency. The new Icons (`link`, `pencil`, `magnifying-glass`, `plus`) are vector paths added to `Resources/Tokens/Icons.xaml` and documented in `Icons.README.md` (Heroicons, MIT), like the existing set.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | MSTest 4.5.2 on `net10.0-windows`; WPF tests through `WpfTestHost.Run` (single STA dispatcher) |
| Config file | `tests/Todo2026.Tests/Todo2026.Tests.csproj`, `MSTestSettings.cs` |
| Quick run command | `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "TestCategory=Unit&FullyQualifiedName~Fuzzy"` (adjust the name filter per plan) |
| Full suite command | `powershell -File scripts/verify.ps1` (build + all tests; baseline 653 passed, 2 skipped) |

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command (class) | File Exists? |
|--------|----------|-----------|---------------------------|-------------|
| ITEM-03 | `#name` + terminator/suggestion adds; unknown name creates TAG with unused color; duplicates ignored | unit + VM | `ItemPageTagBarTests` | Wave 0 |
| ITEM-04 | "x" removes from draft only; set unchanged; no confirmation | VM | `ItemPageTagBarTests` | Wave 0 |
| ITEM-05 | slot maths, drop same position = no step, Esc/outside aborts | unit + WPF | `TagSlotTests`, `TagReorderControllerTests` | Wave 0 |
| ITEM-06 | B/I/U/color/background/link survive Save + reopen DB; empty -> `""`; whitelist rejects `Button` | unit + WPF | `ContentsCodecTests`, `ContentsXamlTests`, `ContentsPersistenceTests` | Wave 0 |
| ITEM-23 | Up/Down map; first/last visual line rule; caret to start on keyboard entry | WPF | `ItemPageFocusTests` | Wave 0 |
| SETT-01 | alphabetical badges, empty state, store-unavailable hides section | VM + WPF | `SettingsPageViewModelTests` | Wave 0 |
| SETT-05 | create, no spaces, case-insensitive unique, existing name recolors, undo/redo with confirmation | service + VM | `TagServiceTests` | Wave 0 |
| SETT-06 | rename updates OPEN/SCHEDULED only, keeps position in Tags, LastModifiedDate and ordering unchanged, collision and no-change disabled | service | `TagServiceTests` | Wave 0 |
| SETT-07 | confirm only when carried; archived untouched; undo restores tag list positions | service + VM | `TagServiceTests` | Wave 0 |
| BKLG-11 | typo, partial, word order, ranking Title > Description > Contents, link text not searched, `#tag` AND, ties keep order | unit | `FuzzyScorerTests`, `FilterQueryTests`, `BacklogFilterTests` | Wave 0 |
| BKLG-12 | `#` and prefix suggestions, completion | unit + VM | `TagSuggestionsTests` | Wave 0 |
| BKLG-13 | Clear/Esc; move and default order disabled; re-evaluated after Undo | VM | `BacklogFilterViewModelTests` | Wave 0 |
| BKLG-14 | no-match message distinct from empty BACKLOG | VM + WPF | `BacklogFilterViewModelTests` | Wave 0 |
| BKLG-15 | new page after open/close ITEM PAGE has empty filter | VM | `BacklogFilterViewModelTests` | Wave 0 |
| STORE-04 | `ToPlainText` skips `Hyperlink`, decodes entities, XAML round trip | unit | `ContentsXamlTests` | Wave 0 |
| INTEG-04 | constants block ordering Title > Description >= Contents | unit | `FuzzyScorerTests.WeightsKeepTheSpecOrdering` | Wave 0 |
| UI-05 | contrast pick for sample colors (the table in Pitfall 9), neutral badge | unit | `TagContrastTests` | Wave 0 |

Also update `ActionRegistryConformanceTests` (new rows, `ExpectedWindowLevelIds`), `IconTests`, `TabStopTests` (badge "x" buttons are Tab stops, ItemsControls are not), and `SafetyScanTests`/`DesignTokenTests` still pass untouched.

### Sampling Rate
- **Per task commit:** quick filtered run of the touched test classes (< 30 s).
- **Per wave merge:** `scripts/verify.ps1`.
- **Phase gate:** `verify.ps1` green, `scripts/publish.ps1`, then the USER-run `smoke-phase1.ps1 -Scenario All` including new scenarios `Tags`, `Contents`, `Filter`, `SettingsTags` (real typing of `#name`, real badge drag, Ctrl+K dialog, Up/Down at the Contents edges, Ctrl+T inside Contents, Esc priority, relaunch persistence), then `/gsd-verify-work`.

### Wave 0 Gaps
- [ ] All test classes named above (none exist).
- [ ] `BacklogFixture`: add `TagRepository`, `TagService`, helpers to seed tagged ITEMs and rich Contents.
- [ ] A rich-document corpus (bold, italic, underline, colors, links with spaces/relative/UNC targets, entities, empty) shared by codec, plain-text and persistence tests.
- [ ] Framework install: none.

## Security Domain

`security_enforcement` is enabled (ASVS level 1, block on high).

### Applicable ASVS Categories
| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication / V3 Session | no | single-user offline (arch §1.6) |
| V4 Access Control | no | file-system permissions only |
| V5 Input Validation | yes | TAG name rules in Core, draft duplicate-tag check in `ItemEditService`, link target `Uri.TryCreate`, filter regex with timeout, XAML whitelist |
| V6 Cryptography | no | none |
| V10 Malicious Code / V14 Config | yes | never parse stored XAML without the whitelist; no `Process.Start` in this phase (opening links is Phase 5) |

### Known Threat Patterns for this stack
| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Crafted `Contents` XAML instantiating arbitrary types via `XamlReader.Parse` (spike: `Button` created) | Tampering/Elevation | Core whitelist of elements and attributes before parsing; reject `{` markup extensions, `x:`/event attributes, foreign `xmlns` |
| Entity expansion in the XAML string | DoS | `XmlReaderSettings.DtdProcessing = Prohibit`; documents are small |
| Malicious paste (HTML/RTF/image) | Tampering | text-only paste handler (D-OPEN-4) |
| Regex DoS in `#tag` parsing | DoS | linear pattern plus match timeout |
| Hostile link target text (`javascript:`, UNC) stored in Contents | Spoofing | not opened in this phase; Phase 5 validates when opening (INTEG-01); store verbatim |
| Raw exception text in notices | Info disclosure | existing `StoreFailure.Describe` risk accepted in Phase 1 (AR-4); keep using it |
| TAG name with control characters | Tampering | reject whitespace/control chars in `TagNameRules` |

## Sources

### Primary (HIGH confidence)
- Repository files read this session (cited inline): `.specs/*.md`, `.planning/REQUIREMENTS.md`, `STATE.md`, `ROADMAP.md`, `03-VERIFICATION.md`, `src/Todo2026.Core/**` (Tag.cs, Item.cs, ItemDraft.cs, ItemEditService.cs, BacklogService.cs, HistoryStep.cs, ChangeHistory.cs, TagRepository.cs, StoreFile.cs, StoreMapper.cs, ActionRegistry.cs), `src/Todo2026.App/**` (ItemPageViewModel*.cs, ItemPageView.xaml(.cs), BacklogPageViewModel.cs, BacklogCardView.xaml, DashboardViewModel.cs, SessionHistoryCommands.cs, SettingsPageViewModel.cs, CompositionRoot.cs, CardReorderController.cs, InsertionSlot.cs), `tests/Todo2026.Tests/{DesignTokenTests,ActionRegistryConformanceTests}.cs`, `Directory.Packages.props`.
- Spikes run this session (scratchpad `spike1`, net10.0-windows, WPF): XAML round trip and size, idempotence, hyperlink target fidelity, hostile XAML, `GetLineStartPosition` first/last line detection, hyperlink insertion over a selection, `XamlWriter.Save`/`XamlReader.Parse` timings, XmlReader walk timing.
- Contrast figures computed in Python from the WCAG formula this session.

### Secondary (MEDIUM confidence)
- LiteDB BSON document page (document size) [CITED: litedb.org/docs/bsondocument, states 16 MB; a search snippet claimed 1 MB]
- `RichTextBox.IsDocumentEnabled` [CITED: learn.microsoft.com/dotnet/api/system.windows.controls.richtextbox.isdocumentenabled] and community Q&A on Ctrl+Click for hyperlinks in editable RichTextBox (web search, several consistent answers)

### Tertiary (LOW confidence)
- Behavior marked `[ASSUMED]` in the Assumptions Log (A1-A9), to be confirmed in the smoke checkpoint or by the USER.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH, no new packages; versions read from the repo
- Architecture: HIGH for Core/draft/history extension (mirrors Phase 2/3 code that was read); MEDIUM for the tag bar and editor UI composition
- Pitfalls: HIGH for serialization, performance and security (measured); MEDIUM for focus/key routing items marked `[ASSUMED]`

**Research date:** 2026-11-18
**Valid until:** 2026-12-18 (stable stack; the specs may change, re-check versions of `ui-ux-specs.md` 1.20, `system-use-cases.md` 1.55, `architectural-decisions.md` 1.13)
