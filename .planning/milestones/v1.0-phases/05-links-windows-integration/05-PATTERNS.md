# Phase 5: LINKs & Windows Integration - Pattern Map

**Mapped:** 2026-11-23
**Files analyzed:** 52 (29 new, 23 modified; test files grouped)
**Analogs found:** 46 / 52 (6 have no in-repo analog: all OLE/COM, MSG/EML, packaging and shell-association code)

All analog paths below were checked against `git ls-files`: they are tracked source, no gitignored mirror. Paths are relative to `C:/Projects/Todo26`. The probe sources named in 05-RESEARCH (`dragprobe`, `shellprobe`, `convsamples`, `FakeDataObject`) live only in the session scratchpad and are NOT in the repo; the plans must copy what they need into tracked files (the fake data object goes to `tests/Todo2026.Tests/Support/`).

## File Classification

### New files (src)

| New file | Role | Data flow | Closest analog | Match |
|---|---|---|---|---|
| `src/Todo2026.Core/Links/TargetClassifier.cs` | utility (pure policy) | transform | `src/Todo2026.Core/Tags/TagRules.cs` (message consts + pure checks) | role-match |
| `src/Todo2026.Core/Links/ExecutableTypes.cs` | utility (one list) | transform | `src/Todo2026.Core/Contents/ContentsXaml.cs` lines 24-52 (static `HashSet` allowlists) | role-match |
| `src/Todo2026.Core/Links/ManagedPath.cs` (resolve, contain, slug, names) | utility | transform / file-path | `src/Todo2026.Core/Settings/DataPathResolver.cs`, `Settings/DataPathValidator.cs` (path rules) | role-match |
| `src/Todo2026.Core/Links/LinkRules.cs` | utility | transform | `src/Todo2026.Core/Tags/TagRules.cs` | exact role |
| `src/Todo2026.Core/Links/LinkList.cs` (+ a `LinkDraft(Caption, Target)` record) | model (immutable value, sequence equality) | transform | `src/Todo2026.Core/Backlog/TagList.cs` | exact |
| `src/Todo2026.App/Services/Links/ITargetLauncher.cs` + `ShellTargetLauncher.cs` | service (shell seam) | request-response | `src/Todo2026.App/Services/DialogHost.cs` (small App service) + `PageNavigator.cs`; no launcher exists | partial |
| `src/Todo2026.App/Services/Links/IFileAssociation.cs` + `ShellFileAssociation.cs` | service (P/Invoke seam) | request-response | none in repo (analyzer rules from RESEARCH Pitfall 9) | no analog |
| `src/Todo2026.App/Services/Links/TargetOpener.cs` (+ `ITargetOpener`) | service | request-response | `src/Todo2026.Core/Backlog/ItemEditService.cs` (primary-ctor service) + notice style of `ItemPageViewModel.Tags.cs` | role-match |
| `src/Todo2026.App/Services/Links/IManagedFileStore.cs` + `ManagedFileStore.cs` | service | file-I/O | `src/Todo2026.Core/Storage/StoreFile.cs` (file I/O with `StoreFailure`) | role-match |
| `src/Todo2026.App/Services/Links/DocxWriter.cs` | service | file-I/O | none (System.IO.Packaging, WindowsBase) | no analog |
| `src/Todo2026.App/Services/Drops/IDropReader.cs`, `OleDropReader.cs`, `DropResult.cs`, `OleInterop.cs` | service (COM interop) | event-driven / transform | none; seam style from `ViewModels/IContentsEditor.cs` | no analog |
| `src/Todo2026.App/Services/Email/IEmailConverter.cs` + `MsgEmailConverter.cs` | service | transform | none (new packages) | no analog |
| `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs` | view model partial | CRUD on draft | `src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs` | exact |
| `src/Todo2026.App/ViewModels/LinkRowViewModel.cs` (kind icon key, caption, automation names) | view model (row) | transform | `src/Todo2026.App/ViewModels/TagBadgeViewModel.cs` | exact |
| `src/Todo2026.App/ViewModels/Dialogs/DeleteItemFilesDialogViewModel.cs` (3 choices + enum, Cancel first) | dialog VM | request-response | `src/Todo2026.App/ViewModels/Dialogs/ArchiveDeleteDialogViewModel.cs` | exact |
| `src/Todo2026.App/ViewModels/Dialogs/RemoveLinkDialogViewModel.cs` (keep file / delete on Save) | dialog VM | request-response | `ArchiveDeleteDialogViewModel.cs` (enum + commands) | exact |
| `src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml(.cs)`, `RemoveLinkDialogView.xaml(.cs)` | dialog view | - | `src/Todo2026.App/Views/Dialogs/ArchiveDeleteDialogView.xaml` | exact |
| `src/Todo2026.App/Views/LinksView.xaml(.cs)` | view (control with list + 2 buttons, drop target) | event-driven | `src/Todo2026.App/Views/TagBarView.xaml(.cs)` | exact |
| `src/Todo2026.App/Views/Reorder/LinkReorderController.cs` (+ `LinkDragAdorner` or reuse `DragAdorner`) | controller (vertical list reorder) | event-driven | `Views/Reorder/CardReorderController.cs` (vertical, grip Thumb) + `TagReorderController.cs` (page watch, Esc) | exact |

### Modified files (src)

| File | Member to extend | Reason |
|---|---|---|
| `src/Todo2026.Core/Contents/ContentsXaml.cs` | `CheckAttribute` (line 275) + header comment (lines 6-13) | D-15 attribute-value allowlist, corrected comment |
| `src/Todo2026.Core/Backlog/ItemDraft.cs` | add `Links` (and `StagedDeletions`) init property next to `Tags` (line 28); `From` (36), `ApplyTo` (48), header comments (lines 10-13, 47) | D-14, D-24 |
| `src/Todo2026.Core/Backlog/ItemEditService.cs` | `Save` validation block (lines 26-46) and the `ItemDraft.From(current) == normalized` no-op test (line 52) | Links + Contents validation, R-4, Pitfall 10 |
| `src/Todo2026.Core/Actions/ActionRegistry.cs` | new `ActionDefinition` fields after `EditItemEditLink` (line 280) and entries in `All` (lines 349-394) | six registry rows |
| `src/Todo2026.Core/History/StepNames.cs` | `Shorten`/`Quote` (internal, Core only) | step names "Add LINK '...'" reuse the 40/39 rule |
| `src/Todo2026.App/ViewModels/ItemPageViewModel.cs` | ctor (lines 24-50), `TrySave` (103-131), `RaiseDraftChanged` (144-155), `OnDialogsChanged` (160-168) | new services, staged deletions after Save, row refresh |
| `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs` | `ConfirmLeaveAsync` (22-47), `UnsavedChangesChoice.Discard` branch (line 43) | delete created files on Discard (2b.3a) |
| `src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs` | `Restore` (97-104) | snapshot carries staged deletions (D-24); `Create FILE` clears `_pageHistory` |
| `src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs` | `EditLinkAsync` (50-70), `CanEditLink` | dialog result validation changes (D-02); add `OpenLinkCommand` here or in Links partial |
| `src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs` | `Message` getter (lines 54-66), `PathOrUrl` const (line 16), `TargetPrompt` (line 36), ctor | D-02 hint, D-22/D-23, read-only Target mode |
| `src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml` | `TargetBox` (lines 20-28) | `IsReadOnly` binding; `LinkDialogView.xaml.cs` `OnLoaded` focus (25-32) goes to Caption when Target is read-only |
| `src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml(.cs)` + `ConfirmationDialogViewModel.cs` | `OnLoaded` focuses `ConfirmButton` (view line 23-24) | "Open this file?" needs initial focus on Cancel (D-17): add a VM flag, do not change the default |
| `src/Todo2026.App/Views/DialogOverlay.xaml` | `UserControl.Resources` (lines 9-31) | one `DataTemplate` per new dialog VM |
| `src/Todo2026.App/Views/ItemPageView.xaml` | StackPanel `Grid.Row="1"` (line 182-220), after `ContentsEditor` (line 219) | add `<views:LinksView x:Name="Links" />` |
| `src/Todo2026.App/Views/ContentsEditorView.xaml.cs` | ctor (77-95), `Attach` (349-387), `Release` (390-419) | Ctrl+Click, hand cursor, tooltip |
| `src/Todo2026.App/Services/ContentsLinks.cs` | header comment (lines 7-12 say "Nothing here opens a link") | corrected comment; add `LinkAt(point)` helper if kept here |
| `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs` | ctor (line 29), `ArchiveOrDeleteAsync` Delete branch (lines 272-289) | three-choice flow, files after record |
| `src/Todo2026.App/CompositionRoot.cs` | registrations (lines 21-48), `itemPage` factory (lines 68-77) | register new singletons; `ValidateOnBuild = true` fails the build of the provider otherwise |
| `src/Todo2026.App/Resources/Tokens/Icons.xaml` + `src/Todo2026.App/Resources/Icons.README.md` | after line ~40 of Icons.xaml; README "Icons added in Phase 4" table | 5 pinned icons (D-27) |
| `src/Todo2026.App/Resources/Tokens/Tokens.xaml` | only if a drop-highlight token is missing | see Shared Patterns "Tokens" |
| `src/Todo2026.App/Todo2026.App.csproj`, `Directory.Packages.props`, `scripts/publish.ps1` (`$expectedFiles`, lines 11-22), `THIRD-PARTY-LICENSES` | packages, `SatelliteResourceLanguages=en`, license copy like `None Include="Resources\Fonts\LICENSE-*.txt"` | D-20 |
| `scripts/smoke-phase1.ps1` | append `$Scenarios['Links']` after `$Scenarios['Contents']` (line 2190-2299), before the `All` block (line 2305) | D-16 |

### New and modified tests (tests/Todo2026.Tests)

| Test file | Analog | Notes |
|---|---|---|
| `LinkListTests.cs`, `LinkRulesTests.cs` | `TagListTests.cs`, `TagRulesTests.cs` | pure Core |
| `TargetClassifierTests.cs`, `ManagedPathTests.cs`, `ExecutableTypesTests.cs` | `ContentsXamlTests.cs` (DataRow reject/accept corpus, lines 18-41) | table from RESEARCH Pattern 5 |
| `TargetOpenerTests.cs` | `ItemPageTagBarTests.cs` (fakes, notices) | fakes for launcher and association |
| `ManagedFileStoreTests.cs`, `DocxWriterTests.cs` | `StoreFileTests.cs` + `Support/TempFolder.cs` | locked file via `FileShare.None` |
| `DropReaderTests.cs`, `MsgEmlConverterTests.cs` | none | fake `ComTypes.IDataObject` copied from probe into `Support/FakeDataObject.cs` |
| `ItemPageLinksTests.cs` (view model), `LinksViewTests.cs` (Wpf) | `ItemPageTagBarTests.cs` | |
| `LinkReorderControllerTests.cs` | `TagReorderControllerTests.cs`, `CardReorderControllerTests.cs` | scripted pointer, `Rig` helper |
| `ContentsEditorLinkTests.cs` | `ContentsLinkTests.cs`, `ContentsPasteTests.cs` | |
| `Phase5ActionRowsTests.cs` | `Phase4ActionRowsTests.cs` | surface, label, shortcuts, icon rows |
| Modified: `ItemDraftTests.cs`, `ItemEditServiceTests.cs`, `ContentsXamlTests.cs`, `LinkDialogViewModelTests.cs`, `ItemPageCloseTests.cs`, `ArchiveDeleteFlowTests.cs`, `TabStopTests.cs`, `Support/BacklogFixture.cs`, `Support/ContentsCorpus.cs` | | see per-file notes below |

## Pattern Assignments

### `src/Todo2026.Core/Links/LinkList.cs` (model, sequence equality)

**Analog:** `src/Todo2026.Core/Backlog/TagList.cs` (84 lines). Copy the whole shape: private ctor over an array, `Empty`, `From`, immutable ops that return `this` when nothing changes, `IEquatable`, hash over elements.

```csharp
// TagList.cs:9-22
public sealed class TagList : IEquatable<TagList>
{
    public static TagList Empty { get; } = new([]);
    private TagList(string[] names) => Names = names;
    public IReadOnlyList<string> Names { get; }
    public static TagList From(IEnumerable<string> names) { ... list.Length == 0 ? Empty : new TagList(list); }
```
```csharp
// TagList.cs:39-53 : Move(name, targetIndex) clamps to the RESULTING list and returns `this` when equal
var rest = Names.Where((_, position) => position != index).ToList();
rest.Insert(Math.Clamp(targetIndex, 0, rest.Count), Names[index]);
var moved = new TagList([.. rest]);
return moved.Equals(this) ? this : moved;
// TagList.cs:55-56 equality
other is not null && Names.SequenceEqual(other.Names, StringComparer.Ordinal);
```
Differences to apply: the element is a value `record LinkDraft(string Caption, string Target)` (the domain `Link` in `Core/Domain/Link.cs` is a mutable class and cannot be the element; `ApplyTo` maps to `new Link { Caption, Target }`). Duplicates ARE allowed (ITEM-11), so there is no `IndexOf` by key: ops are by index: `Add(link)`, `Replace(index, link)`, `RemoveAt(index)`, `Move(from, target)` with the same clamp-and-return-`this` rule. `Move` returning `this` on an equal result is what makes `Edit(...)` a no-op for "drop at the current position" (see ItemPageViewModel.Properties.cs lines 35-50).
**Namespace/folder convention:** `Todo2026.Core.Links` (new folder, like `Core/Tags`, `Core/Search`); `ItemDraft` stays in `Todo2026.Core.Backlog` and imports it.

---

### `src/Todo2026.Core/Links/LinkRules.cs`, `TargetClassifier.cs` (pure policy)

**Analog:** `src/Todo2026.Core/Tags/TagRules.cs` (static class, message constants are the single source of the dialog texts, `string? XxxError(...)` returns null when valid).

```csharp
// TagRules.cs:5-39
public static class TagRules
{
    public const string NameRequired = "Enter a name.";
    ...
    public static string? NameError(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) { return NameRequired; }
        ...
        return name.Length > MaxNameLength ? NameTooLong : null;
    }
}
```
Use the same shape: `LinkRules.CaptionError`, `TargetError`; the D-02 hint constant `"Enter a file path or an http, https or mailto address."` lives in `LinkRules` (or `TargetClassifier`) and `LinkDialogViewModel` references it, as the dialog texts reference `TagRules` today (`TagEditorDialogViewModel`). `TargetClassifier` is a pure `net10.0` class (no WPF): shape test regex `^[A-Za-z][A-Za-z0-9+.\-]+:` and the full table are in 05-RESEARCH Pattern 5; the containment function in "Code Examples" is the body of `ManagedPath.ResolveManaged`. Never `Path.Combine` untrusted rooted text.
**Test pattern:** `ContentsXamlTests.cs:18-41` (DataRow table + `Assert.IsFalse(...)` + reason) for the reject corpus; `TagRulesTests.cs` for messages.

---

### `src/Todo2026.Core/Links/ExecutableTypes.cs`

**Analog:** `ContentsXaml.cs:24-52`: `private static readonly HashSet<string> X = new(StringComparer.Ordinal) { ... };`. Use `StringComparer.OrdinalIgnoreCase`, one class, one public `static bool RunsCode(string path)`. Test: D-01's list is a subset (RESEARCH Pattern 5 list).

---

### `src/Todo2026.Core/Contents/ContentsXaml.cs` (MODIFY, plan 05-01, D-15)

**Extend:** `CheckAttribute(XmlReader, out string?)` at lines 275-314. Today it checks namespace (280-297), event attributes (299-303) and markup extension (305-310) only; every other attribute value passes. Add a per-(element, attribute) value allowlist AFTER line 303 and BEFORE `reason = null; return true;`:

```csharp
// existing tail (ContentsXaml.cs:305-313) - insert the new check before the final accept
if (value.StartsWith('{') && !value.StartsWith("{}", StringComparison.Ordinal)) { reason = $"The attribute '{name}' holds a markup extension."; return false; }
reason = null;
return true;
```
`CheckAttribute` does not know the element name: `CheckAttributes(reader, out reason)` is called from `CheckElement` (line 249) where `name` is in scope, so pass `name` (or read `reader.LocalName` after `MoveToElement`, which `CheckAttributes` already does at 264/270). Value grammars from RESEARCH Pitfall 11 (`Foreground`/`Background` `#RGB|#ARGB|#RRGGBB|#AARRGGBB`; enums closed; `NavigateUri` length cap and no leading `{`; refuse `FontFamily`, `Command*`, `TargetName`, unknown attributes). Drive from `tests/Todo2026.Tests/Support/ContentsCorpus.cs` (every case must still validate; `ContentsCodecTests` loads the corpus) and add the auditor probes as DataRows to `ContentsXamlTests.TryValidate_RejectsHostileConstructs_WithAReason` (lines 18-41 shape: `[DataRow("name", "<body>", "rootAttributes")]`). Correct the misleading header comment at lines 6-13 ("with plain attributes").
**Do not break:** `TryValidate_AcceptsTheTextElementsAndColorAttributesOfTheEditor` (lines 71-81) and the TextDecorations tests (86-114); `ContentsCodec` (App) calls `TryValidate` before parsing.

---

### `src/Todo2026.Core/Backlog/ItemDraft.cs` (MODIFY)

**Extend** the `Tags` init-property pattern (lines 21-28):
```csharp
public string Contents { get; init; } = "";
public TagList Tags { get; init; } = TagList.Empty;
```
Add `public LinkList Links { get; init; } = LinkList.Empty;`. Record equality then covers it because `LinkList` is `IEquatable` (this is why `TagList` is a class with `Equals`, not a `List<T>`).
- `From(Item)` (lines 36-45): add `Links = LinkList.From(item.Links.Select(l => new LinkDraft(l.Caption, l.Target)))` inside the existing `{ Contents = ..., Tags = ... }` initializer.
- `ApplyTo(Item)` (lines 48-57): add `item.Links = [.. Links.Items.Select(l => new Link { Caption = l.Caption, Target = l.Target })];` (same style as `item.Tags = [.. Tags.Names];` line 53). Fix the comment at line 47 ("Status, dates and Links stay as they are") and the header at lines 10-13.
- **`StagedDeletions` (D-24, Pitfall 10):** if carried in the draft (decision of RESEARCH Open Question 6), it must be an immutable sequence-equal list too, must NOT be written by `ApplyTo`, must be empty in `From(item)` (so a draft with staged deletions is `!=` baseline: `HasChanges` is true), and `ItemEditService.Save` must compare `From(current) == normalized with { StagedDeletions = empty }` or the no-op test at `ItemEditService.cs:52` will treat a deletion-only draft as a change and rewrite the record, bumping `LastModifiedDate`.
**Tests to extend:** `ItemDraftTests.cs` (pattern at lines 12-48: `Baseline()` + `with { ... }` + `Assert.AreNotEqual`; `Contents_AreWhatSeparatesTwoDrafts_AndApplyToWritesThem` is the template for Links).

---

### `src/Todo2026.Core/Backlog/ItemEditService.cs` (MODIFY)

**Extend** `Save(Guid id, ItemDraft draft)`. Validation block is lines 26-46; copy its style: throw `ArgumentException(message, nameof(draft))` BEFORE the transaction.
```csharp
// ItemEditService.cs:32-46
var seen = new HashSet<string>(StringComparer.Ordinal);
foreach (var name in draft.Tags.Names)
{
    if (TagRules.NameError(name) is { } nameError) { throw new ArgumentException(nameError, nameof(draft)); }
    if (!seen.Add(Tag.KeyOf(name))) { throw new ArgumentException("An ITEM cannot carry the same TAG twice.", nameof(draft)); }
}
```
Add (a) `foreach (var link in draft.Links.Items)` with `LinkRules.CaptionError/TargetError` (duplicates allowed, so no `seen`), (b) `if (draft.Contents.Length > 0) ContentsXaml.EnsureAllowed(draft.Contents)` translating `FormatException` to `ArgumentException` (R-4; an empty Contents is valid, `TryValidate` rejects ""), with `using Todo2026.Core.Contents;`.
**Constraint (D-26):** this file contains `ItemRepository` and the new code must not contain `.Delete(` or `DeletePermanently(`: file deletion NEVER goes here (`ArchitectureTests.ItemDeletion_HasExactlyOneUserPath`, lines 43-48, expected deleters are exactly `BacklogService.cs, ItemRepository.cs`).
**Tests to extend:** `ItemEditServiceTests.cs` (tag rejection tests at lines 201-247 are the template: reject, then assert the store snapshot unchanged).

---

### `src/Todo2026.Core/Actions/ActionRegistry.cs` + `Phase5ActionRowsTests.cs`

**Analog rows:** lines 258-285 (`EditItemRemoveTag`, `EditItemReorderTags`, `EditItemEditLink`). Add after line 285:
```csharp
public static readonly ActionDefinition EditItemAddLinkManual = new(
    "EditItem.AddLink:Manual",
    "EditItem.Links",
    "Add link",
    [],
    "Button \"Add link\" on the Links control; opens the link dialog");
```
Same for `EditItem.AddLink:CreateAndLink` ("New document"), `EditItem.EditLink` ("Edit link"), `EditItem.RemoveLink` ("Remove link"), `EditItem.MoveLink` (label "Grip handle", shortcut `["Esc"]`), `EditItem.OpenLink` ("Open link"). Then append all six to `All` (lines 349-394; `WindowLevel` untouched). The spec rows already exist at `.specs/ui-ux-specs.md` lines 226-231; `ActionRegistryConformanceTests.EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts` (lines 74-84) parses them with `RowPattern` (`| `<Action:ID>` | trigger | shortcut | label |`) and requires identical shortcuts, so the label, trigger text and shortcut must equal the spec rows. A surface dedicated to the Links control (`EditItem.Links`) keeps `Esc` of `MoveLink` from clashing with `EditItem.Close`: copy the reasoning of the comment at lines 219-222 and the test `FieldScopedEsc_NeverSharesASurfaceWithThePageLevelClose` (Phase4ActionRowsTests lines 101-113). `Phase5ActionRowsTests` copies `Phase4ActionRowsTests` lines 18-69 (Rows tuple array, registered once, none window-level) and lines 71-99 (icon rows: key, Heroicons name, `v2.2.0`, 64-hex hash).

---

### `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs` (view model partial)

**Analog:** `ItemPageViewModel.Tags.cs` (234 lines) and `.Properties.cs`. Copy:

1. **The one edit path** (`Properties.cs:35-50`): `private void Edit(string stepName, Func<ItemDraft, ItemDraft> change)` flushes text, computes, returns when `after == before` (no step, draft not marked), else `RebaseTextEdit`, `Draft = after`, `PushStep`. Every Links change goes through it.
2. **Step names (D-08)**, Tags precedent at `Tags.cs:170,181,190` and the cut helper at `Tags.cs:15,193-194`:
```csharp
Edit($"Add tag '{ShortTagName(tag.Name)}'", draft => draft with { Tags = draft.Tags.Add(tag.Name) });
private static string ShortTagName(string name) => name.Length > StepNameLimit ? name[..(StepNameLimit - 1)] + "…" : name;
```
Use `Edit($"Add LINK '{Short(caption)}'", draft => draft with { Links = draft.Links.Add(link) })`, "Edit LINK", "Remove LINK", "Move LINK". Do not add a third copy of the 40/39 rule: either generalise `ShortTagName` to `ShortStepName` in the partial or make `Core/History/StepNames.Shorten` public (it is `internal static`, so App cannot call it; changing visibility is a small decision for the planner).
3. **Dialog flow** (`Contents.cs:50-70`): `if (_dialogs.IsOpen) return; FlushTextEdit(); var result = await _dialogs.ShowAsync(new LinkDialogViewModel(...)); if (result is null) return;` then `Edit(...)`. "The answer is awaited BEFORE anything changes, so no edit spans an await."
4. **Notice style:** `_notifications.ShowError("The ITEM could not be saved", StoreFailure.Describe(ex) + " Your data is unchanged.")` (`ItemPageViewModel.cs:118`, `Tags.cs:165`). Open failures: title `"The link could not be opened"`, plain cause, `"Your data is unchanged."`. Catch filter style: `catch (Exception ex) when (ex is not OutOfMemoryException)`.
5. **RelayCommand with CanExecute:** `[RelayCommand(CanExecute = nameof(CanEditLink))]` (`Contents.cs:50,73`) and `NotifyCanExecuteChanged` in `OnDialogsChanged` (`ItemPageViewModel.cs:160-168`); a new command that depends on `IsDialogOpen` must be added there too.
6. **Row collection refresh:** `RefreshTagBadges()` (`Tags.cs:218-233`) is called from `RaiseDraftChanged` (`ItemPageViewModel.cs:144-155`): rebuild only when `wanted.SequenceEqual(...)`, so use a `record LinkRowViewModel` (value equality like `TagBadgeViewModel`) and call `RefreshLinkRows()` in `RaiseDraftChanged`.
7. **Created/staged file sets:** page fields (not persisted); `TrySave` (`ItemPageViewModel.cs:103-131`) after `_editService.Save(...)` succeeds: clear created set, delete staged files via `IManagedFileStore`, report leftovers with `ShowError`; a delete failure never returns false. The `_baseline = ItemDraft.From(saved); _pageHistory.Clear(); Draft = _baseline;` lines (124-127) already reset the staged set if it travels in the draft.
8. **Create FILE and add LINK** empties the page history: `_pageHistory.Clear()` (exists at line 126; `ChangeHistory.Clear`) with no `PushStep`.
9. **Read-only mode:** Phase 6 wires it; keep the code mode-aware with a `bool` property on the page that the commands consult (only Open stays enabled).

**Constructor change:** `ItemPageViewModel(Item, ItemEditService, DialogHost, NotificationCenter, PageNavigator, TagService)` (lines 24-31) gains the opener, file store, drop reader/converter, `TimeProvider`. Three construction sites must change together: `CompositionRoot.cs:69-76` (the factory lambda lists `provider.GetRequiredService<...>()` per argument), `tests/Todo2026.Tests/Support/BacklogFixture.cs:125` (`NewItemPage(Item)`), and nothing else (grep shows no other `new ItemPageViewModel(` in src or tests). Fixture gets fakes (`FakeTargetOpener`, `FakeManagedFileStore`) with defaults so existing tests are untouched.

---

### `src/Todo2026.App/ViewModels/LinkRowViewModel.cs`

**Analog:** `TagBadgeViewModel.cs` (record with a derived `AutomationStatus` and `RemoveAutomationName`). Row: `(Caption, Target)` plus derived `IconKey` ("Icon.Globe" / "Icon.Folder" / "Icon.Document" / "Icon.Envelope" / "Icon.DocumentText"; kind from text only, never the disk), `OpenAutomationName`, `RemoveAutomationName => $"Remove LINK '{Caption}'"`. Binding an icon key to a `Path.Data`: `Views/IconKeyConverter.cs` exists (used by navigation); reuse it.

---

### `src/Todo2026.App/Views/LinksView.xaml(.cs)`

**Analog:** `TagBarView.xaml(.cs)`. Copy:
- XAML header (`TagBarView.xaml:1-7`): `Focusable="False" IsTabStop="False" AutomationProperties.AutomationId="ItemPage.Links"`.
- `ItemsControl x:Name` with `ItemsSource`, `Focusable="False"` and a DataTemplate per row (`TagBarView.xaml:12-48`). The "x" button pattern (lines 35-43): `AutomationProperties.AutomationId`, `AutomationProperties.Name="{Binding RemoveAutomationName}"`, `ToolTip`, `Style="{StaticResource Style.TagBadge.RemoveButton}"` (28 DIP, `Size.IconButtonSmall`), `Command="{Binding DataContext.RemoveTagCommand, RelativeSource={RelativeSource AncestorType=ItemsControl}}"`, `CommandParameter`, inner `<Path Style="{StaticResource Style.Icon.Small}" Data="{StaticResource Icon.Close}" />`. The pencil is the same with `Icon.Pencil` (`SettingsPageView.xaml:103-110` is the existing pencil button).
- Grip: a `Thumb` with `Style.Card.Grip` (`BacklogCardView.xaml:63-77`: `AutomationId="Card.Grip"`, `ToolTip="Drag to reorder"`); use `ItemPage.Link.Grip`, `Focusable=False` (the style is already used focusless; check `Card.xaml:50`).
- Secondary buttons: `Style.Button.Secondary` (`Buttons.xaml:203`), as in the Cancel button of `ConfirmationDialogView.xaml:17-20`. The caption as a link-styled Button so Space/Enter open it (RESEARCH Pattern 9, Tab stops).
- Code-behind lifecycle (`TagBarView.xaml.cs:19-40, 72-86, 129-157`): `DataContextChanged`/`Loaded` call `Attach(DataContext as ItemPageViewModel)`, `Unloaded` calls `Release()`, `ReferenceEquals(page, _page)` guard, `Reorder = new TagReorderController(this, Badges, page.MoveTag, page: page)` created in Attach and `Reorder?.Detach()` in Release.
- Drop target: `AllowDrop="True"` on this control only; handlers `DragEnter/DragOver/DragLeave/Drop` call the page, never the reader directly. `DragOver` returns `Copy` for every recognisable drag and `e.Handled = true` (D-18).
- Public static test hooks: `ContentsEditorView.FilterToPlainText(DataObjectPastingEventArgs)` (lines 102-117) and `TagBarView.HandlePaste` are "public so a test can call it without the system clipboard": do the same for the drop handler (accept a `System.Windows.IDataObject` or `ComTypes.IDataObject`).
- Tokens: no hex or literal `Margin/Padding/Fill/Stroke/...` values in XAML (`DesignTokenTests.Views_AndStyles_HardcodeNoStyleValues`, lines 167-193: attributes in `StyleValueProperties` must be `{StaticResource ...}`). Accent border and pale blue fill use `Brush.Accent`/`Brush.Pastel.Blue` and a border thickness from a token (`Border.Focus`, `Stroke.Focus` exist; a new token would need `DesignTokenTests` updates, see Shared Patterns).

---

### `src/Todo2026.App/Views/Reorder/LinkReorderController.cs`

**Primary analog (vertical list, grip Thumb):** `CardReorderController.cs` (382 lines). Copy: ctor (lines 46-64) registers `Thumb.DragStartedEvent/DragDeltaEvent/DragCompletedEvent` on the list with `AddHandler`; `Func<Point>? readPointer` for scripted tests; `Detach()`; the `Drag` inner class records every applied piece so the single `EndDrag()` can undo exactly what was applied; `Esc` consumed in `OnPreviewKeyDown` (lines 153-162) and `CancelActiveDrag` (166-176); `InsertionSlot.Compute(cards, pointerY, sourceIndex)` (line 286, 310) returns `(Slot, TargetIndex)`, `InsertionSlot.LineY`, `InsertionSlot.AutoScrollStep` (pure, `InsertionSlot.cs:9-52`); `DragAdorner(ScrollViewer, FrameworkElement)` (`DragAdorner.cs:11-60`) takes a `ScrollViewer`. The Links list sits inside the page column, which has no ScrollViewer of its own in `ItemPageView.xaml`; D-05 says "the list scrolls", so the list gets its own `ScrollViewer` and `DragAdorner` can be used unchanged with it.
**Secondary analog (page-aware cancel):** `TagReorderController.cs:136-176, 232-245` adds `page.DraftRestored += ...` and `page.PropertyChanged` watching `ItemPageViewModel.IsDialogOpen` so Undo, Redo or a dialog ends the drag with no change (D-07). Copy those four handlers into the Link controller. Also `_onMove(name, targetIndex)` is called only `if (target is { } index && index != source)` (TagReorder line 221 / CardReorder 144-147), which is why a drop at the current position is not a step.
Callback: `Action<int, int> onMove` bound to `page.MoveLink(from, target)` (index-based, because duplicates are allowed, unlike tag names).
**Tests:** `TagReorderControllerTests.cs:23-60` (`WithThreeTags(Action<Rig>)` rig: real `ItemPageView`, `WpfTestHost.Show`, scripted pointer, `Mouse.OverrideCursor = null` in `finally`); `CardReorderControllerTests.cs` for the Thumb event style; `InsertionSlotTests.cs` unchanged.

---

### `src/Todo2026.App/Views/ContentsEditorView.xaml.cs` (MODIFY: Ctrl+Click, D-03, D-25)

**Extend** the existing wiring: ctor lines 77-95 (subscribe `Editor.PreviewMouseLeftButtonDown`, `PreviewMouseMove`, `MouseLeave`; pattern is `Editor.GotKeyboardFocus += OnEditorGotKeyboardFocus;` line 93), `Attach` lines 349-387 (obtain the page; `page.AttachContentsEditor(this)` is line 380) and `Release` lines 390-419 (remove everything, reset cursor). Use `ContentsLinks.FindLink(TextPointer)` (`ContentsLinks.cs:20-30`, walks `Parent as TextElement` up to a `Hyperlink`) on `Editor.GetPositionFromPoint(point, snapToText: false)`, and `ContentsLinks.TargetOf(link)` (line 73-77: `link.NavigateUri?.OriginalString ?? ""`) as the opener input. The handler shape is in RESEARCH Pattern 6 (lines 409-422); `e.Handled = true` only when `Ctrl` or `Editor.IsReadOnly`. Opening goes through `page.OpenLinkCommand` (no new editor seam on `IContentsEditor`). Reset the cursor in `OnLostKeyboardFocus` (line 461-467 existing handler) for RESEARCH Pitfall 7.
**Tests:** `ContentsLinkTests.cs`, `ContentsPasteTests.cs` (constructed event args, no system clipboard); `ContentsToolbarTests.cs` for a real `ContentsEditorView` host.

---

### `src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs` + `LinkDialogView.xaml(.cs)` (MODIFY)

Existing members to change:
```csharp
// LinkDialogViewModel.cs:15-16, 36, 54-66
private const string PathOrUrl = "Enter a file path or a URL.";
public string TargetPrompt { get; } = "File path or URL";
public string Message { get { ... return Uri.TryCreate(Target.Trim(), UriKind.RelativeOrAbsolute, out _) ? "" : PathOrUrl; } }
```
Replace the `Uri.TryCreate` rule by `TargetClassifier` (D-02, D-23: a relative target is valid only if `ManagedPath` resolves it inside `Files\`; a read-only Target mode skips target validation). Add a second constructor/factory taking `(string caption, string target, bool targetReadOnly, string? targetDisplay)` for the drop dialog (D-22: shows "Email (saved as an .eml copy)"). `ConfirmLabel` ("Set link") and the heading may differ for the Links dialog ("Add link" / "Edit link"); `LinkContext` (record in `IContentsEditor.cs:6`) is the Contents-editor input, so the Links dialog needs its own constructor rather than a fake `LinkContext`. Result type `LinkResult(Caption, Target)` (line 8) is reusable.
`LinkDialogView.xaml`: add `IsReadOnly="{Binding IsTargetReadOnly}"` on `TargetBox` (lines 20-28); `LinkDialogView.xaml.cs` `OnLoaded` (25-32) decides the first focus from `FocusTargetFirst`; with a read-only target focus must go to `CaptionBox`.
**Tests to update:** `LinkDialogViewModelTests.cs` pins `PathOrUrl = "Enter a file path or a URL."` (line 14) and `Capture(...)` (lines 20-26: `new DialogHost().ShowAsync(dialog)` then `ConfirmCommand.Execute`); those expectations change with D-02.

---

### `src/Todo2026.App/ViewModels/Dialogs/DeleteItemFilesDialogViewModel.cs`, `RemoveLinkDialogViewModel.cs`

**Analog:** `ArchiveDeleteDialogViewModel.cs` (24 lines, whole file):
```csharp
public enum ArchiveDeleteChoice { Cancel, Archive, Delete }   // Cancel first: default(...) and every dismissal mean Cancel
public sealed partial class ArchiveDeleteDialogViewModel(string itemTitle) : DialogViewModel<ArchiveDeleteChoice>
{
    public string ItemTitle { get; } = itemTitle;
    [RelayCommand] private void Archive() => Complete(ArchiveDeleteChoice.Archive);
    [RelayCommand] private void Delete() => Complete(ArchiveDeleteChoice.Delete);
}
```
`DialogViewModel<TResult>` (`DialogViewModel.cs:13-40`): `CancelCommand` completes with `default`, so the enum's first member must be the safe value. View: `ArchiveDeleteDialogView.xaml` (button order Cancel, secondary, Primary; `Style.Button.Neutral` for the destructive option; `x:Name="ArchiveButton"` for the initial focus in the code-behind) + one `DataTemplate` in `DialogOverlay.xaml:9-31`. The new views follow the Esc binding of `ConfirmationDialogView.xaml.cs:29-44` (dialog-local `KeyBinding(viewModel.CancelCommand, ActionKeyBindings.ParseGesture("Esc"))`, no registry row, ui-ux-specs 1.16).
**Constraint:** neither dialog VM nor its view may contain the text `DeletePermanently(` (ArchitectureTests line 51-55: exactly `BacklogPageViewModel.cs`, `BacklogService.cs`).

---

### `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs` (MODIFY, BKLG-08)

**Extend** `ArchiveOrDeleteAsync` (lines 244-295): today `var choice = await _dialogs.ShowAsync(new ArchiveDeleteDialogViewModel(card.Title));` then a `switch` with the Delete branch at lines 272-289 calling `_service.DeletePermanently(id)` inside `try/catch (Exception ex) when (ex is not OutOfMemoryException)` with `_notifications.ShowError("The ITEM could not be deleted", ...)`. For an ITEM with managed files, read its managed targets BEFORE the delete (the record is gone after), show the three-choice dialog, and keep the ONE `DeletePermanently(` call site: restructure so both "Delete ITEM and files" and "Delete ITEM only" reach the same call, then delete files best effort through `IManagedFileStore` only when the choice asked for it and the record delete succeeded. The page test counts `page.Split("DeletePermanently(").Length - 1 == 1` (ArchitectureTests line 58): do not add a second call, and do not write the string `DeletePermanently(` in a comment either. The file must not contain `ItemRepository` together with `.Delete(` (it has no `ItemRepository` today; the ctor is `BacklogPageViewModel(BacklogService, BacklogRepository, DialogHost, PageNavigator, SessionHistoryCommands, NotificationCenter, TagService)`, created by `ActivatorUtilities.CreateInstance` in `CompositionRoot.cs:54` and by `BacklogFixture.NewPage()` line 119).
**Tests:** `ArchiveDeleteFlowTests.cs` (real `CompositionRoot` + real window, `WpfTestHost.Click(Find<Button>(cards[1], "Card.ArchiveDelete"))`, then `ArchiveDialog.Archive`), `ArchiveDeleteDialogViewModelTests.cs`.

---

### `src/Todo2026.App/Services/Links/ManagedFileStore.cs`

**Analog:** `src/Todo2026.Core/Storage/StoreFile.cs` (file I/O with plain-cause failure text via `StoreFailure.Describe`, `StoreFailure.cs:30-50`; `StoreFailure.Describe(ex)` is what every notice appends). Inject `StartupResult` (singleton registered at `CompositionRoot.cs:22`; `DataPath` is `StartupResult.DataPath`) and `TimeProvider` (`CompositionRoot.cs:43`; never `DateTime.Now`, architectural-decisions 1.3). API: `CreateUnique(kind, slug, bytes)`, `Delete(relativePath) -> bool`, `Resolve(relative)`. Atomic create `File.Move(tmp, final, overwrite: false)`, retry `-2`, `-3` on `IOException`. **Constraints (D-26):** the file must not mention `ItemRepository`; must not contain `File.SetAttributes`, `SetAccessControl`, `FileSystemAclExtensions`, `DirectorySecurity`, `FileSecurity` anywhere, comments included (`SafetyScanTests.ForbiddenApis`, lines 10-35).
**Test:** `StoreFileTests.cs` style with `Support/TempFolder.cs` (note TempFolder lives in tests so it may use attributes). Locked file via `new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None)` to prove "left on disk" is reported, not thrown.

---

### `src/Todo2026.App/Services/Links/TargetOpener.cs` and the seams

**Analog for style:** `ItemEditService` (primary-ctor service) and the App service files `NotificationCenter.cs` / `DialogHost.cs`. The opener decides in this order (RESEARCH Pattern 5 line 384): classify, resolve and contain, exists, runs-code confirmation (via `DialogHost.ShowAsync(new ConfirmationDialogViewModel("Open this file?", fileName, "Open") { ... })`, a Cancel-first initial-focus flag), association pre-check, then `ITargetLauncher.Start`. Launch on a worker (`Task.Run`) and marshal the notice back through `NotificationCenter.ShowError(title, detail)`. Return a result type rather than throwing so the page never sees an exception.
P/Invoke declarations: `internal`, PascalCase constants, no `StringBuilder` parameters (CA1401, CA1707, CA1838; RESEARCH lines 297 and 567-575 give the `LibraryImport` shape and the `0x80070483` rule). No `explorer.exe`/`winword`/`outlook.exe` string anywhere (INTEG-01; add a scan test in the style of `SafetyScanTests.Source_NeverChangesPermissionsOrAttributes`, lines 19-35: enumerate `src/**/*.cs` excluding `obj`/`bin` via `RepoRoot.Find()`).

---

### `src/Todo2026.App/Services/Drops/*`, `Services/Email/*`, `Services/Links/DocxWriter.cs` (no analog)

No in-repo analog. Use RESEARCH Pattern 2 (reader, `IStorage` copy), Pattern 3 (converter), Pattern 7 (docx). Repo conventions to apply: result/seam interfaces next to the implementation (`ViewModels/IContentsEditor.cs` is the only existing seam, with "Two implementations exist: the view and the test fake"); comment the why, "especially Outlook OLE interop" (architectural-decisions 1.3); `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` once in the converter's static ctor; `MsgReader`/`MimeKitLite` referenced only from the project that hosts the converter, versions only in `Directory.Packages.props` (current content: `CommunityToolkit.Mvvm`, `Microsoft.Extensions.DependencyInjection`, `LiteDB`, `YamlDotNet`, `MSTest`; central package management and `CentralPackageTransitivePinningEnabled` are on, so pin the transitive packages listed in RESEARCH lines 150-159). `DocxWriter` must be in the App project (WindowsBase); do not add the `System.IO.Packaging` NuGet package.
**Publish:** extend `scripts/publish.ps1` `$expectedFiles` (lines 11-22) with `MsgReader.dll`, `MimeKitLite.dll`, `OpenMcdf.dll`, `UtfUnknown.dll`, `RtfPipe.dll` and the license file; license copying pattern: `Todo2026.App.csproj` line 13, `<None Include="Resources\Fonts\LICENSE-*.txt" Link="%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />`.

---

### `src/Todo2026.App/Resources/Tokens/Icons.xaml` + `Icons.README.md`

**Analog:** the Phase 4 block of both files. README row format (enforced by regex in `Phase4ActionRowsTests.cs:97`): `| Icon.Pencil | pencil | v2.2.0 | 2fe3746d... |`. Add rows `Icon.Globe | globe-alt`, `Icon.Folder | folder`, `Icon.Document | document`, `Icon.DocumentText | document-text`, `Icon.Envelope | envelope` with the hashes of RESEARCH lines 748-754, and a `StreamGeometry x:Key="Icon.X"` per icon after the Phase 4 comment line in `Tokens/Icons.xaml`. `IconTests.cs` also scans the icons; run it.

---

### `scripts/smoke-phase1.ps1` (MODIFY: scenario `Links`)

**Analog:** `$Scenarios['Tags']` (lines 2022-2128) and `$Scenarios['Contents']` (2190-2299). Skeleton to copy: `param($Sandbox)`, `Enable-DpiAwareness`, `$process = Start-Todo2026 -Sandbox $Sandbox`, `Wait-MainWindow`, `Set-Foreground`, `New-ItemViaKeys -Process $process -Title '...'`, `Send-Keys`, `Wait-Focus -AutomationId`, `Wait-TagNames`/`Wait-NameInProcess`, `Save-AndCloseItemPage` (line 1623), `$passed = $true` and `finally { Stop-ScenarioProcess -Process $process -Passed $passed }`. Mouse drag helper: `Invoke-MouseDrag` (line 789), `Assert-PointReachable` (744), `Assert-Foreground` (689), `Get-BadgeBox`/`Get-BadgePoint` (1989-2011) as the model for a `Get-LinkRowPoint`. The `All` loop (2305-2316) runs every key of `$Scenarios` in its own process, so adding the key is enough. Never launch an external application from the scenario (D-16): the refused-open notice uses a missing file.

---

## Shared Patterns

### Three-part failure notice
**Source:** `ItemPageViewModel.cs:116-120`, `ItemPageViewModel.Tags.cs:163-167`, `BacklogPageViewModel.cs:262-266`; `Services/NotificationCenter.cs:19`.
```csharp
catch (Exception ex) when (ex is not OutOfMemoryException)
{
    _notifications.ShowError("The ITEM could not be saved", StoreFailure.Describe(ex) + " Your data is unchanged.");
    return false;
}
```
**Apply to:** open failures, drop rejection ("That item cannot be added as a LINK" / "Drop one file, folder, web address or email at a time." / "Your data is unchanged."), flow 5a, file-left-on-disk reports. Use `ShowError(title, detail)`; a notice never auto-dismisses.

### Dialog host use
**Source:** `Services/DialogHost.cs:15-31`, `ItemPageViewModel.Properties.cs:98-110`.
`if (_dialogs.IsOpen) return;` then `var result = await _dialogs.ShowAsync(new XxxDialogViewModel(...));`; `ShowAsync` throws if one is already open; a null result is Cancel. Never hold a store transaction across the await. Continuations run inline.

### Atomic store write
**Source:** `Core/Storage/DataStore.cs` `InTransaction(Func<T>)` used at `ItemEditService.cs:49-65`. Records are written inside it; file system work is OUTSIDE it, after the commit.

### Seams with fakes (tests never touch the shell, clipboard or network)
**Source:** `ViewModels/IContentsEditor.cs` (seam), `Support/BacklogFixture.cs:20-38` (the one wiring point; add the new fakes as properties with defaults and pass them in `NewItemPage` line 125 and `NewPage` line 119), `Support/FixedTimeProvider.cs` (`TimeProvider`), `Support/TempFolder.cs`.

### Tokens only in XAML
**Source:** `DesignTokenTests` (`Views_AndStyles_HardcodeNoStyleValues` lines 167-193, `EveryResourceReference_Resolves` 210, `NoKeyIsDefinedTwice_InResources` 196, `Colors_MatchTheSpecPaletteExactly` 40 (exactly 13 colors: do not add colors), `Spacing_IsFourOrMultipleOfEight` 97, `TypeScale_Is_20_16_14_12` 69, `Durations_AreBetween150And200Ms` 144). Existing tokens that cover the Links control without new keys: `Brush.Accent`, `Brush.Pastel.Blue`, `Brush.Separator`, `Border.Focus`, `Stroke.Focus`, `Opacity.Dragged`, `Opacity.Ghost`, `Opacity.GripRest`, `Size.InsertionLine`, `Size.AutoScrollBand`, `Size.AutoScrollMaxStep`, `Size.IconButtonSmall`, `Size.IconSmall`, `Margin.StackItem`, `Margin.StackItemSmall`, `Margin.IconGap`, `Margin.Section`, `Inset.Control`, `Radius.Card`. A 2 DIP accent border exists as `Size.InsertionLine`/`Stroke.Focus` (verify the value before reusing); a new token requires the matching test update.

### Tab stops and focus visuals
**Source:** `TabStopTests.cs` (lines 26-91) audits the live visual tree: only interactive controls are Tab stops (ui-ux-specs 1.10), `NoFocusableElement_KeepsTheDefaultFocusVisual`, `EveryTabStop_StillShowsAnIndicator`. Row containers, the list host and the grip are `Focusable="False"`; extend the tests to a page with links.

### No `KeyBinding` in XAML
**Source:** `ActionKeyBindings.CreateScoped(ActionRegistry.X, command)` used at `ContentsEditorView.xaml.cs:366` and `TagBarView.xaml.cs:87,94`; dialog-local Esc/Enter uses `ActionKeyBindings.ParseGesture(...)` (`ConfirmationDialogView.xaml.cs:42`, `LinkDialogView.xaml.cs:47-49`). `EditItem.MoveLink` Esc is consumed by the controller's `PreviewKeyDown`, not a binding.

### Page-history conventions
**Source:** `ItemPageViewModel.History.cs`: `PushStep(name, before, after)` (line 93), `Restore(snapshot)` (97-104, raises `DraftRestored`), `_pageHistory.Clear()`. Opening a LINK is never a step.

## Existing tests that constrain the new code (name them in plans)

| Test | What it pins | Consequence |
|---|---|---|
| `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` (`ArchitectureTests.cs:33-59`) | files with `ItemRepository` AND `.Delete(` = exactly `BacklogService.cs`, `ItemRepository.cs`; files with `DeletePermanently(` = exactly `BacklogPageViewModel.cs`, `BacklogService.cs`; one call in the page | `File.Delete(` contains `.Delete(`: any file mentioning `ItemRepository` must not delete files; new dialog/store code must not say `DeletePermanently(` |
| `ArchitectureTests.OnlyStoreFile_ConstructsTheDatabase`, `Repositories_ReceiveTheDatabaseByConstructor`, `ViewModels_DoNotUseAServiceLocator` | no `new LiteDatabase(`; repositories take only `LiteDatabase`; no `IServiceProvider` in `Todo2026.App.ViewModels` | new services get constructor injection only, registered in `CompositionRoot` |
| `SafetyScanTests.Source_NeverChangesPermissionsOrAttributes` (lines 19-35), `Manifest_NeverRequestsElevation` | `SetAccessControl`, `File.SetAttributes`, `FileSystemAclExtensions`, `DirectorySecurity`, `FileSecurity` forbidden in any `src` `.cs`, comments included; manifest `asInvoker` | read-only files are reported, never cleared; do not write these words in comments |
| `DesignTokenTests` (15 tests) | see Shared Patterns "Tokens only" | new XAML uses tokens; `Theme_MergesTokensBeforeStyles` (244) if a style dictionary is added |
| `ActionRegistryConformanceTests` (lines 74-84, 99-111) | every registered action has a spec row with identical shortcuts; `WindowLevel` set is exactly 9 ids | add six rows to `All` only; do NOT add to `WindowLevel` |
| `Phase4ActionRowsTests` | Phase 4 rows and icons stay as they are | model for `Phase5ActionRowsTests` |
| `IconTests`, `FocusVisualTests`, `TabStopTests`, `FontTests` | icon definitions/README, focus rings, Tab stops | extend with the 5 icons and the Links control |
| `ContentsXamlTests`, `ContentsCodecTests` (corpus), `Support/ContentsCorpus.cs` | whitelist rejects/accepts, documents XamlWriter really writes | D-15 must keep every corpus case valid |
| `ItemDraftTests`, `ItemEditServiceTests`, `ItemPageHistoryTests`, `ItemPageCloseTests`, `UndoRedoFlowTests` | draft equality, Save no-op, history snapshots, Close/Discard | Links in draft; `StagedDeletions` must not defeat the no-op; Discard deletes created files |
| `LinkDialogViewModelTests` | dialog hints (`"Enter a file path or a URL."` line 14) | updated by D-02 |
| `CompositionRootTests`, `ArchiveDeleteFlowTests`, `CreateItemFlowTests` | `ValidateOnBuild` container, real window flows | new registrations resolve; delete flow with no files behaves as before |
| `ProjectSettingsTests` | project settings (warnings as errors, analyzers) | P/Invoke analyzers CA1401/CA1707/CA1838; no new `NoWarn` |

Known flake class on a live desktop (STATE): WPF tests that depend on real focus; run on an idle desktop.

## No Analog Found

| File | Role | Data flow | Reason |
|---|---|---|---|
| `Services/Links/ShellFileAssociation.cs` (`AssocQueryString`) | service | request-response | no P/Invoke exists in `src`; use RESEARCH lines 567-575 |
| `Services/Drops/OleInterop.cs`, `OleDropReader.cs` | service | event-driven | no COM or OLE code exists; `IStorage`/`ILockBytes` declarations from RESEARCH Pattern 2 |
| `Services/Email/MsgEmailConverter.cs` | service | transform | new packages, RESEARCH Pattern 3 |
| `Services/Links/DocxWriter.cs` | service | file-I/O | no packaging code, RESEARCH Pattern 7 |
| `Support/FakeDataObject.cs` (tests) | test helper | - | probe source is outside the repo |
| `.msg` fixtures + README (provenance, SHA-256, licence) | test data | - | no fixtures folder exists; create `tests/Todo2026.Tests/Fixtures/` and add `<None Update ... CopyToOutputDirectory>` to `Todo2026.Tests.csproj` |

## Metadata

**Analog search scope:** `src/Todo2026.App` (Services, ViewModels, ViewModels/Dialogs, Views, Views/Dialogs, Views/Reorder, Resources), `src/Todo2026.Core` (Backlog, Tags, Contents, Actions, History, Storage, Startup), `tests/Todo2026.Tests` (+ Support), `scripts/`, `Directory.Packages.props`.
**Files scanned:** about 70 read or grepped (of 154 tracked under `src`, 85 under `tests`).
**Not read in full:** `CardReorderController.cs` lines 176-382 (feedback and timer code; use lines 224 and 280-310 as the reference for the auto-scroll tick), `ItemPageView.xaml.cs` after line 60 (Up/Down map: do not extend it to the Links, RESEARCH Pattern 9), `ActionRegistry.cs` lines 1-215.
**Pattern extraction date:** 2026-11-23
