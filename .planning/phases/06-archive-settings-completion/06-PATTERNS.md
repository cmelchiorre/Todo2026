# Phase 6: Archive & Settings Completion - Pattern Map

**Mapped:** 2026-11-27
**Files analyzed:** 30 (new + modified, from 06-CONTEXT.md D-01..D-30 and 06-RESEARCH.md "Recommended Project Structure")
**Analogs found:** 27 / 30

All analog paths below are git-tracked (verified with `git ls-files`). `.claude/worktrees/` and `.specs_raw/` are excluded.

## File Classification

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|---|---|---|---|---|
| `src/Todo2026.Core/Archive/ArchiveService.cs` (new) | service | CRUD + history step | `src/Todo2026.Core/Backlog/BacklogService.cs` (Archive, Restore, Record) + `src/Todo2026.Core/Tags/TagService.cs` (RestoreTag, PickUnused) | exact |
| `src/Todo2026.Core/Archive/ArchiveOrdering.cs` (new) | utility (pure) | transform | `src/Todo2026.Core/Search/BacklogFilter.cs` | role-match |
| `src/Todo2026.Core/Archive/ArchiveFilter.cs` (new) | utility (pure) | transform | `src/Todo2026.Core/Search/BacklogFilter.cs` | exact |
| `src/Todo2026.Core/Archive/ArchiveSnapshot.cs` (new) | model (record) | - | `BacklogSnapshot` / `ItemChange` used in `BacklogService.cs` | exact |
| `src/Todo2026.Core/Contents/ContentsWalker.cs` (new) | utility | transform (XML walk) | `src/Todo2026.Core/Contents/ContentsXaml.cs` `ToPlainText` (143-189) | exact |
| `src/Todo2026.Core/Export/ArchiveExportItem.cs` (new) | model (DTO) | - | `Item.Clone()` usage in `BacklogService.cs` | partial |
| `src/Todo2026.Core/Export/JsonArchiveWriter.cs` (new) | utility | file-I/O | none (System.Text.Json not used yet) | no analog - RESEARCH Pattern 7 |
| `src/Todo2026.Core/Export/HtmlFragment.cs` (new) | utility | transform | `ContentsXaml.cs` walker shape | partial |
| `src/Todo2026.Core/Settings/DataPathChange.cs` (new) | service (Core, pure + FS probe) | request-response | `src/Todo2026.Core/Settings/DataPathValidator.cs` | role-match |
| `src/Todo2026.Core/Settings/SettingsFile.cs` (modify: `Replace`) | utility | file-I/O | same file, `CreateNew` (102-140) | exact |
| `src/Todo2026.Core/Storage/StoreFile.cs` (modify: read-only verify open) | utility | file-I/O | same file (only file allowed `new LiteDatabase(`) | exact |
| `src/Todo2026.Core/History/HistoryStep.cs` (modify `RemovedEntity` to names list) | model | - | same file line 18 | exact |
| `src/Todo2026.App/Services/SessionHistoryCommands.cs` (modify message for multiple names) | service | event-driven | same file `ConfirmationMessage` | exact |
| `src/Todo2026.App/ViewModels/ArchivePageViewModel.cs` (fill) + `ArchivePageViewModel.Filter.cs` (new) | viewmodel | request-response | `BacklogPageViewModel.cs` + `BacklogPageViewModel.Filter.cs` | exact |
| `src/Todo2026.App/ViewModels/ArchiveCardViewModel.cs` (new) | viewmodel | - | `src/Todo2026.App/ViewModels/BacklogCardViewModel.cs` | exact |
| `src/Todo2026.App/Views/ArchivePageView.xaml(.cs)` (fill) | view | - | `src/Todo2026.App/Views/BacklogPageView.xaml` | exact (but see virtualization) |
| `src/Todo2026.App/Views/ArchiveCardView.xaml(.cs)` (new) | view | - | `src/Todo2026.App/Views/BacklogCardView.xaml` | exact |
| `src/Todo2026.App/ViewModels/Dialogs/ExportDialogViewModel.cs` + `Views/Dialogs/ExportDialogView.xaml` (new) | dialog viewmodel/view | request-response | `ReminderEditorDialogViewModel.cs` (dates) + `ConfirmationDialogViewModel.cs` | role-match |
| `src/Todo2026.App/ViewModels/Dialogs/BusyDialogViewModel.cs` + view (new) | dialog | event-driven | `ConfirmationDialogViewModel.cs` / `DialogViewModel.cs` | role-match |
| Export-delete confirmation (reuse/generalize) | dialog | request-response | `Dialogs/DeleteItemFilesDialogViewModel.cs`, `ConfirmationDialogViewModel.cs` (`FocusCancelFirst`) | exact |
| `src/Todo2026.App/Services/Export/DocxArchiveWriter.cs` (new) | service | file-I/O | `src/Todo2026.App/Services/Links/DocxWriter.cs` (header comment, static class) | partial - use RESEARCH Code Examples for SDK |
| `src/Todo2026.App/Services/Export/ArchiveExporter.cs` (new) | service | file-I/O (temp+move, background) | `SettingsFile.CreateNew` temp+move | role-match |
| `src/Todo2026.App/Services/FileDialogs.cs` (new) + test fake | service seam | request-response | `ITargetLauncher` + `tests/Todo2026.Tests/Support/FakeShell.cs` | exact (seam pattern) |
| `src/Todo2026.App/Services/DataPathMover.cs` (new) | service | file-I/O batch | none | no analog - RESEARCH Pattern 9, Pitfalls 1/2/19/22 |
| `src/Todo2026.App/AppReloader.cs` / `App.xaml.cs` (modify) | composition | event-driven | `App.xaml.cs` `OnStartup`/`ShowMain`/`OnExit` | exact |
| `src/Todo2026.App/CompositionRoot.cs` (modify: archive page, item page mode, initial page seam) | config | - | same file lines 80-120 | exact |
| `src/Todo2026.App/Services/PageNavigator.cs` (modify: mode) | service | event-driven | same file | exact |
| `src/Todo2026.App/Services/NotificationCenter.cs` (modify: info kind) | service | pub-sub | same file | exact |
| `src/Todo2026.App/ViewModels/ItemPageViewModel*.cs` + views (Viewing mode) | viewmodel | - | `ItemPageViewModel.Links.cs:214` `CanModifyLinks` | exact |
| `src/Todo2026.App/ViewModels/SettingsPageViewModel.cs` + `Views/SettingsPageView.xaml` (Data Path field, browse, Change) | viewmodel | request-response | same file (empty-state pattern, TAG flows) | exact |
| `tests/Todo2026.Tests/ArchitectureTests.cs` (modify deleter lists) | test | - | same file lines 13-15 | exact |
| Action Registry conformance test (new) | test | file-I/O (parse specs) | `tests/Todo2026.Tests/Support/RepoRoot.cs`, `XamlScan.cs` | role-match |

## Pattern Assignments

### `src/Todo2026.Core/Archive/ArchiveService.cs` (service, CRUD + history)

**Analog:** `src/Todo2026.Core/Backlog/BacklogService.cs`

Primary constructor DI, `Today()` from `TimeProvider` (line 12-19):
```csharp
public sealed class BacklogService( ... )
public DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
```

Mutation in one transaction, snapshot before/after, push only after commit (lines 76-99, `Archive` — Reopen is its mirror):
```csharp
var (before, after, title) = data.InTransaction(() =>
{
    var current = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");
    if (current.Status == ItemStatus.Archived) { throw new InvalidOperationException("The ITEM is already archived."); }
    Guid[] ordering = [.. backlog.GetOrderedBacklog().Select(existing => existing.Id)];
    var target = current.Clone();
    target.Status = ItemStatus.Archived;
    target.ArchivedDate = Today();
    var beforeState = new BacklogSnapshot([new ItemChange(id, current.Clone())], ordering);
    var afterState = new BacklogSnapshot([new ItemChange(id, target.Clone())], [.. ordering.Where(existing => existing != id)]);
    Restore(afterState, beforeState);
    return (beforeState, afterState, target.Title);
});
// Pushed only after the commit succeeded: a failed Archive leaves the history untouched.
Record("Archive " + StepNames.Quote(title), before, after, id);
```
Reopen: `Status = Open`, `ArchivedDate = null`, `LastModifiedDate = Today()`, ordering `[id, ..ordering]`, step `"Reopen " + StepNames.Quote(title)`.

Restore (lines 250-276) with `RequireMatch` throwing "no longer matches the session history"; Record (lines 286-291):
```csharp
history.Push(new HistoryStep(description, () => Restore(before, after), () => Restore(after, before), itemId)
{
    OriginPage = SessionPage.Backlog,   // -> SessionPage.Archive
    UndoRemoves = undoRemoves,           // -> the re-created TAGs
});
```

TAG re-creation / undo removal: copy `TagService.RestoreTag` (`src/Todo2026.Core/Tags/TagService.cs` 254-288): insert refuses if a TAG with the id or name exists again; removal only when stored name+color match via `RequireMatch`. Color: line 116 `Tag.Create(name, TagColors.PickUnused(tags.GetAll().Select(tag => tag.Color), _random))` — accumulate used colors across several re-created TAGs.

`DeleteExported(ids)`: copy `BacklogService.DeletePermanently` (line 135ff, inside `data.InTransaction`), then update `tests/Todo2026.Tests/ArchitectureTests.cs` lines 14-15 (`ExpectedRepositoryDeleters`, `ExpectedServiceDeleters`) in the same task (RESEARCH Pitfall 3).

---

### `src/Todo2026.Core/Archive/ArchiveFilter.cs` and `ArchiveOrdering.cs` (pure transform)

**Analog:** `src/Todo2026.Core/Search/BacklogFilter.cs` (whole file, 44 lines)
```csharp
public static class BacklogFilter
{
    public static IReadOnlyList<Guid> Apply(IReadOnlyList<SearchableItem> ordered, FilterQuery query)
    {
        ArgumentNullException.ThrowIfNull(ordered);
        ArgumentNullException.ThrowIfNull(query);
        var wanted = query.Tags.Select(Tag.KeyOf).ToList();
        IEnumerable<SearchableItem> candidates = wanted.Count == 0 ? ordered : ordered.Where(item => Carries(item, wanted));
        var queryTokens = query.HasFreeText ? FuzzyScorer.Tokenize(query.FreeText) : [];
        ...
        .Select(item => (item.Id, Score: FuzzyScorer.Item(queryTokens, item)))
        .Where(scored => scored.Score > 0)
        .OrderByDescending(scored => scored.Score)
    }
    private static bool Carries(SearchableItem item, List<string> wantedKeys) { ... }
}
```
Extract `Carries` + tokenize into a shared internal helper (D-07, no duplicated rule); ArchiveFilter returns `(Guid Id, double Score)`. Note line 15 comment: ARCHIVED ITEMs may carry names with no TAG, so suggestions = TAGs ∪ carried names. Tests: copy `tests/Todo2026.Tests/BacklogFilterTests.cs`.

---

### `src/Todo2026.Core/Contents/ContentsWalker.cs` (XML walk) and `HtmlFragment.cs`

**Analog:** `src/Todo2026.Core/Contents/ContentsXaml.cs` lines 143-189 (`ToPlainText`)
```csharp
var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true };
try
{
    using var reader = XmlReader.Create(new StringReader(xaml), settings);
    while (reader.Read())
    {
        switch (reader.NodeType)
        {
            case XmlNodeType.Element ...: // reader.LocalName == "Hyperlink" / "Paragraph" / "LineBreak" / "ListItem"
            case XmlNodeType.EndElement ...:
            case XmlNodeType.Text or XmlNodeType.SignificantWhitespace or XmlNodeType.Whitespace ...:
        }
    }
}
catch (XmlException) { return ""; }
```
Call `ContentsXaml.TryValidate(xaml, out reason)` (line 254) first. Do NOT change `ToPlainText` (Pitfall 25); the walker includes link captions. Tests use `tests/Todo2026.Tests/Support/ContentsCorpus.cs`; analog test `ContentsXamlTests.cs`.

---

### `src/Todo2026.Core/Settings/SettingsFile.cs` (add `Replace`) and `ArchiveExporter.cs` temp+move

**Analog:** `SettingsFile.CreateNew` lines 102-140
```csharp
var tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
try
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    ... File.WriteAllText(tempPath, yaml, Utf8NoBom);
    File.Move(tempPath, path, overwrite: false);   // Replace: overwrite: true
}
catch (IOException ex) { TryDelete(tempPath); ... return new SettingsWriteResult(...); }
```
Same shape for the export target (`<folder>\<name>.<guid>.tmp` then `File.Move(tmp, target, overwrite: true)`, delete temp on any failure). Tests: `SettingsFileTests.cs`, `Support/TempFolder.cs`, `Support/DirectorySnapshot.cs`.

---

### `src/Todo2026.Core/Settings/DataPathChange.cs` (2a/2b/2c/3a)

**Analog:** `src/Todo2026.Core/Settings/DataPathValidator.cs` — static `TryValidate(string? stored, out string problem)` returning plain-language lowercase causes ("the Data Path is blank"). Reuse it as step 2a, then `Path.GetFullPath`, folder creation (remember if created, Pitfall 20), probe. Store/file names from `StoreFile` (`Todo2026.db`); resolver rules from `DataPathResolver.cs` (tests `DataPathResolverTests.cs`).

---

### `src/Todo2026.App/ViewModels/ArchiveCardViewModel.cs`

**Analog:** `src/Todo2026.App/ViewModels/BacklogCardViewModel.cs`
```csharp
public sealed partial class BacklogCardViewModel : ObservableObject
{
    private readonly BacklogPageViewModel _owner;
    public BacklogCardViewModel(Item item, BacklogPageViewModel owner, IReadOnlyDictionary<string, string> tagColors)
    { _owner = owner; Id = item.Id; Update(item, tagColors); }
    public Guid Id { get; }
    [ObservableProperty] public partial string Title { get; private set; } = "";
    ...
    // A name with no TAG gets no color and shows neutral (P4-08).
    var badges = item.Tags.Select(name => new TagBadgeViewModel(name, tagColors.GetValueOrDefault(Tag.KeyOf(name)))).ToList();
    DeadlineText = item.Deadline is { } deadline ? "Deadline " + DateText.Format(deadline) : "";
    [RelayCommand] private void Open() => _owner.OpenItem(Id);
}
```
Keep: Id, Title, Description/HasDescription/DescriptionToolTip, Badges/HasTags, `"Archived " + DateText.Format(archived)`, `Open` and `Reopen` relay commands delegating to the owner. Drop: IsScheduled, grip, expiry, ToggleStatus, ArchiveOrDelete. Neutral TAG color = null color -> `Converter.TagBackground` gives `Brush.Pastel.Lavender` (`Resources/Styles/TagBadge.xaml`), no new token (D-04). Tests: copy `BacklogCardViewModelTests.cs`, `TagBadgeRenderingTests.cs`.

### `src/Todo2026.App/Views/ArchiveCardView.xaml`, `ArchivePageView.xaml`

**Analog:** `src/Todo2026.App/Views/BacklogCardView.xaml` (192 lines: card style, badge template, circular icon buttons) and `BacklogPageView.xaml` (header + Undo/Redo, filter field, suggestion popup). Current `ArchivePageView.xaml` (20 lines) is the stub to extend. **Deviation:** BacklogPageView wraps `ItemsControl x:Name="CardList"` in an outer `ScrollViewer` (lines 126-141), which disables virtualization; the ARCHIVE list must use an `ItemsControl`/`ListBox` with its own templated `ScrollViewer` + `VirtualizingStackPanel` `VirtualizationMode="Recycling"`, `ScrollViewer.CanContentScroll="True"` (Pitfall 6). Card is focusable with Enter -> Open (D-08); update `TabStopTests.IsInteractiveControl`.

### `src/Todo2026.App/ViewModels/ArchivePageViewModel.cs` + `.Filter.cs`

**Current stub:**
```csharp
public sealed class ArchivePageViewModel(SessionHistoryCommands history) : ObservableObject
{
    public SessionHistoryCommands History { get; } = history;
}
```
**Analog:** `BacklogPageViewModel.Filter.cs` (lines 1-60+): `_appliedFilter` (`FilterQuery?`), `[ObservableProperty] FilterText`, `HasFilterText`, `IsFiltered`, `HasNoMatches => TotalCount > 0 && IsFiltered && Items.Count == 0`, `[RelayCommand] ApplyFilter()` calling `Suggestions.Dismiss(); FilterQuery.Parse(FilterText)`, `TagSuggestionsViewModel Suggestions`, `CaretRequested` event, `_tagNames` read once per refresh. Make the class `partial`; keep the page transient (reset on re-entry). Refresh after `History.Applied` and failure via `NotificationCenter.ShowRefreshFailed`. Tests: `BacklogFilterViewModelTests.cs`, `BacklogPageViewModelTests.cs`, `BacklogPageViewTests.cs`.

---

### Dialogs (Reopen confirm, Move confirm, Export, Busy, export-delete)

**Analog:** `src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs`
```csharp
public sealed partial class ConfirmationDialogViewModel(string heading, string message, string confirmLabel) : DialogViewModel<bool>
{
    public bool FocusCancelFirst { get; init; }   // export-delete without files (D-21)
    [RelayCommand] private void Confirm() => Complete(true);
}
```
Reopen ("Reopen ITEM?", "Reopen") and Move ("Move data?", "Move") use it directly. Export-delete with files: generalize `DeleteItemFilesDialogViewModel` (enum `DeleteItemFilesChoice { Cancel, ItemOnly, ItemAndFiles }`, Cancel first = default safe value; ctor `(string itemTitle, IReadOnlyList<ManagedLinkFile> files)`) for n ITEMs. `DialogViewModel<T>.Complete` is one-shot (`DialogViewModel.cs:28-39`): Cancel from the delete confirmation shows a NEW `ExportDialogViewModel` seeded with prior inputs. Export dialog dates: reuse `DateSelectorView` as in `ReminderEditorDialogViewModel` / `Views/Dialogs`. Tests: `ArchiveDeleteDialogViewModelTests.cs`, `ArchiveDeleteFlowTests.cs`.

---

### `src/Todo2026.App/Services/NotificationCenter.cs` (info kind, D-23)

```csharp
public sealed class Notification(string title, string detail) { ... }
public void ShowError(string title, string detail) => Items.Add(new Notification(title, detail));
public void ShowRefreshFailed(Exception failure) => ShowError("The list could not be refreshed", StoreFailure.Describe(failure) + " Reopen the page to reload it.");
```
Add a `NotificationKind { Error, Info }` property (default Error keeps existing callers) and `ShowInfo`; view template switches style on kind. Tests: `NotificationCenterTests.cs`.

### `src/Todo2026.App/Services/PageNavigator.cs` (mode)

```csharp
public event EventHandler<Guid>? ItemOpenRequested;
public void OpenItem(Guid itemId) => ItemOpenRequested?.Invoke(this, itemId);
```
Change to carry `ItemPageMode` (e.g. `OpenItem(Guid id, ItemPageMode mode = Editable)`, event args record); factory in `CompositionRoot.cs` line 87 `Func<Guid, ObservableObject>? itemPage` becomes `Func<Guid, ItemPageMode, ObservableObject>?` and sets `IsReadOnly = mode == Viewing` on `new ItemPageViewModel(...)` (lines 88-98).

### `ItemPageViewModel*.cs` Viewing mode

**Analog:** `ItemPageViewModel.Links.cs:214` `private bool CanModifyLinks() => !IsReadOnly && !_dialogs.IsOpen;` and `[RelayCommand(CanExecute = nameof(CanModifyLinks))]` (line 22, `NewDocument.cs:33`), `Drop.cs:49,58`. `IsReadOnly { get; init; }` at `ItemPageViewModel.cs:71`. Apply the same CanExecute gate to every modifying command in `.Properties.cs`, `.Tags.cs`, `.Contents.cs`, `.History.cs`; `.Close.cs` skips the unsaved check when read-only (Pitfall 9).

### `App.xaml.cs` reloader (D-28)

**Analog:** `App.xaml.cs` lines 121-166
```csharp
_startup = new StartupCoordinator(SettingsLocator.FromEnvironment(), AppContext.BaseDirectory).Run();
...
_services?.Dispose(); _services = null;
_startup.Database?.Dispose();
_startup = StartupCoordinator.DegradeToUnavailable(_startup, StoreFailure.Damaged);
ShowMain(_startup);
...
private void ShowMain(StartupResult startup)
{
    _services = CompositionRoot.Build(startup);
    var window = _services.GetRequiredService<MainWindow>();
    window.Show();
    var notifications = _services.GetRequiredService<NotificationCenter>();
    foreach (var notice in startup.Notices) notifications.ShowError(notice.Title, notice.Detail);
}
```
Reload = same dispose order + Run + Build with an initial-page argument (seam for `CompositionRoot.cs:101` `var initial = ready ? ... DashboardShowBacklog.Id : ... DashboardShowSetting.Id;`) + rebind the existing window (seam for line 112 `services.AddSingleton(provider => new MainWindow(...))`; keep `tests/Todo2026.Tests/Support/MainWindowHost.cs` working). Post notices on the NEW `NotificationCenter` (Pitfall 23). Tests: `CompositionRootTests.cs`, `StartupCoordinatorTests.cs`.

### `FileDialogs.cs` seam + fake

**Analog:** `tests/Todo2026.Tests/Support/FakeShell.cs` — `internal sealed class FakeTargetLauncher : ITargetLauncher` records calls, never launches; `ThrowOnStart` failure injection. Mirror with `IFileDialogs { string? SaveAs(...); string? PickFolder(...); }` and a `FakeFileDialogs` returning scripted paths / null for cancel.

### `DocxArchiveWriter.cs`

**Analog (structure only):** `src/Todo2026.App/Services/Links/DocxWriter.cs` — static class in `Todo2026.App.Services.*`, long header comment explaining the format choice. Body from RESEARCH "Code Examples" (Open XML SDK, schema-ordered run properties, `AddHyperlinkRelationship`). Must live in App (Core may reference only LiteDB/YamlDotNet, Pitfall 4). Test analog: `tests/Todo2026.Tests/DocxWriterTests.cs` + `OpenXmlValidator`. Package pin in `Directory.Packages.props` + `ProjectSettingsTests.PackageVersions_ArePinnedExactly` + `THIRD-PARTY-LICENSES.txt`.

## Shared Patterns

### Transactions + history
**Source:** `BacklogService.cs` 76-99, 250-291; `TagService.cs` 254-288. **Apply to:** ArchiveService (Reopen, DeleteExported). Synchronous `data.InTransaction`, materialized queries, `Clone()` snapshots, `RequireMatch`, push after commit.

### Error notices (three-part)
**Source:** `NotificationCenter.ShowError(title, detail)`, `StoreFailure.Describe(ex)`. **Apply to:** Reopen failure, export failure ("The archive could not be exported", cause, "Your data is unchanged."), Data Path errors ("The Data Path was not changed"), move failures.

### Atomic file writes
**Source:** `SettingsFile.CreateNew` 102-140. **Apply to:** `SettingsFile.Replace`, `ArchiveExporter`.

### Dialogs
**Source:** `DialogViewModel<T>` one-shot `Complete`, `ConfirmationDialogViewModel` (`FocusCancelFirst`), `DeleteItemFilesDialogViewModel` (Cancel = default enum). **Apply to:** all Phase 6 dialogs; one dialog at a time (Pitfall 13).

### TAG badges / neutral color
**Source:** `TagBadgeViewModel(name, color?)`, `Resources/Styles/TagBadge.xaml` converters. **Apply to:** ARCHIVE card and read-only ITEM PAGE (ARCH-08), no new token.

### Test fixtures
`tests/Todo2026.Tests/Support/`: `BacklogFixture.cs`, `StoreHelpers.cs`, `TempFolder.cs`, `DirectorySnapshot.cs`, `FixedTimeProvider.cs`, `ContentsCorpus.cs`, `WpfTestHost.cs`, `MainWindowHost.cs`, `RepoRoot.cs`, `XamlScan.cs`.

## No Analog Found

| File | Role | Data Flow | Reason |
|---|---|---|---|
| `src/Todo2026.Core/Export/JsonArchiveWriter.cs` | utility | file-I/O | No System.Text.Json usage yet; use RESEARCH Pattern 7 / "JSON options" |
| `src/Todo2026.App/Services/DataPathMover.cs` | service | batch file-I/O | No copy/verify/rollback code exists; use RESEARCH Pattern 9 + Pitfalls 1, 2, 18, 19, 22 |
| Action Registry conformance test (spec Markdown parser) | test | file-I/O | No spec-parsing test exists; use `Support/RepoRoot.cs` for paths |

## Metadata

**Analog search scope:** `src/Todo2026.Core`, `src/Todo2026.App`, `tests/Todo2026.Tests` (git-tracked only)
**Files scanned:** ~80 listed, 14 read
**Pattern extraction date:** 2026-11-27
