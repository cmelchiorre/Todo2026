# Phase 2: Backlog Core - Pattern Map

**Mapped:** 2026-11-11
**Files analyzed:** 40 (new or modified)
**Analogs found:** 36 / 40 (all analog paths verified git-tracked via `git ls-files`)

Paths are relative to `C:/projects/Todo26`. Line numbers refer to the files as read this session.

## File Classification

| New/Modified File | Role | Data Flow | Closest Analog | Match |
|---|---|---|---|---|
| `src/Todo2026.Core/Backlog/BacklogService.cs` | service | CRUD (transactional) | `Core/Storage/DataStore.cs` + `Core/Storage/BacklogRepository.cs` | role-match |
| `src/Todo2026.Core/Backlog/BacklogSnapshot.cs` | model | transform | `Core/Storage/BacklogRepository.cs` (`BacklogOrder`) | partial |
| `src/Todo2026.Core/Backlog/DefaultOrdering.cs` | utility | transform | `BacklogRepository.GetOrderedBacklog` (LINQ ordering) | role-match |
| `src/Todo2026.Core/History/ChangeHistory.cs` (modify: `NextUndo/NextRedo`, `Applied`) | service | event-driven | itself (lines 32-82) | exact |
| `src/Todo2026.Core/History/HistoryStep.cs` (modify: `AffectedItemId`) | model | - | itself | exact |
| `src/Todo2026.Core/Domain/Item.cs` (modify: `Clone()`) | model | transform | itself | exact |
| `src/Todo2026.Core/Storage/ItemRepository.cs` (modify: `Delete`) | repository | CRUD | itself (lines 10-16) | exact |
| `src/Todo2026.Core/Actions/ActionRegistry.cs` (modify: Phase 2 rows, `WindowLevel`) | config | declarative | itself (lines 6-32) | exact |
| `src/Todo2026.App/Services/ActionKeyBindings.cs` (modify) | utility | transform | itself | exact |
| `src/Todo2026.App/Services/DialogHost.cs` | service | request-response (async) | `App/Services/NotificationCenter.cs` | role-match |
| `src/Todo2026.App/Services/PageNavigator.cs` | service | event-driven | `NotificationCenter.cs` | partial |
| `src/Todo2026.App/Services/SessionHistoryCommands.cs` | service | request-response | `App.xaml.cs:29` catch + `NotificationCenter` | partial |
| `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs` (rewrite) | view model | CRUD | itself + `DashboardViewModel.cs` | role-match |
| `src/Todo2026.App/ViewModels/BacklogCardViewModel.cs` | view model | CRUD | `NavigationEntry.cs` | role-match |
| `src/Todo2026.App/ViewModels/Dialogs/*.cs` | view model | request-response | `DashboardViewModel.cs` (`[RelayCommand]`) | role-match |
| `src/Todo2026.App/ViewModels/ItemPageViewModel.cs` | view model | request-response | `ArchivePageViewModel.cs` | role-match |
| `src/Todo2026.App/ViewModels/DashboardViewModel.cs` (modify) | view model | event-driven | itself | exact |
| `src/Todo2026.App/CompositionRoot.cs` (modify) | config | DI | itself | exact |
| `src/Todo2026.App/Views/BacklogPageView.xaml(.cs)` (rewrite) | component | CRUD | itself + `DashboardView.xaml` | role-match |
| `src/Todo2026.App/Views/BacklogCardView.xaml(.cs)` | component | CRUD | `DashboardView.xaml` banner DataTemplate (lines 62-95) | role-match |
| `src/Todo2026.App/Views/DialogOverlay.xaml(.cs)` + dialog views | component | request-response | `DashboardView.xaml` (typed `DataTemplate`s, lines 8-16) | role-match |
| `src/Todo2026.App/Views/ItemPageView.xaml` | component | request-response | `Views/ArchivePageView.xaml` | role-match |
| `src/Todo2026.App/Views/Reorder/*` (controller, adorner, `InsertionSlot`) | utility | event-driven | none | no analog |
| `src/Todo2026.App/Views/MainWindow.xaml.cs` (modify) | component | event-driven | itself (lines 9-17) | exact |
| `src/Todo2026.App/Resources/Styles/Card.xaml`, `Dialog.xaml`, `Inputs.xaml` | config | styles | `Styles/Banner.xaml`, `Styles/Page.xaml` | exact |
| `src/Todo2026.App/Resources/Styles/Buttons.xaml` (modify) | config | styles | itself (lines 26-75) | exact |
| `src/Todo2026.App/Resources/Theme.xaml`, `Tokens/Tokens.xaml`, `Tokens/Icons.xaml`, `Icons.README.md` (modify) | config | - | themselves | exact |
| `tests/.../BacklogServiceTests.cs` | test | CRUD | `TransactionTests.cs` | exact |
| `tests/.../DefaultOrderingTests.cs`, `InsertionSlotTests.cs` | test | transform | `ChangeHistoryTests.cs` | role-match |
| `tests/.../BacklogPageViewModelTests.cs` (rewrite), dialog/history/dashboard VM tests | test | CRUD | `BacklogPageViewModelTests.cs` | exact |
| `tests/.../ActionKeyBindingsTests.cs`, `ActionRegistryConformanceTests.cs`, `DashboardViewModelTests.cs`, `IconTests.cs` (modify) | test | - | themselves | exact |
| `tests/.../Support/WpfTestHost.cs` + view tests | test | event-driven | `Support/WpfResources.cs` | partial |
| `scripts/smoke-phase1.ps1` (extend scenarios) | script | UIA driving | itself | exact |

## Pattern Assignments

### `Core/Backlog/BacklogService.cs` (service, transactional CRUD)

**Analogs:** `src/Todo2026.Core/Storage/DataStore.cs`, `BacklogRepository.cs`, `ItemRepository.cs`, `History/ChangeHistory.cs`.

**Constructor style: primary constructors with repositories** (`BacklogRepository.cs:14`, `ItemRepository.cs:6`):
```csharp
public sealed class BacklogRepository(LiteDatabase database)
public sealed class ItemRepository(LiteDatabase database)
```
Use `public sealed class BacklogService(DataStore data, ItemRepository items, BacklogRepository backlog, ChangeHistory history, TimeProvider time)`. Core has no WPF/MVVM dependency (`ChangeHistory.cs:3`).

**Transaction pattern** (`DataStore.cs:10-38`): synchronous, no `await`, nested call joins the outer:
```csharp
public T InTransaction<T>(Func<T> work) ... public void InTransaction(Action work)
```
Write every mutation as `data.InTransaction(() => Apply(snapshot))`. Ordering is `SaveCurrentOrdering(IReadOnlyList<Guid>)` (`BacklogRepository.cs:25-29`); resolved ordering is `GetOrderedBacklog().Select(i => i.Id)` (`:33-57`). Test usage of the same combination: `TransactionTests.cs:79-84` (`items.Insert(added); backlog.SaveCurrentOrdering([...])` inside `InTransaction`).

**Undo/redo contract** (`ChangeHistory.cs:46-60`): the step leaves the stack only after its delegate returns, so a throwing restore leaves both stacks unchanged:
```csharp
var step = _undo.Last.Value; step.Undo(); _undo.RemoveLast(); _redo.AddLast(step);
```
Push only after the commit succeeded; `Delete` commits then `history.Clear()` (`ChangeHistory.cs:77-82`). `ItemRepository.Update` returns `bool` (`:12`): in restore code throw `InvalidOperationException` when it returns false (RESEARCH Pattern 1, Pitfall 14). `Item.Create(title, description, today)` is at `Item.cs:49` (Guid v7); title stored as entered, validated with `string.IsNullOrWhiteSpace`.

### `Core/Backlog/DefaultOrdering.cs` (utility, transform)

**Analog:** `BacklogRepository.cs:51-54` (`OrderBy(...).ThenBy(...)` over `Item`). Use RESEARCH Pattern 5 verbatim (`OrderBy` scheduled, `ThenBy` expired deadline, expired reminder, `(int)Priority`; `Priority` enum order at `Item.cs:10-16`). Status enum `ItemStatus.Open/Scheduled/Archived` at `Item.cs:3-8`. Compare the result with the current sequence and skip persist plus history step when equal (D-21).

### `Core/History/ChangeHistory.cs` and `HistoryStep.cs` (modify)

**Analog:** itself. `HistoryStep` today is `public sealed record HistoryStep(string Description, Action Undo, Action Redo);` (`HistoryStep.cs:4`): add `Guid? AffectedItemId = null` as a trailing optional parameter so existing `new HistoryStep(name, () => ..., () => ...)` calls in `ChangeHistoryTests.cs:25,42` stay valid. Add `NextUndo => _undo.Last?.Value` / `NextRedo`, and an `Applied` event raised next to `Changed?.Invoke(this, EventArgs.Empty)` (`:58,73`), after the step is moved.

### `Core/Storage/ItemRepository.cs` (modify: `Delete`)

**Analog:** itself, expression-bodied members (`:10-16`):
```csharp
private ILiteCollection<Item> Items => database.GetCollection<Item>(StoreCollections.Items);
public bool Update(Item item) => Items.Update(item);
```
Add `public bool Delete(Guid id) => Items.Delete(id);`.

### `Core/Actions/ActionRegistry.cs` (modify)

**Analog:** itself, `public static readonly ActionDefinition X = new(id, surface, label, [shortcuts], trigger)` (`:6-11`) and the `All` list (`:27-32`). `ActionDefinition` is `(string Id, string Surface, string Label, IReadOnlyList<string> Shortcuts, string Trigger)` (`ActionDefinition.cs:4`). Add rows from RESEARCH Pattern 9, ids and shortcuts exactly equal to `ui-ux-specs.md` §2 (enforced by `ActionRegistryConformanceTests`). Give each dialog its own `Surface` (`Backlog.CaptureDialog`, `Backlog.ArchiveDialog`, `EditItem`), per D-26. Add `WindowLevel` subset (Dashboard x3, Undo, Redo, `Backlog.CreateItem`, `EditItem.Close`).

### `App/Services/ActionKeyBindings.cs` (modify)

**Analog:** itself. Current loop (`:9-26`) iterates `ActionRegistry.All` and throws `"No command is registered for the action '{action.Id}'."` (`:16`); change the signature to `Create(IEnumerable<ActionDefinition> actions, IReadOnlyDictionary<string, ICommand> commands)` and pass `ActionRegistry.WindowLevel` from `MainWindow`. Keep the exception text (`MissingCommand_ThrowsNamingTheAction` asserts the action id). `ParseGesture` (`:29-49`) follows the explicit-mapping model for digits at `:45-47`; add `keyText == "Esc" ? Key.Escape` the same way:
```csharp
var key = keyText.Length == 1 && char.IsAsciiDigit(keyText[0])
    ? Enum.Parse<Key>("D" + keyText)
    : Enum.Parse<Key>(keyText, ignoreCase: true);
```

### `App/Services/DialogHost.cs` (service, async request-response)

**Analog:** `src/Todo2026.App/Services/NotificationCenter.cs` (singleton, concrete, no interface, no `IServiceProvider`):
```csharp
public sealed class NotificationCenter
{
    public ObservableCollection<Notification> Items { get; } = [];
    public void ShowError(string title, string detail) => Items.Add(new Notification(title, detail));
```
Make `DialogHost : ObservableObject` with `[ObservableProperty] public partial DialogViewModel? Current { get; private set; }` (partial-property style as in `DashboardViewModel.cs:48-49`), `IsOpen`, and `ShowAsync<T>` returning a `TaskCompletionSource<T?>` (no `RunContinuationsAsynchronously`, per RESEARCH Pattern 2). Registered in both ready and not-ready mode.

### `App/Services/SessionHistoryCommands.cs` (service)

**Analogs:** `NotificationCenter.ShowError(title, detail)` for errors; catch style from `App.xaml.cs:29` (`catch (Exception ... when not OutOfMemoryException)`; the planner should read that file for the exact line); `StoreFailure.Describe` in `Core/Storage/StoreFailure.cs`. Command construction: `new RelayCommand(execute, canExecute)` as in `DashboardViewModel.cs:31`. Raise `NotifyCanExecuteChanged()` from `history.Changed` and `DialogHost` changes.

### `App/ViewModels/DashboardViewModel.cs` (modify: `IsMenuVisible`, ITEM PAGE, gated proxy commands)

**Analog:** itself. Nav commands are built inline and not retained (`:27-33`):
```csharp
commands[current.ActionId] = new RelayCommand(() => Activate(current), () => current.IsEnabled);
current.PropertyChanged += (_, args) => OnEntryPropertyChanged(current, args);
```
Keep the `RelayCommand` references, make CanExecute `current.IsEnabled && IsMenuVisible && !dialogs.IsOpen`, and call `NotifyCanExecuteChanged()` when flags flip. `Activate` has the "already active" early return (`:54`), so closing the ITEM PAGE needs a path through `ActivateCore` (`:79-98`), which creates the page first so a throwing factory leaves state unchanged (comment at `:81`); dispose the replaced `ActivePage as IDisposable`. Constructor overloads chain (`:17-22`): keep the old two-arg constructor working for tests or update the tests. Error path: `_notifications.Dismiss`/`[RelayCommand]` at `:62-63`.

### `App/CompositionRoot.cs` (modify)

**Analog:** itself. Ready-only registrations inside `if (ready)` (`:22-27`), always-on singletons (`:29-31`), page factories as `Func<ObservableObject>?` lambdas (`:34-37`), nav entries (`:41-45`), dashboard factory (`:48`):
```csharp
if (ready)
{
    services.AddSingleton<LiteDatabase>(startup.Database!);
    services.AddSingleton<BacklogRepository>();
    services.AddTransient<BacklogPageViewModel>();
}
services.AddSingleton<NotificationCenter>();
```
Add inside `ready`: `ItemRepository`, `DataStore`, `BacklogService`, item-page factory `Func<Guid, ObservableObject>`; in both modes: `ChangeHistory` (singleton, `new ChangeHistory()`), `DialogHost`, `PageNavigator`, `TimeProvider.System`, `SessionHistoryCommands`. `ValidateOnBuild = true` (`:53-57`) means ready-only types must not be dependencies of always-on ones.

### `App/ViewModels/BacklogPageViewModel.cs` (rewrite)

**Analog:** itself (`:7-14`): primary constructor, `ObservableObject`, `IsEmpty`/`HasItems`. Replace the fixed `IReadOnlyList<Item> Items` by `ObservableCollection<BacklogCardViewModel>` and raise `OnPropertyChanged(nameof(IsEmpty))` from `CollectionChanged`. Use the reconcile helper in RESEARCH "Code Examples". `[RelayCommand]` style: `DashboardViewModel.cs:62-63`. Implement `IDisposable` to unsubscribe from `BacklogService.Changed`/`ChangeHistory.Applied`. No `IServiceProvider` members (ArchitectureTests).

### `App/ViewModels/BacklogCardViewModel.cs`

**Analog:** `NavigationEntry.cs` (`partial` `ObservableObject` with `[ObservableProperty] public partial T Name { get; set; }`, `:27-28`). Expose `Id`, `Title`, `IsScheduled`, `HasDescription`, `HasExpiredDeadline/Reminder`, `StatusIconKey` (a string key like `NavigationEntry.IconKey`, resolved by `IconKeyConverter`), and `Update(Item)`.

### `Views/BacklogPageView.xaml` (rewrite) and `BacklogCardView.xaml`

**Analog:** `BacklogPageView.xaml:1-36` and `DashboardView.xaml`. Keep the root `AutomationProperties.AutomationId="Page.Backlog"` (`:4`), the empty-state block with `Backlog.EmptyState` (`:10-22`, smoke script asserts it) and `Backlog.Items` (`:24`). Token-only styling and converter use:
```xml
<TextBlock Text="Backlog" Style="{StaticResource Style.Text.Title}" Margin="{StaticResource Margin.StackItem}" />
Visibility="{Binding IsEmpty, Converter={StaticResource Converter.BoolToVisibility}}"
```
Circular button with icon and tooltip (copy from `DashboardView.xaml:83-91`):
```xml
<Button Style="{StaticResource Style.IconButton.Circular}" ToolTip="Dismiss"
        AutomationProperties.Name="Dismiss notification" AutomationProperties.AutomationId="Banner.Dismiss"
        Command="{Binding ...}"><Path Style="{StaticResource Style.Icon}" Data="{StaticResource Icon.Close}" /></Button>
```
Binding to the page VM from inside a DataTemplate: `{Binding DataContext.X, RelativeSource={RelativeSource AncestorType=UserControl}}` (`:88`). Card is a `UserControl` selected by typed `DataTemplate` (pattern at `DashboardView.xaml:8-16`). Icon from a key: `Data="{Binding IconKey, Converter={StaticResource Converter.IconKey}}"` (`:41`). Identified controls must be Button/TextBox/TextBlock/Thumb, never Border/Grid (RESEARCH Pattern 6). The code-behind stays minimal (`BacklogPageView.xaml.cs:5-11`).

### `Views/DashboardView.xaml` (modify) and `DialogOverlay`

**Analog:** itself. Add `DataTemplate DataType="{x:Type vm:ItemPageViewModel}"` beside lines 8-16; bind the menu `ItemsControl` (`:25-29`) `Visibility` to `IsMenuVisible`; add the overlay as the last child of the root `Grid` (`:19`) spanning `Grid.ColumnSpan="2"`. Notice banner template (`:62-95`) is the visual model for a pastel panel: `Style.Banner` in `Banner.xaml:26-31`.

### `Views/MainWindow.xaml.cs` (modify)

**Analog:** itself (`:9-17`):
```csharp
foreach (var binding in ActionKeyBindings.Create(viewModel.CommandsByActionId))
    InputBindings.Add(binding);
```
Change to the window-level subset overload. Keep `DataContext = viewModel` before bindings.

### `Resources/Styles/*.xaml` (new `Card.xaml`, `Dialog.xaml`, `Inputs.xaml`; modify `Buttons.xaml`)

**Analog:** `Banner.xaml` (header and merge pattern, lines 1-8) and `Page.xaml`:
```xml
<ResourceDictionary ...>
  <ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="/Todo2026;component/Resources/Tokens/Tokens.xaml" />
  </ResourceDictionary.MergedDictionaries>
  <Style x:Key="Style.Banner" TargetType="Border">
    <Setter Property="Background" Value="{StaticResource Brush.Pastel.Peach}" />
    <Setter Property="CornerRadius" Value="{StaticResource Radius.Card}" />
    <Setter Property="Padding" Value="{StaticResource Inset.Control}" />
```
Merge `Icons.xaml` too when a style uses an icon. Register each new dictionary in `Theme.xaml` after the tokens and icons (`Theme.xaml:5-14`). `Brush.Scrim` goes in `Dialog.xaml`, not `Tokens.xaml` (13 colours pinned). `Style.ContentPanel` (`Page.xaml:9-15`) shows `Effect="{StaticResource Effect.Elevation}"` for the soft shadow. Disabled state: `Style.IconButton.Circular` (`Buttons.xaml:26-75`) has no `IsEnabled` trigger; add `<Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="{StaticResource Opacity.Muted}"/>` inside the template triggers (`:47-71`). Hover animation pattern uses template-local `SolidColorBrush` and `Duration.Fast` (`:35-40,51-60`); copy it for card hover. Tokens available: `Space.*`, `Inset.*`, `Margin.*`, `Size.*`, `Opacity.Muted`, `Duration.Fast/Normal`, `Radius.Card`. New numeric tokens (`Size.*`, `Effect.ElevationHover`, line height) go in `Tokens.xaml` (spacing 4 or multiples of 8).

### `Resources/Tokens/Icons.xaml` and `Icons.README.md` (modify)

**Analog:** `Icons.xaml:1-10`, one `StreamGeometry x:Key="Icon.X"` per icon with Heroicons v2.2.0 `d` strings joined by one space, e.g. `<StreamGeometry x:Key="Icon.Close">M6 18L18 6M6 6L18 18</StreamGeometry>`. Add `Icon.Plus`, `Undo`, `Redo`, `Sort`, `Calendar`, `Bell`, `StatusOpen`, `StatusScheduled`, `Grip` (custom, record as original work in the README). Update `IconTests.PhaseOneIcons` (`IconTests.cs:14-17`).

### `tests/.../BacklogServiceTests.cs` (test, CRUD)

**Analog:** `TransactionTests.cs` and `BacklogPageViewModelTests.cs`. Setup pattern:
```csharp
using var folder = new TempFolder();
using var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
var database = store.Database!;
new ItemRepository(database).Insert(item);
new BacklogRepository(database).SaveCurrentOrdering([item.Id]);
```
(`BacklogPageViewModelTests.cs:30-35`). Before/after comparison: `StoreHelpers.Snapshot(database, StoreCollections.X)` (`Support/StoreHelpers.cs`), rollback assertions as in `TransactionTests.cs:91-115`. History assertions use `UndoCount`/`RedoCount` (`ChangeHistoryTests.cs:28,45-48`). Pin the day with a `TimeProvider` subclass. Attributes: `[TestMethod, TestCategory("Unit")]`; WPF tests `[STATestMethod, TestCategory("Wpf")]` (`ActionKeyBindingsTests.cs:20`). Failure injection per RESEARCH: delete the ITEM behind the service's back, then Undo.

### Tests to rewrite (Wave 0)

- `ActionKeyBindingsTests.cs:11-16,20-47`: `Dashboard()` builds an entry for every `ActionRegistry.All` action and asserts 3 bindings; rebuild over the Dashboard subset and the new overload.
- `DashboardViewModelTests.cs:17-23`: `ThreeEntries()` helper is the model for a subset; `CommandsByActionId[a.Id]` over `ActionRegistry.All` must be narrowed.
- `ActionRegistryConformanceTests.cs` (`DashboardActions_AreRegistered`, `Shortcuts_AreUniqueWithinASurface` at ~`:140-149`) and `IconTests.cs` as described above.

### `scripts/smoke-phase1.ps1` (extend)

**Analog:** itself. Add scenarios to the ordered table (`$Scenarios['Name'] = { param($Sandbox) ... }`, e.g. `:109,127`); each runs in its own PowerShell process under `All` (`:380-394`). Helpers: `Start-Todo2026`, `Wait-MainWindow`, `Find-ByAutomationId` (`:57-70` region), `Stop-Todo2026` in `finally`, `Select-Element`/`Get-IsSelected` for pattern use (`:171-179`), P/Invoke via `Add-Type -TypeDefinition` as `WinCapture` does (`:181+`) for mouse injection in the Reorder scenario. Failure output convention: `FAIL <name>: ...` and exit 1 (`:404-413`).

## Shared Patterns

### Error notification (DC-09)
**Source:** `src/Todo2026.App/Services/NotificationCenter.cs:18`. **Apply to:** `SessionHistoryCommands`, `BacklogPageViewModel` commands. `notifications.ShowError(title, detail)`; no toast on success (D-17).

### Transactional write, history push after commit
**Source:** `Core/Storage/DataStore.cs:10-38`, `Core/History/ChangeHistory.cs:34-60`. **Apply to:** every `BacklogService` method.

### Page factories only in CompositionRoot; no `IServiceProvider` in view models
**Source:** `CompositionRoot.cs:33-49`. **Apply to:** item-page factory, dashboard changes, all VMs (constructor injection only).

### Registry-driven shortcuts
**Source:** `ActionRegistry.cs`, `ActionKeyBindings.cs`. **Apply to:** all new window-level shortcuts. Dialog-scoped `Enter`/`Esc` are bound on dialog elements, not on the window.

### Design tokens only
**Source:** `Tokens/Tokens.xaml`, `Styles/*.xaml`. **Apply to:** all XAML. Literal `Margin`/`Padding`/`CornerRadius`/`FontSize` fail `Views_AndStyles_HardcodeNoStyleValues` (only `0` or `{...}`); every `{StaticResource}` must resolve; every `x:Key` unique.

### AutomationIds for smoke
**Source:** `BacklogPageView.xaml:4,17,24`, `DashboardView.xaml:37,76-87`. **Apply to:** new views: `Backlog.Card`, `Card.Toggle`, `Card.ArchiveDelete`, `Card.Grip`, `Card.Title`, dialog buttons, header buttons.

## No Analog Found

| File | Role | Data Flow | Reason |
|---|---|---|---|
| `Views/Reorder/CardReorderController.cs`, `DragAdorner.cs` | utility | event-driven | No drag, adorner or pointer-capture code exists; use RESEARCH Pattern 8 |
| `Views/Reorder/InsertionSlot.cs` | utility | transform | Pure geometry; model the unit test on `ChangeHistoryTests.cs` |
| `tests/.../Support/WpfTestHost.cs` | test support | event-driven | `WpfResources.cs` loads pack resources but no shared STA Application thread exists; use RESEARCH Pattern 11 |
| Dialog focus trap / overlay views | component | request-response | No in-window dialog exists; RESEARCH Pattern 2 |

## Metadata

**Analog search scope:** `src/Todo2026.Core`, `src/Todo2026.App`, `tests/Todo2026.Tests`, `scripts`.
**Files scanned:** 70 tracked files listed; 30 read.
**Pattern extraction date:** 2026-11-11
