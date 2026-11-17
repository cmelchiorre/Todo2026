# Phase 3: ITEM Page Core - Pattern Map

**Mapped:** 2026-11-15
**Files analyzed:** 27 (new or modified)
**Analogs found:** 25 / 27 (all analog paths verified as git-tracked source: they come from `git ls-files src tests`)

## File Classification

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|-------------------|------|-----------|----------------|---------------|
| `src/Todo2026.Core/Backlog/ItemDraft.cs` | model (immutable record) | transform | `src/Todo2026.App/ViewModels/Dialogs/CaptureItemDialogViewModel.cs` (`CaptureItemResult` record) + `Core/Domain/Item.cs` | role-match |
| `src/Todo2026.Core/Backlog/ReminderRules.cs` | utility (pure) | transform | `src/Todo2026.Core/Backlog/Expiry.cs` | exact (shape) |
| `src/Todo2026.Core/Backlog/ItemEditService.cs` | service | CRUD, one transaction | `src/Todo2026.Core/Backlog/BacklogService.cs` (`ToggleStatus`, `DeletePermanently`) | exact |
| `src/Todo2026.Core/Actions/ActionRegistry.cs` (modify) | config | n/a | same file, `EditItemClose` and `BacklogArchiveOrDeleteCancel` rows | exact |
| `src/Todo2026.App/ViewModels/ItemPageViewModel.cs` (rewrite) | view model | event-driven, request-response | `BacklogPageViewModel.cs` (dialog + try/catch + notice) and `SessionHistoryCommands.cs` | role-match |
| `src/Todo2026.App/ViewModels/Dialogs/UnsavedChangesDialogViewModel.cs` | view model (dialog) | request-response | `Dialogs/ArchiveDeleteDialogViewModel.cs` | exact |
| `src/Todo2026.App/ViewModels/Dialogs/ReminderEditorDialogViewModel.cs` | view model (dialog) | request-response | `Dialogs/CaptureItemDialogViewModel.cs` | exact |
| `src/Todo2026.App/Views/Dialogs/UnsavedChangesDialogView.xaml(.cs)` | component (dialog) | request-response | `Views/Dialogs/ArchiveDeleteDialogView.xaml(.cs)` | exact |
| `src/Todo2026.App/Views/Dialogs/ReminderEditorDialogView.xaml(.cs)` | component (dialog) | request-response | `Views/Dialogs/CaptureItemDialogView.xaml` + `ConfirmationDialogView.xaml.cs` (Esc/Enter local bindings) | role-match |
| `src/Todo2026.App/Views/DialogOverlay.xaml` (modify) | component | n/a | same file, 3 `DataTemplate` entries | exact |
| `src/Todo2026.App/Views/ItemPageView.xaml(.cs)` (rewrite) | component (page) | event-driven | `Views/BacklogPageView.xaml` (header with `HistoryButtonsView`) + existing `ItemPageView.xaml` | role-match |
| `src/Todo2026.App/Services/DateText.cs` | utility | transform | `BacklogCardViewModel.Format` (line 86) | exact |
| `src/Todo2026.App/ViewModels/DashboardViewModel.cs` (modify) | view model | request-response | same file, `AddProxy` use at lines 77-91 | exact |
| `src/Todo2026.App/CompositionRoot.cs` (modify) | config | n/a | same file, item page factory lines 61-66 | exact |
| `src/Todo2026.App/Views/MainWindow.xaml.cs` (modify, D-08 `Closing`) | component | event-driven | same file (ctor only) | partial |
| `Resources/Styles/Inputs.xaml` (+`Style.Input.Title`) | config (style) | n/a | same file `Style.Input.Text` | exact |
| `Resources/Styles/Buttons.xaml` (+small circular) | config (style) | n/a | `Style.IconButton.Circular` | exact |
| `Resources/Styles/Calendar.xaml`, `Popup.xaml` (new) | config (style) | n/a | `Buttons.xaml` template + trigger style | partial |
| `Resources/Tokens/Tokens.xaml`, `Icons.xaml`, `Icons.README.md` (modify) | config | n/a | same files | exact |
| `tests/.../ReminderRulesTests.cs` | test | transform | `ExpiryTests.cs` | exact |
| `tests/.../ItemEditServiceTests.cs` | test | CRUD | `BacklogServiceTests.cs` (lines 95-195 failure injection) | exact |
| `tests/.../ItemDraftTests.cs` | test | transform | `ExpiryTests.cs` | role-match |
| `tests/.../ItemPageViewModelTests.cs` (rewrite) | test | event-driven | current file + `SessionHistoryCommandsTests.cs` | role-match |
| `tests/.../ReminderEditorDialogViewModelTests.cs`, `UnsavedChangesDialogViewModelTests.cs` | test | request-response | `ArchiveDeleteDialogViewModelTests.cs`, `CaptureItemDialogViewModelTests.cs` | exact |
| `tests/.../ItemPageViewTests.cs`, `ItemPageFlowTests.cs` | test (Wpf) | event-driven | `BacklogPageViewTests.cs`, `ArchiveDeleteFlowTests.cs`, `KeyboardFlowTests.cs` | role-match |
| `tests/Support/BacklogFixture.cs`, `WpfTestHost.cs` (modify) | test support | n/a | same files | exact |
| `scripts/smoke-phase1.ps1` (+`ItemEdit`) | test script | n/a | existing scenarios in same file (not read; planner reads the file) | partial |
| Popup/Calendar interaction in `ItemPageView.xaml.cs` | component | event-driven | none | no analog |
| Native-undo router (view event + focus tracking) | component | event-driven | none | no analog |

## Pattern Assignments

### `src/Todo2026.Core/Backlog/ItemEditService.cs` (service, CRUD in one transaction)

**Analog:** `src/Todo2026.Core/Backlog/BacklogService.cs`

**Class shape and clock** (lines 11-20):
```csharp
public sealed class BacklogService(
    DataStore data,
    ItemRepository items,
    BacklogRepository backlog,
    ChangeHistory history,
    TimeProvider time)
{
    public DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);
```
New: `ItemEditService(DataStore data, ItemRepository items, ChangeHistory sessionHistory, TimeProvider time)`; no `BacklogRepository` (never touches ordering).

**Validation** (lines 26-29):
```csharp
if (string.IsNullOrWhiteSpace(title))
{
    throw new ArgumentException("The Title must contain at least one visible character.", nameof(title));
}
```

**Transaction + missing record** (lines 51-53, 81):
```csharp
var (before, after, updated) = data.InTransaction(() =>
{
    var current = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");
```

**Update must succeed or throw (rollback)** (lines 113-116):
```csharp
if (!items.Delete(id)) { throw new InvalidOperationException("The ITEM no longer exists."); }
```
Copy the shape with `items.Update(current)` (NOT `.Delete(` anywhere in the new file, `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath`, including comments).

**History cleared only after commit** (lines 118-121):
```csharp
    backlog.SaveCurrentOrdering(remaining);   // (do NOT copy: Save never writes the ordering)
});

history.Clear();
```
Also: `Clone()` on `Item` exists (used at line 60); `LastModifiedDate = Today()` unlike `ToggleStatus`/`Archive` which leave it alone.

---

### `src/Todo2026.Core/Backlog/ReminderRules.cs` (utility, pure transform)

**Analog:** `src/Todo2026.Core/Backlog/Expiry.cs` (whole file, 8 lines): `public static class`, header comment citing the entity-model rule, callers pass `today`, no clock access.
```csharp
public static class Expiry
{
    public static bool IsExpired(DateOnly? date, DateOnly today) => date is { } due && due <= today;
}
```
Use `Expiry.IsExpired` for the draft Reminder expiry. Bodies for `NextOccurrenceAfter` and `TryParseInterval` are in 03-RESEARCH.md "Code Examples" (spike-verified table); there is no codebase analog for the arithmetic.

---

### `src/Todo2026.Core/Backlog/ItemDraft.cs` (model, immutable record)

**Analog:** `CaptureItemResult` in `CaptureItemDialogViewModel.cs` line 7: `public sealed record CaptureItemResult(string Title, string Description);` and `Item.Clone()` usage in `BacklogService`. Record bodies (`ItemDraft`, `ReminderDraft`, `From`, `ApplyTo`) are given in 03-RESEARCH.md "Draft and Save shape". Domain types: `Item.cs` (`Priority`, `Deadline`, `Reminder`), `Reminder.cs` (`Date`, `IntervalDays`).

---

### `src/Todo2026.Core/Actions/ActionRegistry.cs` (config, modify)

**Analog:** same file. Row shape (lines 50-55) and a dialog-scoped row with its own surface (lines 108-113):
```csharp
public static readonly ActionDefinition EditItemClose = new(
    "EditItem.Close",
    "EditItem",
    "Close",
    ["Esc"],
    "Circular \"×\" as the first control of the ITEM PAGE top bar");

public static readonly ActionDefinition BacklogArchiveOrDeleteCancel = new(
    "Backlog.ArchiveOrDelete:Cancel",
    "Backlog.ArchiveDialog",      // own Surface so two Esc rows never collide (Surface|shortcut uniqueness)
    "Cancel",
    ["Esc"],
    "Button \"Cancel\" in the dialog; also Esc, or dismissal.");
```
Lists to extend: `WindowLevel` (lines 140-149: add `EditItemSave`, `EditItemEditTitle`) and `All` (lines 151-170: add every new row). Ids, shortcuts, labels must equal `.specs/ui-ux-specs.md` section 2.4 rows (enforced by `ActionRegistryConformanceTests`; also update its `ExpectedWindowLevelIds`, lines 30-39). Use surface `EditItem.CloseDialog` for the three `EditItem.Close:*` rows, as in research Pattern 5.

---

### `src/Todo2026.App/ViewModels/Dialogs/UnsavedChangesDialogViewModel.cs` (dialog VM)

**Analog:** `Dialogs/ArchiveDeleteDialogViewModel.cs` (whole file). Copy exactly:
```csharp
public enum ArchiveDeleteChoice { Cancel, Archive, Delete }   // Cancel first: default(T) = safe value

public sealed partial class ArchiveDeleteDialogViewModel(string itemTitle) : DialogViewModel<ArchiveDeleteChoice>
{
    [RelayCommand]
    private void Archive() => Complete(ArchiveDeleteChoice.Archive);
}
```
Add `SaveCommand` with `CanExecute = titleValid` using the `[RelayCommand(CanExecute = nameof(...))]` form from `CaptureItemDialogViewModel.cs` lines 20-24. `DialogViewModel<T>` base (`DialogViewModel.cs` lines 13-40): `CancelCommand` completes with `default`, first `Complete` wins.

### `src/Todo2026.App/ViewModels/Dialogs/ReminderEditorDialogViewModel.cs`

**Analog:** `Dialogs/CaptureItemDialogViewModel.cs`
```csharp
[ObservableProperty]
[NotifyCanExecuteChangedFor(nameof(CreateCommand))]
public partial string Title { get; set; } = "";

private bool CanCreate() => !string.IsNullOrWhiteSpace(Title);

[RelayCommand(CanExecute = nameof(CanCreate))]
private void Create() => Complete(new CaptureItemResult(SingleLine(Title), SingleLine(Description)));

private static string SingleLine(string text) => LineBreaks().Replace(text, " ");   // D-09 reuse
[GeneratedRegex("[\r\n]+")]
private static partial Regex LineBreaks();
```
Copy: `partial` property syntax (C# 14 `public partial string X { get; set; }`), `NotifyCanExecuteChangedFor`, result record, `CanExecute` gate. Add `[NotifyCanExecuteChangedFor]` on `SelectedDate` and `IntervalText`. The `SingleLine` helper is private here; D-09 needs it on the page: extract to one shared helper rather than duplicating.

---

### `src/Todo2026.App/Views/Dialogs/UnsavedChangesDialogView.xaml(.cs)` and `ReminderEditorDialogView.xaml(.cs)`

**Analog (XAML):** `Views/Dialogs/ArchiveDeleteDialogView.xaml` lines 4-37: heading `Style.Text.Subtitle`, message `Style.Text.Secondary`, button row right-aligned, order Cancel (`Style.Button.Secondary`), middle (`Style.Button.Neutral`, `Margin.IconGap`), Save (`Style.Button.Primary`, `x:Name` for initial focus, `Margin.IconGap`). AutomationIds like `ArchiveDialog.Cancel`; use `UnsavedDialog.*`, `ReminderDialog.*`.
```xml
<Button x:Name="ArchiveButton" AutomationProperties.AutomationId="ArchiveDialog.Archive"
        Content="Archive" Style="{StaticResource Style.Button.Primary}"
        Margin="{StaticResource Margin.IconGap}" Command="{Binding ArchiveCommand}" />
```
**Analog (inputs for the Reminder dialog):** `CaptureItemDialogView.xaml` lines 9-16: `TextBox` with `Tag` placeholder, `AutomationProperties.Name`, `Style.Input.Text`, `Text="{Binding ..., UpdateSourceTrigger=PropertyChanged}"`.

**Code-behind (initial focus + local keys)** `ConfirmationDialogView.xaml.cs` lines 23-44 and `ArchiveDeleteDialogView.xaml.cs` lines 24-47:
```csharp
private void OnLoaded(object sender, RoutedEventArgs e) =>
    Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ConfirmButton.Focus());

// DataContextChanged: remove old bindings, then
_escapeBinding = new KeyBinding(viewModel.CancelCommand, ActionKeyBindings.ParseGesture("Esc"));
InputBindings.Add(_escapeBinding);
// or, for a registry row:
foreach (var binding in ActionKeyBindings.CreateScoped(ActionRegistry.BacklogArchiveOrDeleteCancel, viewModel.CancelCommand))
{ InputBindings.Add(binding); _dialogBindings.Add(binding); }
```
Unsaved dialog: use `CreateScoped` with the `EditItem.Close:*` rows (registry rows exist per research). Reminder dialog: `ParseGesture("Esc")` for cancel and `"Enter"` for confirm (no registry row, D-06). Initial focus on Cancel when Save is disabled (D-05): choose the button in `OnLoaded` from the VM flag.

### `src/Todo2026.App/Views/DialogOverlay.xaml` (modify)
Add one typed template per new dialog VM, lines 10-18 pattern:
```xml
<DataTemplate DataType="{x:Type dialogs:ArchiveDeleteDialogViewModel}">
  <dialogviews:ArchiveDeleteDialogView />
</DataTemplate>
```

---

### `src/Todo2026.App/ViewModels/ItemPageViewModel.cs` (rewrite)

**Analogs:** `BacklogPageViewModel.cs` (await dialog, then act; try/catch notice), `SessionHistoryCommands.cs` (history wiring), `DashboardViewModel.cs` line 161/259 (`IDisposable` page disposed on replace).

**Dialog then act, no transaction across the await** (`BacklogPageViewModel.cs` 221-252): `var choice = await _dialogs.ShowAsync(new ArchiveDeleteDialogViewModel(card.Title));` followed by a `switch` with per-branch try/catch.

**Failure notice (copy verbatim shape)** (`BacklogPageViewModel.cs` 127-129, 231-233):
```csharp
catch (Exception ex) when (ex is not OutOfMemoryException)
{
    _notifications.ShowError("The ITEM could not be archived", StoreFailure.Describe(ex) + " Your data is unchanged.");
}
```
New titles: "The ITEM could not be saved". Draft and histories stay on failure.

**Page history wiring:** `new ChangeHistory()` + `new SessionHistoryCommands(pageHistory, dialogs, notifications)` (constructor `SessionHistoryCommands.cs` 18-40). Step record: `new HistoryStep(name, () => Restore(before), () => Restore(after))` (`HistoryStep.cs:22`, `OriginPage`/`UndoRemoves` left null so `HistoryConfirmation.IsRequired` is false). `ChangeHistory.Push` clears redo (ChangeHistory.cs 42-52). Tooltips come free: `UndoToolTip`/`RedoToolTip` (`SessionHistoryCommands.cs` 55-57), so step names from D-03 appear as "Undo: Edit title".

**Pitfall:** `SessionHistoryCommands.IsAvailable` defaults true; for the page instance leave it true (the dashboard only sets it on the shared session instance, `DashboardViewModel.cs:191`).

**Existing members to keep:** `Id`, `CloseCommand` (becomes `AsyncRelayCommand` through the unsaved flow); `PageNavigator.CloseItem()` stays the unconditional close signal (current body: `private void Close() => navigator.CloseItem();`).

**Constructor injection only** (no `IServiceProvider`, `ArchitectureTests.ViewModels_DoNotUseAServiceLocator`): Item, `ItemEditService`, `ChangeHistory` (session, to clear), `DialogHost`, `NotificationCenter`, `PageNavigator`, `TimeProvider` or a `Today` source.

---

### `src/Todo2026.App/ViewModels/DashboardViewModel.cs` (modify)

**Analog:** same file, proxies (lines 77-91, 206-211):
```csharp
AddProxy(commands, ActionRegistry.EditItemClose, CloseItemPage, () => IsItemPageOpen && !Dialogs.IsOpen);
...
commands[ActionRegistry.Undo.Id] = sessionHistory.UndoCommand;
commands[ActionRegistry.Redo.Id] = sessionHistory.RedoCommand;

private void AddProxy(Dictionary<string, ICommand> commands, ActionDefinition action, Action execute, Func<bool> canExecute)
{
    var command = new RelayCommand(execute, canExecute);
    _windowCommands.Add(command);
    commands[action.Id] = command;
}
```
Change: `EditItemClose` execute becomes `(ActivePage as ItemPageViewModel)?.CloseCommand.Execute(null)`; add `EditItem.Save` and `EditItem.EditTitle` proxies (same gating style as `BacklogCreateItem`, lines 77-81 with `ActivePage is X page && !Dialogs.IsOpen && page.Cmd.CanExecute(null)`); Undo/Redo become router `RelayCommand`s (not in `_windowCommands` today because they self-manage CanExecute; the router must be added to `_windowCommands` or notified on page/dialog change). `OnActivePageChanged` (lines 188-204) already calls `RefreshCommands()`.

Every `WindowLevel` id needs a command here or `ActionKeyBindings.Create` throws ("No command is registered", `ActionKeyBindings.cs:14-17`).

### `src/Todo2026.App/CompositionRoot.cs` (modify)
Factory lines 61-66 and registrations lines 27-30:
```csharp
services.AddSingleton<BacklogService>();      // add: services.AddSingleton<ItemEditService>();
Func<Guid, ObservableObject>? itemPage = ready
    ? id => new ItemPageViewModel(provider.GetRequiredService<ItemRepository>().FindById(id)
          ?? throw new InvalidOperationException("The ITEM no longer exists."),
        provider.GetRequiredService<PageNavigator>())
    : null;
```
The `ChangeHistory` singleton (line 42) is the session history `ItemEditService` clears; the page's own history is `new`, never DI. `CompositionRootTests.cs:76` builds this path.

### `src/Todo2026.App/Views/MainWindow.xaml.cs` (modify, D-08)
Current file is the 19-line constructor; add a `Closing` handler delegating to the dashboard/ItemPage VM. No analog for the cancel-and-run-async-flow pattern (cancel `e.Cancel`, await the dialog, then `Close()` again); see No Analog.

---

### `src/Todo2026.App/Views/ItemPageView.xaml(.cs)` (rewrite)

**Analogs:** current `ItemPageView.xaml` (keep ids `Page.Item`, `ItemPage.Close`, `ItemPage.Title`, `ItemPage.Description`) and `BacklogPageView.xaml` lines 14-34 for the header with history buttons.

**Close button (keep)** (`ItemPageView.xaml` 13-19):
```xml
<Button AutomationProperties.AutomationId="ItemPage.Close" AutomationProperties.Name="Close"
        ToolTip="Close (Esc)" Style="{StaticResource Style.IconButton.Circular}" Command="{Binding CloseCommand}">
  <Path Style="{StaticResource Style.Icon}" Data="{StaticResource Icon.Close}" />
</Button>
```
**History buttons** (`BacklogPageView.xaml:25`): `<views:HistoryButtonsView DataContext="{Binding History}" VerticalAlignment="Center" />` with `xmlns:views="clr-namespace:Todo2026.App.Views"`.
**Primary button** (`BacklogPageView.xaml` 26-32): `Style.Button.Primary`, `ToolTip="New item (Ctrl+N)"` shape for Save with `Ctrl+S`; tooltip must carry the Title-required text when disabled (D-01).
**Title/Description TextBoxes:** copy `CaptureItemDialogView.xaml` 9-25 (`Tag` placeholder, `AcceptsReturn="False"`, `Style.Input.Text`, `UpdateSourceTrigger=PropertyChanged`), with `Style.Input.Title` for the Title. Placeholders: "Title", "Add a description…".
**Title-required message:** pill on `Color.Pastel.Peach` via tokens only (`Views_AndStyles_HardcodeNoStyleValues` accepts only `{...}` or `0`, `DesignTokenTests.cs:275-279`). Visibility via `Converter.BoolToVisibility` (used at `ItemPageView.xaml:34`).
No Border/Grid with AutomationId (no UIA peer).

**Code-behind:** no analog beyond dispatcher-deferred focus (`Dispatcher.BeginInvoke(DispatcherPriority.Input, () => X.Focus())` from the dialog views) for `Ctrl+T` focus + `SelectAll`.

### `Resources/Styles/Inputs.xaml` (+`Style.Input.Title`)
Copy `Style.Input.Text` (lines 9-51) via `BasedOn` plus `FontSize.Title`/`FontWeight.Title` setters. The template's `Tag` placeholder binds `{TemplateBinding Tag}` and shows on `Text=""`; the single accent border is the only focus indicator (`FocusVisualStyle` null), required by TabStopTests.

### `Resources/Styles/Buttons.xaml` (small circular, popup/calendar styles)
Base on `Style.IconButton.Circular` (lines 8-60): token sizes (`Size.IconButton` -> add `Size.IconButtonSmall`), `FocusVisualStyle` null, `Ring` ellipse shown on `IsKeyboardFocused`, disabled `Opacity.Muted`, hover tint `Color.Pastel.Blue` over `Duration.Fast`. Calendar restyle has no analog (largest UI task, research Pitfall 10): reuse the same trigger vocabulary and tokens, and keep `FocusVisualStyle` project-owned.

### `Services/DateText.cs`
Analog `BacklogCardViewModel.cs:86`:
```csharp
private static string Format(DateOnly date) => date.ToString("d", CultureInfo.CurrentCulture);
```
Move to one shared helper and make the card delegate (research Pitfall 3).

---

### Tests

**`ReminderRulesTests.cs` / `ItemDraftTests.cs`:** analog `tests/Todo2026.Tests/ExpiryTests.cs`; conventions: `[TestClass] public sealed class`, `[TestMethod, TestCategory("Unit")]`, `Assert.AreEqual`, `private static readonly DateOnly Today = new(2026, 11, 10);` (`ItemPageViewModelTests.cs:10`).

**`ItemEditServiceTests.cs`:** analog `BacklogServiceTests.cs`. Failure injection (lines 164-170):
```csharp
Assert.IsTrue(fixture.Items.Delete(created.Id), "the ITEM is removed behind the service");
var storeBefore = fixture.StoreSnapshot();
// act: Assert.ThrowsExactly<...>(...) 
Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "the ordering and every ITEM are as before");
```
(`Items.Delete` is allowed in tests; the ArchitectureTests scan covers source). Use `BacklogFixture.Create(today)`, `fixture.Seed("Title")`, `fixture.StoreSnapshot()`, `fixture.Time` (`FixedTimeProvider`). Required ROADMAP test: successful Save empties page history AND the session `ChangeHistory` (D-13).

**`ItemPageViewModelTests.cs` rewrite:** current tests (read-only getters at lines 23-24) are replaced; keep the `Close_RequestsCloseFromTheNavigator` structure:
```csharp
var navigator = new PageNavigator(); var closes = 0;
navigator.ItemCloseRequested += (_, _) => closes++;
```
Add `BacklogFixture.NewItemPage(Guid id)` next to the existing `NewPage()` (`BacklogFixture.cs:87`: `public BacklogPageViewModel NewPage() => new(Service, Backlog, Dialogs, Navigator, SessionHistory, Notifications);`) and an `ItemEditService` property, built in the private ctor (lines 19-34). Eight call sites to update: `BacklogPageViewModelTests.cs:155`, `DashboardViewModelTests.cs:164,407` (rig at lines 158-164 passes `_ => new ItemPageViewModel(Item.Create(...), Navigator)`), `SessionHistoryCommandsTests.cs:390,452,596`, `CompositionRootTests.cs:76`. Answer a dialog in tests: `fixture.Dialogs.Current as UnsavedChangesDialogViewModel` then `SaveCommand.Execute(null)` (same as `AnswerConfirmation`, `BacklogFixture.cs` 62-73).

**Dialog VM tests:** analogs `ArchiveDeleteDialogViewModelTests.cs`, `CaptureItemDialogViewModelTests.cs` (not read; planner reads them when writing plans).

**View/flow tests:** `WpfTestHost.Find`/`Click` (UIA Invoke peer, lines 90-93), `PressKey` (unmodified keys only, lines 97-111). Modified gestures cannot be simulated: locate the window binding and execute its command (`WindowBindingFor` helper in `KeyboardFlowTests`). `Walk` (lines 123-146) walks only `VisualTreeHelper` children: extend it to descend into `Popup.Child` when `IsOpen`. Edit `KeyboardFlowTests.cs:35` and `CreateItemFlowTests.cs:39` from `Find<TextBlock>(window, "ItemPage.Title").Text` to `TextBox`. `TabStopTests.IsInteractiveControl` (line 175-176: `element is Button or RadioButton or ToggleButton or CheckBox or TextBox;`) and `AuditEveryState` (line 180+, "ITEM PAGE" state at ~189) get the new ITEM PAGE states, Reminder dialog and unsaved dialog.

---

## Shared Patterns

### Dialog on the existing host
**Source:** `Services/DialogHost.cs`, `Dialogs/DialogViewModel.cs`, `DialogOverlay.xaml`
**Apply to:** unsaved-changes and reminder dialogs. VM extends `DialogViewModel<TResult>`; `Complete(...)` once; `CancelCommand` and every dismissal give `default`; the view is mapped by a `DataTemplate` in `DialogOverlay.xaml`; focus waits for `DispatcherPriority.Input`; Esc bound in the dialog view; the overlay cycles Tab/arrows inside the panel (lines 24-25).

### Failure notices
**Source:** `BacklogPageViewModel.cs` 127-129
**Apply to:** Save failure, Close-with-Save failure.
```csharp
catch (Exception ex) when (ex is not OutOfMemoryException)
{
    _notifications.ShowError("<title>", StoreFailure.Describe(ex) + " Your data is unchanged.");
}
```

### Transaction and ordering rule
**Source:** `DataStore.InTransaction` as in `BacklogService.cs` 51-67. One transaction per write, history pushed or cleared only after commit, no await inside.

### Action Registry + conformance
**Source:** `ActionRegistry.cs` rows, `ActionKeyBindings.Create` (window) and `.CreateScoped(row, command)` (dialog), `ActionKeyBindings.ParseGesture("Esc")` for rule-assigned keys without a row. Conformance enforced by `ActionRegistryConformanceTests` (ids and backticked shortcuts equal the spec; `Shortcuts_AreUniqueWithinASurface` keys on `Surface|shortcut`, lines 203-213).

### Design tokens only
**Source:** `Tokens.xaml` keys used in existing styles (`Margin.StackItem`, `Margin.StackItemSmall`, `Margin.IconGap`, `Size.IconButton`, `Brush.Accent`, `Stroke.Focus`, `Opacity.Muted`, `Duration.Fast`, `Color.Pastel.Blue`, `Inset.Control`, `Radius.Card`). No literals in Views/Styles (`DesignTokenTests`), icons via `Icon.*` geometry plus `Icons.README.md` rows (`IconTests` requires README rows and keys to match).

### Single focus indicator
**Source:** `Style.IconButton.Circular` (Ring on `IsKeyboardFocused`, `FocusVisualStyle` null) and `Style.Input.Text` (accent border). Every new interactive control follows it (TabStopTests, ui-ux-specs 1.18).

### Dispose and no service locator
`DashboardViewModel.DisposeIfDisposable` (line 259) disposes a replaced page: make `ItemPageViewModel : IDisposable` to unsubscribe history events. VMs take collaborators by constructor only.

## No Analog Found

| File / concern | Role | Data Flow | Reason |
|----------------|------|-----------|--------|
| Popup + restyled `Calendar` for Priority/Deadline (view code-behind, `Calendar.xaml`, `Popup.xaml`) | component | event-driven | No `Popup`, `Calendar`, `ToggleButton` popup or Esc-in-popup handling exists; use 03-RESEARCH.md Pattern 6 and Pitfalls 4-8 and run the spike first |
| Undo router (focused `TextBoxBase` -> native `ApplicationCommands.Undo/Redo`, else page history) | component | event-driven | Today `Undo`/`Redo` map straight to `SessionHistoryCommands`; see research Pattern 4 |
| Focus-session text edit recorder (`BeginTextEdit`/`EndTextEdit`, `IsUndoEnabled` toggle) | view + VM | event-driven | No existing text-edit-to-history code; research Pattern 3 and Pitfall 1 |
| `MainWindow.Closing` interception running an async dialog flow (D-08) | component | event-driven | `MainWindow.xaml.cs` has no `Closing` handler; cancel, await the flow, then close again |
| Smoke scenario `ItemEdit` | script | n/a | `scripts/smoke-phase1.ps1` was not read; planner reads the existing scenarios (`New-ItemViaUi`, `Invoke-MouseClick`, `Find-ByAutomationId`) |

## Metadata

**Analog search scope:** `src/Todo2026.Core`, `src/Todo2026.App` (ViewModels, Views, Services, Resources), `tests/Todo2026.Tests` (+ Support). Tracked-source check: every path above is in `git ls-files src tests`; no mirror paths.
**Files read:** about 22 (ItemPageViewModel, ItemPageView, BacklogService, dialog VMs/views, DashboardViewModel, ActionRegistry, ChangeHistory, SessionHistoryCommands, CompositionRoot, MainWindow.xaml.cs, DialogOverlay, Inputs, Buttons (part), BacklogFixture, WpfTestHost (part), ItemPageViewModelTests, TabStopTests (part), DashboardViewModelTests (part), BacklogPageView (part), BacklogPageViewModel (grep)).
**Pattern extraction date:** 2026-11-15
