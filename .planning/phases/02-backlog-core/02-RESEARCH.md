# Phase 2: Backlog Core - Research

**Researched:** 2026-11-11
**Domain:** WPF (net10.0-windows) MVVM desktop UI over LiteDB: observable card list, in-window modal dialogs, drag-to-reorder, session undo/redo
**Confidence:** HIGH for the codebase seams and the behaviours verified by spike; MEDIUM for pure-XAML visual details (trimming, shadow cost) that only the smoke run can confirm

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

The USER delegated these choices to Claude acting as designer and senior developer, then confirmed them on 2026-11-11.

#### Card look
- **D-01:** An OPEN card is white (`Color.SurfaceRaised`) with the soft shadow of `ui-ux-specs.md` §1.4, corner radius 16 (`Radius.Card` range 12-20).
- **D-02:** A SCHEDULED card has a pastel-yellow background (`Color.Pastel.Yellow`, `#FFF4D6`). Yellow was chosen because the page background is lavender-blue (`#EEF2FC`), so the blue and lavender pastels would barely differ from it.
- **D-03:** The circular Status icon button repeats the state (icon plus tooltip), so colour is never the only signal for OPEN vs SCHEDULED.
- **D-04:** Title: one line, semibold, ellipsis on overflow. Description: up to 2 lines with ellipsis; a tooltip shows the full text.
- **D-05:** The TAG area and the Deadline/Reminder area occupy no space while empty, so cards stay compact. They render when data exists (the cards must be ready for it even though Phases 3-4 are what set it).
- **D-06:** An expired Deadline or Reminder renders as a small peach pill (`Color.Pastel.Peach`) with icon and text.
- **D-07:** Gaps between cards 16 DIPs; all spacing multiples of 8 (4 allowed for fine adjustments, §1.3). Hover lifts the shadow slightly, 150 ms ease (§1.10).

#### Dialogs and ITEM PAGE host
- **D-08:** Dialogs are in-window overlays (scrim plus a centred rounded panel), not separate OS windows. They are modal, trap focus, and `Esc` cancels. Built as one reusable dialog host. — **Reversibility:** costly — every later dialog (unsaved-changes, managed-file delete, TAG dialogs, Change Data Path) will reuse it, so replacing the host touches all of them.
- **D-09:** Capture dialog: the Title field has initial focus; placeholders "Title" and "Add a description…" (no field labels, §1.11). The "Create" button (accent) stays disabled while the Title is blank or whitespace-only; `Enter` in the Title field confirms only when the Title is valid. A blank Title therefore cannot be confirmed and no ITEM is created (use case 3a).
- **D-10:** Archive/Delete dialog: exactly Archive (primary accent, default focus, the reversible choice), Delete (neutral style, not the accent) and Cancel (secondary); `Esc` or dismissal cancels. One short line states the difference: Archive keeps the ITEM on the ARCHIVE page, Delete removes it for good. A Delete of an ITEM without managed files needs no further confirmation (use case 3a.1).
- **D-11:** Minimal ITEM PAGE host (Phase 2 only): full-width single column; a circular "×" Close as the first control of the top bar (`Esc` when no dialog is open, §2.4); below it the Title and Description as read-only text. The DASHBOARD menu and its shortcuts are hidden; there is no Undo/Redo here (the session history is not available while the ITEM PAGE is active, and the page history is Phase 3). Close returns to the BACKLOG PAGE.

#### Drag to reorder
- **D-12:** The grip handle on the left edge of the card is always visible at low contrast and brightens on hover; the cursor shows a move cursor over it. It is hidden when a filter is active (Phase 4; `Backlog.MoveItem` is disabled then).
- **D-13:** While dragging: the source card is dimmed, a semi-transparent copy follows the cursor, and a thin accent line shows the drop slot. The list scrolls when the cursor is near its top or bottom edge. `Esc` cancels the drag with no change and no history step; dropping at the same position is a no-op with no history step. Each completed move is one session-history step.
- **D-14:** There is no keyboard alternative in Phase 2: the Action Registry defines drag only. (See Deferred Ideas.)

#### Undo and Redo
- **D-15:** Two circular icon buttons (Undo, Redo) in the BACKLOG page header, to the left of the primary "New item" button; disabled and muted when the session history has nothing to undo or redo.
- **D-16:** Tooltips name the step using the `HistoryStep.Description` that `ChangeHistory` already carries, e.g. "Undo: Archive 'Pay rent'", "Redo: Move 'Pay rent'".
- **D-17:** No toast after Undo, Redo or Archive (a calm UI; the change is visible at once). After an Undo or Redo, the affected card scrolls into view and shows a brief soft highlight. A failed persist during Undo or Redo uses the existing error notification and leaves data and history unchanged (use case 3a).
- **D-18:** `Ctrl+Z`, `Ctrl+Y` and `Ctrl+Shift+Z` act only when no dialog is open. History depth stays at the existing default of 50 (`ChangeHistory.DefaultCapacity`, minimum 20). Steps: Create, Toggle Status, Archive, Default order, each manual move. A Delete empties the history; the history is not persisted and is empty at start.

#### Header and toolbar
- **D-19:** Header row: page title "Backlog", then Undo, Redo and the "New item" button (`Ctrl+N`). A toolbar row beneath holds the "Default order" button with a sort icon (always enabled in Phase 2); Phase 4's filter field will be added to its left, which is the "filtering area" the Action Registry names.

### Claude's Discretion
- The exact icons, chosen from the pinned Heroicons v2.2.0 outline set where one exists (for example plus, undo/redo arrows, sort, calendar, archive box) and a custom 6-dot geometry for the grip, each recorded in `Icons.README.md` with the licence note and covered by the icon bounds test.
- The drag technique (WPF `DoDragDrop` with an adorner versus mouse capture), the history-step representation (command objects or captured snapshots, as long as a failed persist leaves data and history unchanged), tooltip wording, animation durations within 150-200 ms, and how the BACKLOG list becomes observable (today `BacklogPageViewModel.Items` is a fixed list).

### Deferred Ideas (OUT OF SCOPE)
- A keyboard alternative for manual ordering (for example `Alt+Up` / `Alt+Down`): the Action Registry defines `Backlog.MoveItem` as drag only, so adding it needs a spec change with a diff and the USER's confirmation.

None of the other topics left the phase scope.
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| BKLG-01 | Every OPEN or SCHEDULED ITEM as a card (Title, Description, Tags, Deadline/Reminder expiration, Status as background, Archive/Delete control) in the persisted current ordering | Card `UserControl` + `BacklogCardViewModel`, reconciled `ObservableCollection`, `BacklogRepository.GetOrderedBacklog`, injectable `TimeProvider` for expiry (Patterns 1, 4, 6) |
| BKLG-03 | Create from a capture dialog (Title required, Description optional); inserted first with defaults; opens on the ITEM PAGE | `DialogHost` + `CaptureItemDialogViewModel`; `BacklogService.Create` (one transaction: insert + ordering); `PageNavigator` to the ITEM PAGE host (Patterns 2, 3, 7) |
| BKLG-04 | Cancel creation; a blank Title is rejected | `Create` command `CanExecute` on `string.IsNullOrWhiteSpace`; Esc/dismiss completes the dialog with `null` (Pattern 2) |
| BKLG-05 | Toggle OPEN/SCHEDULED without changing position | `BacklogService.ToggleStatus` writes only the ITEM; snapshot step restores Status only (Pattern 3) |
| BKLG-06 | Archive from a three-choice dialog; leaves the BACKLOG and appears on the ARCHIVE PAGE | `ArchiveDeleteDialogViewModel` (Archive/Delete/Cancel); `Archive` sets `Status`/`ArchivedDate`, removes id from ordering, undoable (Patterns 2, 3) |
| BKLG-07 | Permanently delete an ITEM with no managed files, no further confirmation | `BacklogService.Delete` (needs a new `ItemRepository.Delete`), then `ChangeHistory.Clear()` (Pattern 3) |
| BKLG-09 | Reset order with Default order (SCHEDULED, expired Deadline, expired Reminder, Priority, then current order) | Pure `DefaultOrdering.Apply(items, today)` using stable `OrderBy/ThenBy` (Pattern 5) |
| BKLG-10 | Drag a card by its grip to a new position, persisted | `Thumb` grip + adorner + `CardReorderController`; pure `InsertionSlot` maths; `BacklogService.MoveItem(id, targetIndex)` (Pattern 8) |
| BKLG-16 | Open an ITEM by double-clicking the card body; own controls do not open it | `MouseBinding LeftDoubleClick` on the card root; buttons and the Thumb mark `MouseLeftButtonDown` handled (Pattern 6, Pitfall 9) |
| BKLG-17 | `Ctrl+N` New item, `Enter` Create, `Esc` Cancel | Registry rows + window-level bindings for `Ctrl+N`; dialog-scoped `Enter`/`Esc` (Patterns 2, 9) |
| DASH-03 | Menu and its shortcuts hidden while the ITEM PAGE is open | `DashboardViewModel.IsMenuVisible` + nav commands gated by it (Pattern 7) |
| APP-05 | Undo the last change (session history, depth ≥ 20, lost at close) | Session-scoped `ChangeHistory` singleton, snapshot steps (Pattern 3) |
| APP-06 | Redo the last undone change | Same history; `Push` already clears redo (Pattern 3) |
| APP-07 | Not-undoable changes empty the history | Delete calls `ChangeHistory.Clear()` after a successful commit (Pattern 3) |
| APP-08 | A failed Undo/Redo persist leaves data and history as before and shows an error | Step delegate runs inside `DataStore.InTransaction`; `ChangeHistory.Undo` only moves the step after the delegate returns; command catches and calls `NotificationCenter.ShowError` (Pattern 3) |
| STORE-05 | Deleting an ITEM/TAG/file is always an explicit choice | Delete is reachable only from the dialog's Delete choice; Undo of Create is the only other removal (Pattern 3, Security) |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

- The specs in `.specs/` are normative; code contradicting them is a defect. Frozen = immutable, consolidated = authoritative.
- Conflicts between normative documents: flag them (cite both sections, impact, proposed resolution); never pick silently.
- Spec-first: a decision the specs leave open is presented as a decision request plus a spec diff; only after the USER confirms is it recorded in the spec with a `version` bump. This research proposes no spec change; gaps are listed under Open Questions.
- `.specs_raw/` is not authority.
- Roadmap conventions: every `<Action:…>` ships with trigger, shortcut and label of `ui-ux-specs.md` §2; views use design tokens only; every data write is transactional; each plan cites the use case it realizes.
- No project skills (`.claude/skills/`, `.agents/skills/` do not exist).

## Summary

Phase 2 is almost entirely app-layer and Core-service work on top of a solid Phase 1: the repositories, `DataStore.InTransaction`, `ChangeHistory`, `NotificationCenter`, the token/style system and the UIA smoke harness all exist and are reusable. The recommended shape is a Core `BacklogService` that owns every BACKLOG mutation and expresses each one as a **whole-state snapshot step** (the affected ITEM before/after plus the full ordering before/after). Undo and Redo then become one generic, transactional "restore snapshot" function, and a failed persist rolls back in LiteDB while `ChangeHistory` (which only moves a step after its delegate returns) stays unchanged. This satisfies use cases 3a with no extra machinery.

On the UI side four things carry the risk. (1) **Keyboard**: I verified in the dotnet/wpf source and by a spike that a `KeyBinding` whose command is *disabled* still marks the key as handled, so shortcut suppression while a dialog is open must be done by a CanExecute gate that is understood to swallow the key (fine for `Ctrl+N/Z/Y`, `Esc`), and `ActionKeyBindings.ParseGesture` cannot parse `Esc` today. (2) **Drag**: use a `Thumb` grip (built-in mouse capture; `LostMouseCapture` cancels) plus an `Adorner` for ghost and insertion line, a `DispatcherTimer` for auto-scroll and a window `PreviewKeyDown` for `Esc`; keep all geometry in pure functions. `DoDragDrop` buys nothing here and is hard to test. (3) **Testability**: the Phase 1 note that "pack URIs are unavailable in the test host" is only half true: I verified that a real `Application` created on one dedicated STA thread with `Theme.xaml` merged lets the test host construct and lay out `BacklogPageView`, run UI Automation peers and read keyboard focus. That unlocks in-process view tests for dialogs, double-click, templates and shortcut routing, which the planner should use instead of leaning on the smoke script. (4) **UI Automation**: a `Border`/`Grid` never gets an automation peer, even with `AutomationId` set (verified), so the card and dialogs must be `UserControl`s and the identified controls must be Buttons, TextBoxes, TextBlocks or the Thumb.

No new NuGet package is needed. Several existing tests pin things the phase must change (the six-icon list, `ActionRegistry.All` equal to the three Dashboard actions, the 13-colour palette, `ActionKeyBindings.Create` demanding a command for every registered action); these are listed as Wave 0 work.

**Primary recommendation:** Build `BacklogService` (Core) with snapshot steps first and test it hard; then `DialogHost`, `BacklogCardViewModel`/`BacklogPageViewModel` with a reconciled `ObservableCollection`; then the `Thumb`-based reorder controller; finish with Dashboard changes (menu hiding, window-level gated shortcuts, ITEM PAGE host) and extend `scripts/smoke-phase1.ps1` with Phase 2 scenarios.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Create / Toggle / Archive / Delete / Default order / Move + persistence | Core service (`BacklogService`) | Core repositories, `DataStore` | Arch §1.3: business and storage logic live in services; transaction boundary per operation |
| Default ordering rule and "expired" test | Core (pure function + `TimeProvider`) | — | Pure, table-testable, no WPF |
| Session history steps (snapshots) | Core (`ChangeHistory` + steps built by `BacklogService`) | — | Already in Core; steps must persist transactionally |
| Undo/Redo commands, error notice, enable state, tooltips | App service (`SessionHistoryCommands`) | `NotificationCenter` | One place for button and shortcut (no duplicated VM logic, arch §1.3) |
| Observable list, card state, dialogs orchestration | App ViewModels | `DialogHost` service | MVVM; VMs get collaborators by constructor only |
| Dialog overlay, scrim, focus trap, focus restore | App View (`DashboardView` overlay) | `DialogHost` (state) | Focus and visuals are view concerns; state is MVVM-visible |
| Drag mechanics (capture, ghost, line, auto-scroll, Esc) | App View layer (controller class) | Pure geometry helpers | Pointer capture is a view concern; the result is a VM command with a target index |
| Window-level shortcuts | `MainWindow` input bindings generated from the registry | `DashboardViewModel` proxy commands | Works when keyboard focus is null; gate by CanExecute |
| Navigation to/from the ITEM PAGE host | `DashboardViewModel` + `PageNavigator` | `CompositionRoot` page factory | Factories only in the composition root |
| Persistence | Database / Storage (LiteDB) | — | Single `LiteDatabase`, repositories by constructor |

## Standard Stack

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| CommunityToolkit.Mvvm | 8.4.2 | `[ObservableProperty]` partial properties, `[RelayCommand]`, `AsyncRelayCommand` | Already pinned [VERIFIED: Directory.Packages.props `<PackageVersion Include="CommunityToolkit.Mvvm" Version="8.4.2" />`] |
| LiteDB | 5.0.21 | Items, ordering document, transactions | Already pinned [VERIFIED: Directory.Packages.props] |
| Microsoft.Extensions.DependencyInjection | 10.0.14 | Composition root | Already pinned |
| MSTest | 4.5.2 | `[TestMethod]`, `[STATestMethod]`, `TestCategory` | Already pinned; baseline run: 118 passed, 2 ignored, 0 failed [VERIFIED: `scripts/verify.ps1` run this session] |
| BCL `TimeProvider` | .NET 10 | Injectable clock | `GetLocalNow()` returns a `DateTimeOffset` in the provider's local zone [CITED: learn.microsoft.com/dotnet/api/system.timeprovider.getlocalnow]; no package needed, tests subclass it |

### Supporting
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| WPF `Thumb`, `Adorner`, `DispatcherTimer` | in-box | Drag mechanics | Pattern 8 |
| WPF UI Automation (`System.Windows.Automation`) | in-box; PowerShell side `UIAutomationClient` | Smoke driving, in-process peers | Smoke script + view tests |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| `Thumb` + mouse capture | `DragDrop.DoDragDrop` | Nested OLE loop, a data format to invent, ghost via `GiveFeedback`, harder to unit-test and script; its only benefit (Esc built in) is a three-line handler with `Thumb.CancelDrag()` |
| Snapshot steps | Command objects (do/undo per operation) | Per-operation inverse logic multiplies edge cases (ordering of Archive, Create); snapshots are one restore function. Snapshots cost O(N ids) per step, 50 steps max: negligible |
| `TimeProvider` | Own `IClock` | Own interface = a single-implementation interface (arch §1.3 discourages it); `TimeProvider` is in the BCL and a test subclass needs no package |
| Explicit `IDisposable` page VMs | `WeakReferenceMessenger` | Messenger is also in the Toolkit and avoids leaks automatically, but is a hidden global; explicit unsubscribe is more testable. Either is acceptable |

**Installation:** none. **No new package is recommended; nothing needs a legitimacy check.** (`gsd_run query package-legitimacy` not run: no package is proposed.)

## Package Legitimacy Audit

No external packages are added in this phase.

**Packages removed due to [SLOP] verdict:** none
**Packages flagged as suspicious [SUS]:** none

## Architecture Patterns

### System Architecture Diagram

```
 keyboard / mouse
      |
      v
 MainWindow.InputBindings  (generated from ActionRegistry.WindowLevel by ActionKeyBindings)
      |  Ctrl+N  Ctrl+Z  Ctrl+Y  Ctrl+Shift+Z  Esc  Ctrl+1..3
      v
 DashboardViewModel.CommandsByActionId  (proxy commands, CanExecute gated by:
      |      Dialogs.IsOpen == false, ItemPage closed (for history/menu), ActivePage type)
      |
      +--> SessionHistoryCommands.Undo/Redo --> ChangeHistory.Undo()/Redo()
      |         (catch -> NotificationCenter.ShowError; data+history unchanged)      |
      |                                                                              v
      +--> BacklogPageViewModel.NewItemCommand ----> DialogHost.ShowAsync(Capture) --+--> BacklogService
      |        cards: ToggleStatus / ArchiveOrDelete(Dialog) / Open(double-click)    |      Create / ToggleStatus /
      |        header: Undo, Redo, New item ; toolbar: Default order                 |      Archive / Delete /
      |        grip Thumb --> CardReorderController --> MoveItemCommand(id, target) -+      ApplyDefaultOrder / MoveItem
      |                                                                                         |
      |                                                                       DataStore.InTransaction { ItemRepository,
      |                                                                       BacklogRepository.SaveCurrentOrdering }
      |                                                                                         |
      |                                              ChangeHistory.Push(snapshot step)  / Clear() (Delete)
      |                                                                                         |
      |        BacklogService.Changed / ChangeHistory.Applied(step) -------------------------+
      |                    |
      |                    v
      |        BacklogPageViewModel.Refresh(): GetOrderedBacklog() -> reconcile ObservableCollection
      |                    -> RevealRequested(itemId) -> view: BringIntoView + soft highlight (Undo/Redo only)
      |
      +--> PageNavigator.OpenItem(id) --> DashboardViewModel: ActivePage = ItemPageViewModel,
                 IsMenuVisible=false ; Close (x / Esc) --> back to a fresh BacklogPageViewModel

 DashboardView root grid:  [menu | notices + page]   +   DialogOverlay (scrim + panel) on top, bound to DialogHost.Current
```

### Recommended Project Structure
```
src/Todo2026.Core/
├── Backlog/
│   ├── BacklogService.cs            # all mutations, snapshot steps, Changed event
│   ├── BacklogSnapshot.cs           # (ItemChange[] items, Guid[] ordering) + Restore logic
│   └── DefaultOrdering.cs           # pure stable sort + expiry
├── History/ChangeHistory.cs         # + NextUndo/NextRedo, Applied event ; HistoryStep + optional AffectedItemId
├── Domain/Item.cs                   # + Clone()
├── Storage/ItemRepository.cs        # + Delete(Guid)
└── Actions/ActionRegistry.cs        # + Phase 2 rows, WindowLevel list
src/Todo2026.App/
├── Services/
│   ├── DialogHost.cs                # Current, IsOpen, ShowAsync<T>(DialogViewModel<T>)
│   ├── PageNavigator.cs             # OpenItem(Guid), event
│   ├── SessionHistoryCommands.cs    # Undo/Redo ICommands, tooltips, error handling
│   └── ActionKeyBindings.cs         # Create(actions, commands), "Esc" mapping
├── ViewModels/
│   ├── BacklogPageViewModel.cs      # ObservableCollection<BacklogCardViewModel>, commands, IDisposable
│   ├── BacklogCardViewModel.cs
│   ├── Dialogs/ DialogViewModel.cs, CaptureItemDialogViewModel.cs, ArchiveDeleteDialogViewModel.cs
│   └── ItemPageViewModel.cs
├── Views/
│   ├── BacklogPageView.xaml(.cs)    # Grid: header, toolbar, ScrollViewer+ItemsControl
│   ├── BacklogCardView.xaml(.cs)    # UserControl (peer for UIA), grip Thumb
│   ├── DialogOverlay.xaml(.cs)      # scrim, panel, focus trap, initial focus, focus restore
│   ├── CaptureItemDialogView.xaml, ArchiveDeleteDialogView.xaml, ItemPageView.xaml
│   └── Reorder/ CardReorderController.cs, DragAdorner.cs, InsertionSlot.cs (pure)
└── Resources/Styles/  Card.xaml, Dialog.xaml (+Brush.Scrim), Buttons.xaml (+Primary/Secondary/Neutral/Toolbar), Inputs.xaml
```

### Pattern 1: `BacklogService` and whole-state snapshot steps (items 3, APP-05..08)
**What:** Every mutation computes `before` and `after` as `BacklogSnapshot = (ItemChange[] items, IReadOnlyList<Guid> ordering)` where `ItemChange(Guid Id, Item? State)` (null = the ITEM does not exist). `Apply(snapshot)` runs inside one `DataStore.InTransaction`: write the ordering first, then upsert/delete each ITEM (throw `InvalidOperationException` if an `Update` returns false). The step is `new HistoryStep(description, Undo: () => Apply(before), Redo: () => Apply(after))`.
**Why it satisfies 3a:** the repo contract is quoted below. `ChangeHistory.Undo` calls `step.Undo()` and only then `RemoveLast`/`AddLast`, so a throw leaves both stacks untouched; `InTransaction` rolls the DB back.
```csharp
// Source: existing seams, read this session.
// ChangeHistory.cs:46-60: "var step = _undo.Last.Value; step.Undo(); _undo.RemoveLast(); _redo.AddLast(step);"
// DataStore.cs:10,34: "public T InTransaction<T>(Func<T> work)" / "public void InTransaction(Action work)"
// BacklogRepository.cs:25,33: "SaveCurrentOrdering(IReadOnlyList<Guid> itemIds)" / "GetOrderedBacklog()"
public Item Create(string title, string description)
{
    var item = Item.Create(title, description, Today());              // Item.cs:49
    var before = Snapshot.Of(this, ids: []);                           // ordering before, item absent
    var ordering = new List<Guid>(backlog.GetOrderedBacklog().Select(i => i.Id));
    ordering.Insert(0, item.Id);
    var after = Snapshot.Of(ordering, [new ItemChange(item.Id, item.Clone())]);
    data.InTransaction(() => Apply(after));                            // insert + ordering, one transaction
    history.Push(new HistoryStep($"Create '{Short(title)}'", () => data.InTransaction(() => Apply(before)),
                                 () => data.InTransaction(() => Apply(after)), item.Id));
    Changed?.Invoke(this, new BacklogChanged(item.Id));
    return item;
}
```
Rules: (a) snapshot the **resolved** ordering (`GetOrderedBacklog()` ids), not the raw stored one, so ITEMs missing from the stored document do not make a restore lose them; (b) push the step only after the commit succeeded; (c) `Delete` commits, then `history.Clear()` (APP-07); a failed Delete never clears; (d) never hold a transaction across `await` (the dialog `await` happens before the service call; `DataStore` comments forbid async work inside the transaction); (e) `Archive`: `after` item has `Status = Archived`, `ArchivedDate = today`, ordering without the id; `Undo` restores the exact previous Status (Open or Scheduled), `ArchivedDate = null` and the original position, because the whole `before` ordering is restored.
**Failure injection for tests without a seam:** delete the ITEM record behind the service's back (`ItemRepository`), then call Undo/Redo: `Update` returns false, the delegate throws, and the test asserts the DB snapshot (`StoreHelpers.Snapshot`) and `history.UndoCount/RedoCount` are unchanged.
**Core additions this needs (small, additive):** `Item.Clone()` (deep: `Tags`, `Links`, `Reminder`), `ItemRepository.Delete(Guid)` (none exists today [VERIFIED: ItemRepository.cs:10-16 has only `Insert`, `Update`, `FindById`, `GetAll`]), `ChangeHistory.NextUndo/NextRedo` (needed for D-16 tooltips; nothing exposes the next step's `Description` today [VERIFIED: ChangeHistory.cs:22-30]), and an optional `Guid? AffectedItemId = null` on `HistoryStep` for D-17 reveal.

### Pattern 2: Reusable in-window dialog host (item 2, D-08..D-10)
**What:** `DialogHost` (App.Services, singleton, `ObservableObject`) holds `Current` (a `DialogViewModel`) and `IsOpen`. `ShowAsync<T>(DialogViewModel<T> dialog)` sets `Current`, returns a `Task<T?>` backed by a `TaskCompletionSource<T?>` (do not pass `RunContinuationsAsynchronously`, so tests that complete the dialog continue inline). The dialog VM exposes `ConfirmCommand`/`CancelCommand` that call `host.Close(result)`. View models receive `DialogHost` by constructor, so there is no service locator; the architecture test only bans `IServiceProvider` members.
**View:** `DialogOverlay` is the last child of `DashboardView`'s root grid spanning all columns, `Visibility` bound to `DialogHost.IsOpen`. A `ContentControl` shows `Current` through typed `DataTemplate`s (same pattern as the page templates in `DashboardView.xaml`). Scrim brush `Brush.Scrim` is defined in `Styles/Dialog.xaml` as `<SolidColorBrush Color="{StaticResource Color.Shadow}" Opacity="0.4"/>`, **not** in `Tokens.xaml` (two tests pin the token file: exactly 13 colours and one brush per colour except Shadow).
**Focus and keys:** the panel container sets `KeyboardNavigation.TabNavigation="Cycle" ControlTabNavigation="Cycle" DirectionalNavigation="Cycle"`; the scrim has a non-null background so it blocks the mouse; on `Loaded` (and on each new `Current`) a view helper focuses the element marked as initial (Title TextBox; Archive button) via `Dispatcher.BeginInvoke(DispatcherPriority.Input, …)` because the template applies after the content is assigned. Before showing, remember `Keyboard.FocusedElement`; after closing restore it if still loaded, else focus the page's "New item" button or the list (a card removed by Archive/Delete takes its focus with it). Bind `Esc` with an `InputBinding` on the overlay root (bubbling from inside the dialog), `Enter` on the Title TextBox only. Do not use `IsDefault`/`IsCancel` (access-key routing is window-wide and fires from outside the overlay).
**Capture dialog bindings:** `Text="{Binding Title, UpdateSourceTrigger=PropertyChanged}"` is mandatory: the default `LostFocus` would keep "Create" disabled while typing and would also ignore UIA `ValuePattern.SetValue` until focus moves.
**Suppressing shortcuts while open:** see Pattern 9.

### Pattern 3: Session history ownership and Undo/Redo commands (item 3)
`ChangeHistory` is registered as a **singleton** (`new ChangeHistory()`, capacity 50): `BacklogPageViewModel` is transient and recreated on every navigation, so the history must outlive it ("the session history is not affected by opening or closing the ITEM PAGE", `system-use-cases.md` Undo, Additional Information). `SessionHistoryCommands` (App.Services) exposes `UndoCommand`/`RedoCommand` (`RelayCommand`, CanExecute = `history.CanUndo` and dialog closed and history available), `UndoToolTip`/`RedoToolTip` built from `history.NextUndo?.Description`, and the try/catch that turns a thrown persist failure into `NotificationCenter.ShowError("Undo failed", StoreFailure.Describe(ex) + " Your data is unchanged.")` (`StoreFailure.Describe` returns plain texts without stack traces, `StoreFailure.cs`). The header buttons and the window-level `Ctrl+Z`/`Ctrl+Y` bind to the **same** command objects (no duplicated VM logic). After a successful step, `ChangeHistory.Applied(step, isUndo)` lets the active `BacklogPageViewModel` refresh and request reveal of `step.AffectedItemId` (D-17). Catch `Exception when not OutOfMemoryException`, as `App.xaml.cs:29` does, because LiteDB, IO and permission failures all mean "not persisted".

### Pattern 4: Observable list that stays consistent with LiteDB (item 3)
LiteDB is the source of truth; after every service call the VM calls `GetOrderedBacklog()` and **reconciles** `ObservableCollection<BacklogCardViewModel>` instead of `Clear()`-and-refill: remove cards whose id is gone; walk the target order, and where `Items[i].Id != target[i].Id` either `Move(j, i)` the existing card VM or `Insert(i, new)`; call `card.Update(item)` on survivors so Status/Title change via `PropertyChanged`. Reasons: `Clear()` resets the scroll offset and destroys the containers the reveal and drag code need; `Move` keeps scroll position. Raise `OnPropertyChanged(nameof(IsEmpty))`/`HasItems` from `Items.CollectionChanged` (today they are computed once). Keep ids as the card key (`Guid`); `Item.Create` uses `Guid.CreateVersion7()` [VERIFIED: Item.cs:51], so an Undo that re-inserts a created ITEM reuses the same id.
The transient VM subscribes to the singleton `BacklogService.Changed` and `ChangeHistory.Applied`; implement `IDisposable` to unsubscribe and have `DashboardViewModel.ActivateCore` dispose the replaced page (`ActivePage as IDisposable`). Otherwise every visit to the BACKLOG leaks a live VM that keeps reacting.

### Pattern 5: Default ordering and "expired" (item 4)
```csharp
// Source: entity-model.md §1 "Expired | Said of a Deadline or Reminder whose date is today or earlier."
// Item.cs:10-16 "public enum Priority { Highest, High, Medium, Low, }" -> ascending int = higher priority first.
// Enumerable.OrderBy "performs a stable sort" [CITED: learn.microsoft.com/dotnet/api/system.linq.enumerable.orderby]
public static IReadOnlyList<Item> Apply(IEnumerable<Item> current, DateOnly today) => current
    .OrderBy(i => i.Status == ItemStatus.Scheduled ? 0 : 1)                 // 1st
    .ThenBy(i => IsExpired(i.Deadline, today) ? 0 : 1)                      // 2nd
    .ThenBy(i => i.Reminder is { } r && IsExpired(r.Date, today) ? 0 : 1)   // 3rd
    .ThenBy(i => (int)i.Priority)                                           // 4th
    .ToList();                                                              // 5th: stability keeps current order
static bool IsExpired(DateOnly? date, DateOnly today) => date is { } d && d <= today;
```
Input must be the resolved current ordering (`GetOrderedBacklog()`). Dates carry no time component (`entity-model.md` §2.1), so the clock only needs a local date: `DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime)`. Register `TimeProvider.System` in `CompositionRoot`; tests subclass `TimeProvider` (override `GetUtcNow()` and `LocalTimeZone`) to pin the day; no new package. Skip the persist **and** the history step when the resulting sequence equals the current one (see Open Question 2). A recurring expired Reminder stays expired (same test), so no Phase 2 logic differs for it. Expiry on cards is evaluated when the page refreshes; there is no midnight timer (Open Question 5).

### Pattern 6: Card template, `UserControl`, double-click (item 5)
Make the card a `UserControl` (`BacklogCardView`) selected by a typed `DataTemplate`; give the `UserControl` `AutomationProperties.AutomationId="Backlog.Card"` and `AutomationProperties.Name="{Binding Title}"`. Inside, identified controls are Buttons/TextBlocks/Thumb: `Card.Toggle`, `Card.ArchiveDelete`, `Card.Grip`, `Card.Title`, `Card.Description`. Visual details:
- Background: root `Border` default `Brush.SurfaceRaised`; `DataTrigger` on `IsScheduled` → `Brush.Pastel.Yellow` (D-01/02). Status icon key from the VM (`Icon.StatusOpen`/`Icon.StatusScheduled`) through the existing `IconKeyConverter`, tooltip "Open. Click to schedule." / "Scheduled. Click to reopen." (D-03).
- Title: `TextTrimming="CharacterEllipsis" TextWrapping="NoWrap"`, `FontWeight` token SemiBold; tooltip = title.
- Description: `TextWrapping="Wrap" TextTrimming="CharacterEllipsis"` with `LineHeight` and `MaxHeight = 2 × LineHeight` supplied by new `Size.*` tokens; `Visibility` via `Converter.BoolToVisibility` on `HasDescription` so an empty one takes no space (D-05); tooltip binds to a VM property that is `null` when empty. Two-line ellipsis with `MaxHeight` is [ASSUMED] to render the ellipsis on line 2: confirm visually in smoke.
- TAG area / expiry pills: `ItemsControl`/`Border` with `Visibility` bound to `HasTags` / `HasExpiredDeadline` / `HasExpiredReminder` (Collapsed when empty); the peach pill uses `Brush.Pastel.Peach`, `Icon.Calendar` (Deadline) / `Icon.Bell` (Reminder) and text such as "Deadline 10/11/2026" formatted with the current culture (the dev machine is Italian, so tests must format with the same culture).
- Hover lift: frozen `Effect.Elevation` for rest; for hover use a second frozen token `Effect.ElevationHover` swapped by a trigger, or two stacked layers cross-faded by opacity. Animating a frozen `DropShadowEffect` is not possible; per-card unfrozen effects are costly (see Assumption A1).
- Double-click: `<UserControl.InputBindings><MouseBinding Gesture="LeftDoubleClick" Command="{Binding OpenCommand}"/></UserControl.InputBindings>`. `Button` and `Thumb` set `e.Handled = true` on left-button down (Thumb source: `OnMouseLeftButtonDown { … e.Handled = true; …}`), so a double-click on the card's own controls never reaches the card. The card root needs a non-null `Background` to be hit-testable.
- Shadow clipping: the list sits in a `ScrollViewer`; the `ItemsControl` needs an inner margin ≥ shadow extent (blur 40 + depth 12), otherwise shadows are cropped at the viewport edges.

### Pattern 7: ITEM PAGE host and Dashboard changes (items 5, DASH-03)
- `DashboardViewModel` gains: `bool IsMenuVisible` (observable), `DialogHost Dialogs`, `ShowItemPage(Guid)`, `CloseItemPage()`. The nav commands today are created as `new RelayCommand(() => Activate(current), () => current.IsEnabled)` [VERIFIED: DashboardViewModel.cs:31]; keep references and make CanExecute `current.IsEnabled && IsMenuVisible`, calling `NotifyCanExecuteChanged()` when the flag flips (DASH-03: menu and shortcuts hidden/disabled).
- `PageNavigator` (App.Services, singleton, concrete class): `OpenItem(Guid)` raises an event that `DashboardViewModel` handles. `CompositionRoot` passes the dashboard an `itemPageFactory` (`Func<Guid, ObservableObject>`: loads the ITEM with `ItemRepository.FindById`, builds `ItemPageViewModel`), keeping "page factories only in CompositionRoot". Only when `ready`.
- Opening: `ActivePage = itemPage; IsMenuVisible = false`. Keep the originating nav entry as the return target. Closing: `IsMenuVisible = true`, create a **fresh** BACKLOG page from the entry's factory (it re-reads LiteDB, so the new ITEM is first), bypassing `Activate`'s "already active" early return (`DashboardViewModel.cs:54`).
- `DashboardView.xaml`: bind the menu `ItemsControl.Visibility` to `IsMenuVisible` (Collapsed removes `Nav.*` from the UIA tree, which makes the smoke assertion easy) and add `DataTemplate DataType="{x:Type vm:ItemPageViewModel}"`.
- `ItemPageViewModel`: `Title`, `Description` (read-only), `CloseCommand` calling the dashboard's close through a delegate given by the factory (not `IServiceProvider`). `EditItem.Close` (circular "×", `Esc` when no dialog is open) is a window-level proxy: CanExecute = `ActivePage is ItemPageViewModel && !Dialogs.IsOpen`.
- Return of scroll position to the BACKLOG after closing the ITEM PAGE is not specified; a fresh page starts at the top (Open Question 6).

### Pattern 8: Drag to reorder with `Thumb` (item 1, D-12/D-13)
**Why `Thumb`:** it takes mouse capture on left-button-down, raises `DragStarted`/`DragDelta`/`DragCompleted`, cancels itself when capture is lost (class handler `OnLostMouseCapture` → `CancelDrag()`), and `CancelDrag()` raises `DragCompleted(..., canceled: true)`. Its `Focusable` is false by default, so it never takes keyboard focus [VERIFIED: dotnet/wpf `Thumb.cs`; the spike also printed `focusable=False`].
**Recipe (all in one `CardReorderController` class, attached from `BacklogPageView.xaml.cs`; no logic in the VM):**
1. `DragStarted`: record source card VM and index; set `Mouse.OverrideCursor = Cursors.SizeAll`; dim the source container (`Opacity` token `Opacity.Muted` or similar); create a `DragAdorner` on the **ScrollViewer** (viewport coordinates) that draws (a) a `VisualBrush` of the card at 0.6 opacity at `pointer.Y − grabOffset` and (b) the 2-DIP accent insertion line; start a `DispatcherTimer` (≈16-30 ms); subscribe `Window.PreviewKeyDown` (Esc → `thumb.CancelDrag()`, `Handled = true`).
2. `DragDelta` and each timer tick: read `Mouse.GetPosition(scrollViewer)` (works while captured, and also when the mouse is still, which `DragDelta` does not report), compute `slot = InsertionSlot.Compute(cardTopsAndHeights, pointerY, sourceIndex)`, update the line Y, and auto-scroll when within an edge band (new token, e.g. `Space.5` = 40 DIPs) by `ScrollViewer.ScrollToVerticalOffset(offset ± step)` where step grows with proximity.
3. `DragCompleted(canceled: false)`: invoke `MoveItemCommand` with `(itemId, targetIndex)`; same slot or `canceled: true` → nothing, **no history step**. Always, in `finally`: stop the timer, remove the adorner, restore opacity and `Mouse.OverrideCursor`, unsubscribe the key hook. Also stop on `Unloaded`.
**Pure maths (unit tested with numbers, no WPF):** slot = number of cards whose vertical midpoint is above the pointer (0..N); `targetIndex = slot > sourceIndex ? slot − 1 : slot`; no-op when `targetIndex == sourceIndex` (equivalently slot == source or source+1); line Y = top of card `slot` minus half the 16-DIP gap, or the bottom of the last card for slot N. `AutoScrollStep(pointerY, viewportHeight, band, maxStep)` is also pure.
**Layout choice:** use the default non-virtualizing `StackPanel` inside a `ScrollViewer` (pixel scroll). Virtualization would unrealize off-screen cards, which breaks both the slot computation and reveal-after-undo; a personal BACKLOG of a few hundred cards is fine.
**Testability:** `BacklogService.MoveItem(id, targetIndex)` and the VM `MoveItemCommand` take a plain target index (spec: "zero-based index the ITEM occupies in the resulting list", out of range 0…N−1 rejected, ordering unchanged, `system-use-cases.md` Manual Ordering 1a), so everything but pointer capture is covered by unit tests. The controller takes a `Func<Point> pointer` (default `() => Mouse.GetPosition(scrollViewer)`) so a view test can raise `Thumb.DragStartedEvent`/`DragDeltaEvent`/`DragCompletedEvent` itself with scripted positions in the in-process host (Pattern 11).
**What UI Automation can and cannot do:** UIA has no drag pattern. The smoke script can find `Card.Grip` (a `Thumb`, UIA control type Thumb [VERIFIED: spike `ThumbAutomationPeer type=Thumb`]) and read its `BoundingRectangle`, but a real drag needs injected mouse input (`SetCursorPos` + `mouse_event`/`SendInput` with several intermediate moves and short sleeps, as the existing `WinCapture` `Add-Type` pattern does for P/Invoke). The script must call `SetProcessDPIAware()` (the app is `PerMonitorV2`, `app.manifest`) before reading UIA rectangles, or coordinates will not match at 125/150/200% scaling [ASSUMED]. Treat this as one interactive scenario (`Reorder`), separate from the headless-safe ones, and cover the logic by the unit and view tests.

### Pattern 9: Window-level shortcuts and suppression (item 2)
**Verified behaviour:** for a non-routed `ICommand` the input pipeline calls `command.Execute` only if `CanExecute`, but then sets `inputEventArgs.Handled = !continueRouting` regardless [VERIFIED: dotnet/wpf `CommandManager.TranslateInput`, source comment: "If we mapped an input event to a command, we should always handle the input event - regardless of whether the command was executed or not"]; a spike in the test host confirmed `handled=True` for a `KeyBinding` to a disabled `RelayCommand`. Consequences:
- A disabled window-level binding **swallows** the key. That is exactly what is wanted for `Ctrl+N`/`Ctrl+Z`/`Ctrl+Y`/`Esc` while a dialog is open or the page does not apply, but it means no window-level binding may be added for a key that some inner control needs when the command is disabled.
- A focused `TextBox` handles `Ctrl+Z` itself first (its class binding is earlier in the bubble route), so native text undo still works inside the capture dialog; if the box has nothing to undo, the key reaches the window and is swallowed harmlessly.
- Gate every proxy command with `!DialogHost.IsOpen`, and `Undo`/`Redo`/`CreateItem` additionally with the active page (Undo/Redo: not the ITEM PAGE; CreateItem: `ActivePage is BacklogPageViewModel`); raise `NotifyCanExecuteChanged` when `IsOpen` or `ActivePage` changes.
- Bind at the **window**, not in the page view: after a dialog closes, or after an Archive removes the focused card, `Keyboard.FocusedElement` can be null and page-level bindings are no longer in the key route.
**`ActionKeyBindings` must change:** `Create(commands)` today iterates `ActionRegistry.All` and throws for any action without a command [VERIFIED: ActionKeyBindings.cs:12-17]; the new registry rows include dialog-scoped and trigger-only actions. Give the registry a `WindowLevel` subset (Dashboard ×3, `Undo`, `Redo`, `Backlog.CreateItem`, `EditItem.Close`) and make `Create(IEnumerable<ActionDefinition>, commands)` bind only those. `ParseGesture` cannot parse `Esc`: `Enum.Parse<Key>("Esc")` fails because the member is `Key.Escape`; add an explicit mapping (the digit mapping at `ActionKeyBindings.cs:45-47` is the model). `Enter` parses as is. Dialog-scoped `Enter`/`Esc` are bound on the dialog elements, not on the window.
**Registry rows to add (ids and shortcuts must equal `ui-ux-specs.md` §2.1/§2.3/§2.4; `ActionRegistryConformanceTests` enforces equality of ids and the backticked shortcut tokens):** `Undo` (`Ctrl+Z`), `Redo` (`Ctrl+Y`, `Ctrl+Shift+Z`), `Backlog.CreateItem` (`Ctrl+N`), `Backlog.CreateItem:Confirm` (`Enter`), `Backlog.CreateItem:Cancel` (`Esc`), `Backlog.OpenEditItem`, `Backlog.ApplyDefaultOrder`, `Backlog.MoveItem`, `Backlog.ToggleStatus`, `Backlog.ArchiveOrDelete`, `:Archive`, `:Delete`, `Backlog.ArchiveOrDelete:Cancel` (`Esc`), `EditItem.Close` (`Esc`). The test `Shortcuts_AreUniqueWithinASurface` compares `Surface + "|" + shortcut` [VERIFIED: ActionRegistryConformanceTests.cs:140-149], and `Esc` appears for two dialogs and `Enter` once: give dialog-scoped actions distinct `Surface` strings (for example `Backlog.CaptureDialog`, `Backlog.ArchiveDialog`, `EditItem`), which keeps the test green without touching the spec.

### Pattern 10: Icons (item 6)
Names confirmed in `src/24/outline/` of tag v2.2.0 [VERIFIED: GitHub API git tree of `tailwindlabs/heroicons` tag v2.2.0]: `plus`, `arrow-uturn-left` (Undo), `arrow-uturn-right` (Redo), `bars-arrow-down` (sort; also `arrows-up-down`), `calendar` and `calendar-days`, `archive-box` (already `Icon.Archive`), `check`, `check-circle`, `x-mark` (already `Icon.Close`), `clock`, `bell` (Reminder pill), `play-circle`, `ellipsis-horizontal-circle`. There is no plain circle. Suggested keys: `Icon.Plus`, `Icon.Undo`, `Icon.Redo`, `Icon.Sort`, `Icon.Calendar`, `Icon.Bell`, `Icon.StatusOpen`, `Icon.StatusScheduled`, `Icon.Grip`. Status pair (discretion): SCHEDULED = `clock`; OPEN = a neutral "ready" glyph such as `play-circle` or `ellipsis-horizontal-circle` (`check-circle` reads as "done" and could mislead next to Archive). Grip = custom geometry of six small circles (two columns × three rows inside the 24 box), for example arcs of radius 0.75 at x = 9 and 15, y = 6, 12, 18, stroked by `Style.Icon` (stroke 1.5 gives ≈3-DIP dots); verify visually. Obtain each `d` string from the pinned tag exactly as the README procedure describes (join the `d` attributes with one space). Update `Icons.README.md` (title says "Six outline icons" and the table) and record the grip as original work.

### Pattern 11: In-process WPF test host (testing; spike-verified)
The Phase 1 ignored tests assumed pack URIs fail in the test host. Verified this session: on **one dedicated STA thread** run `Application` creation + `Theme.xaml` merge + `Dispatcher.Run()`, and marshal each test body with `dispatcher.Invoke`. Then `new BacklogPageView()` constructs and lays out inside a `Window`; `box.Focus()` yields `IsKeyboardFocused = True`; `UIElementAutomationPeer.CreatePeerForElement(button)` returns a peer with the right `AutomationId` and an Invoke pattern. Do not call `Application.ResourceAssembly = …` (already set; the setter throws). Only one `Application` can exist per process, so all view tests must share that thread (`Support/WpfTestHost.cs`); the assembly already has `[assembly: DoNotParallelize]`. Keyboard-focus assertions need an interactive desktop session; mark them `TestCategory("Wpf")` so they can be filtered.

### Anti-Patterns to Avoid
- **`ObservableCollection.Clear()`/rebuild on every change:** loses scroll offset and containers (Pattern 4).
- **Page-level `KeyBinding`s for Ctrl+N/Z/Y:** not in the route when keyboard focus is null (Pattern 9).
- **`IsDefault`/`IsCancel` buttons for the overlay dialogs:** window-wide access-key routing, not scoped to the overlay.
- **Holding the dialog `await` inside `DataStore.InTransaction`:** LiteDB transactions are per thread; `DataStore` forbids `await` inside.
- **AutomationIds on `Border`/`Grid`/`StackPanel`:** no peer, so UIA never sees them.
- **A scrim colour token in `Tokens.xaml`:** breaks `Colors_MatchTheSpecPaletteExactly` and `Brushes_ReferenceTheirColorTokens_AndAreFrozen`.
- **Literal `Margin`/`Padding`/`CornerRadius`/`FontSize` in views:** `Views_AndStyles_HardcodeNoStyleValues` fails; add tokens (only `0` and `{…}` values pass).

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Drag threshold / capture / cancel on capture loss | Custom mouse state machine | `System.Windows.Controls.Primitives.Thumb` | Capture, `DragStarted/Delta/Completed`, `CancelDrag`, cancel on `LostMouseCapture` are built in |
| Stable multi-key sort | Manual merge/compare loops | `OrderBy` + `ThenBy` | Documented stable sort gives criterion 5 for free |
| Clock | Static `DateTime.Today` calls | `TimeProvider` (BCL) | Testable day boundaries without a package |
| Transaction handling | New `try/Begin/Commit` code | `DataStore.InTransaction` | Already handles nesting and rollback |
| Bounded undo stack | A second history type | Existing `ChangeHistory` (+ small peek/event additions) | Capacity, redo clearing and failure semantics already tested |
| Error notices | A new toast/dialog | `NotificationCenter.ShowError` | The single mechanism (DC-09); D-17 forbids toasts for success |
| Gesture parsing | Hand-written `KeyBinding`s in XAML | `ActionKeyBindings` generated from the registry | DC-10; conformance tests depend on it |
| Observable list diffing | Reset on every change | Small reconcile helper (≈25 lines) | The only part worth writing: it is what keeps scroll and drag containers alive |

**Key insight:** the whole phase is composition of existing seams. The only genuinely new algorithms are the insertion-slot maths, the list reconcile and the snapshot restore, each small and pure enough to test with plain numbers.

## Common Pitfalls

### Pitfall 1: A disabled `KeyBinding` still eats the key
**What goes wrong:** assuming a disabled command lets the key pass to the focused control. **Why:** `CommandManager.TranslateInput` sets `Handled` whenever a binding matched. **Avoid:** gate with CanExecute only for keys that should be swallowed; never bind `Enter` or arrow keys at the window. **Warning sign:** a `TextBox` loses a key only when a window binding exists for it.

### Pitfall 2: `Esc` is not a `System.Windows.Input.Key`
**What goes wrong:** `ActionKeyBindings.ParseGesture("Esc")` throws `ArgumentException` at window construction, so the app fails to start. **Avoid:** explicit `"Esc" → Key.Escape` mapping and a unit test over every shortcut string in the registry.

### Pitfall 3: Existing tests that encode "registry = three Dashboard actions"
`DashboardActions_AreRegistered` asserts `ActionRegistry.All` is equivalent to three ids; `ActionKeyBindingsTests.Dashboard()` builds a navigation entry for **every** registry action; `DashboardViewModelTests` indexes `viewModel.CommandsByActionId[a.Id]` for `ActionRegistry.All`; `MissingCommand_ThrowsNamingTheAction` and the 3-binding assertion depend on the old `Create(commands)` semantics. All four need rewriting against a `Dashboard` subset (Wave 0).

### Pitfall 4: Design-token tests pin the token file
13 colours exactly; one top-level `SolidColorBrush` per colour except Shadow; `Effect.Elevation` values; spacing tokens must be 4 or multiples of 8; `Radius.Card` 12-20; durations 150-200 ms; every `x:Key` unique across `Resources/`; every `{StaticResource}` must resolve; each `Styles/*.xaml` must define or merge what it uses (merge `Tokens.xaml` and `Icons.xaml`); `Theme.xaml` must list new dictionaries after the tokens. New styles go in new/extended `Styles/*.xaml` and are added to `Theme.xaml`; new numeric tokens (`Size.*`, `Effect.ElevationHover`) are allowed in `Tokens.xaml`.

### Pitfall 5: `IconTests` pins exactly six icons
`Icons_AreTheSixPhaseOneGeometries` uses `CollectionAssert.AreEquivalent(PhaseOneIcons, …)`; the README test requires every key in `Icons.README.md`, and the bounds test requires ≤ 24.5. Adding icons without updating the list fails the suite. Rename the test to the new set, keep the bounds check, update the README.

### Pitfall 6: Card shadows and performance in a scrolling list
Blur 40 / depth 12 shadows are clipped by the `ScrollViewer` viewport unless the list has an inner margin ≥ ~52 DIPs, and many shadowed cards can make scrolling and the drag ghost heavy. **Avoid:** inner margin; test with ≥ 200 seeded ITEMs during verification; fallback is a lighter card-specific effect token or `CacheMode="BitmapCache"` on cards (Assumption A1).

### Pitfall 7: Transient VM + singleton events = leak and ghost updates
See Pattern 4. **Warning sign:** a refresh runs for a page that is no longer displayed, or an error appears twice.

### Pitfall 8: Focus after the dialog closes and after an Archive
The invoking element (the card's Archive button, the card itself) may be gone. Without an explicit fallback `Keyboard.FocusedElement` is null; window-level shortcuts still work (that is why they are window-level), but Tab starts from the top. Restore to the previous element if `IsLoaded`, else the "New item" button.

### Pitfall 9: Double-click on controls vs card body
Use the bubbling `MouseBinding` on the card (not `PreviewMouseLeftButtonDown`, which sees the events the buttons would handle). Verify with a view test: a `MouseDown` with `ClickCount = 2` raised on a `TextBlock` inside the card invokes `OpenCommand`; the same on the Archive `Button` and on the `Thumb` does not.

### Pitfall 10: Scroll-into-view after Undo/Redo
A freshly inserted container does not exist until the next layout pass. Call `UpdateLayout()` on the `ItemsControl` or defer with `Dispatcher.BeginInvoke(DispatcherPriority.Loaded, …)`, then `ContainerFromItem(card)` → `BringIntoView()`. Run the highlight on the container's overlay element, not through a VM timer.

### Pitfall 11: `UpdateSourceTrigger`
`TextBox.Text` defaults to `LostFocus`: the Create button would stay disabled while typing and UIA `ValuePattern.SetValue` in the smoke script would not reach the VM before the click. Use `PropertyChanged` on the capture dialog fields.

### Pitfall 12: The disabled circular button looks enabled
`Style.IconButton.Circular` has no `IsEnabled` trigger [VERIFIED: Buttons.xaml:8-57]; D-15 needs disabled-and-muted (`Opacity.Muted` token exists). Add the trigger; set `ToolTipService.ShowOnDisabled="True"` only if a tooltip on a disabled Undo/Redo is wanted ("Nothing to undo").

### Pitfall 13: Composition root validation
`ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }` and the not-ready mode (no `LiteDatabase`): register `BacklogService`, `ItemRepository`, `DataStore`, the item-page factory only inside `if (ready)` and resolve them lazily in the factory lambdas; `ChangeHistory`, `DialogHost`, `PageNavigator`, `TimeProvider` can be registered in both modes. A throw while building the first page is reported to the USER as "data file damaged" by `App.OnStartup` (Phase 1 auditor note W3), so keep constructors free of work that can fail for non-store reasons.

### Pitfall 14: LiteDB specifics
Transactions are per thread: keep everything on the UI thread, synchronous. Materialize queries inside the transaction (`GetOrderedBacklog` already calls `.ToList()`). `Update` returns `false` for a missing id: treat it as an error in restore code. `Guid` ids are stored natively; the ordering document is a `List<Guid>`. Titles/Descriptions are stored exactly as written (`TrimWhitespace = false`, `StoreMapper.cs`): validate with `string.IsNullOrWhiteSpace` but store what was entered, per "Title and Description as entered" (Create New ITEM step 4).

## Code Examples

### Reconcile an `ObservableCollection` without resetting it
```csharp
// Pattern 4. Keeps containers and scroll offset; Move/Insert/Remove only where needed.
static void Reconcile(ObservableCollection<BacklogCardViewModel> cards, IReadOnlyList<Item> target, Func<Item, BacklogCardViewModel> make)
{
    var ids = target.Select(i => i.Id).ToHashSet();
    for (var i = cards.Count - 1; i >= 0; i--)
        if (!ids.Contains(cards[i].Id)) cards.RemoveAt(i);

    for (var i = 0; i < target.Count; i++)
    {
        var item = target[i];
        if (i < cards.Count && cards[i].Id == item.Id) { cards[i].Update(item); continue; }
        var from = IndexOf(cards, item.Id, startAt: i + 1);
        if (from >= 0) { cards.Move(from, i); cards[i].Update(item); }
        else cards.Insert(i, make(item));
    }
}
```

### Pure insertion-slot function (Pattern 8)
```csharp
public static (int Slot, int TargetIndex) Compute(IReadOnlyList<(double Top, double Height)> cards, double pointerY, int sourceIndex)
{
    var slot = 0;
    while (slot < cards.Count && pointerY > cards[slot].Top + cards[slot].Height / 2) slot++;
    var target = slot > sourceIndex ? slot - 1 : slot;   // index in the resulting list
    return (slot, target);                                // target == sourceIndex means "no-op, no history step"
}
```

### Window-level proxy with gating (Pattern 9)
```csharp
// In DashboardViewModel: proxy commands keyed by registry id; keys are swallowed when CanExecute is false (verified).
undo = new RelayCommand(() => history.Undo(), () => !Dialogs.IsOpen && !IsItemPageOpen && history.CanUndo);
Dialogs.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(DialogHost.IsOpen)) RefreshCommandStates(); };
```

### Dialog host skeleton (Pattern 2)
```csharp
public sealed partial class DialogHost : ObservableObject
{
    [ObservableProperty] public partial DialogViewModel? Current { get; private set; }
    public bool IsOpen => Current is not null;

    public Task<T?> ShowAsync<T>(DialogViewModel<T> dialog)
    {
        var tcs = new TaskCompletionSource<T?>();       // no RunContinuationsAsynchronously: tests continue inline
        dialog.Attach(result => { Current = null; OnPropertyChanged(nameof(IsOpen)); tcs.TrySetResult(result); });
        Current = dialog; OnPropertyChanged(nameof(IsOpen));
        return tcs.Task;
    }
}
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| "Pack URIs unavailable in the test host" (Phase 1 note, two `[Ignore]`d tests) | A real `Application` on a dedicated STA dispatcher thread with `Theme.xaml` merged | Verified this session | View-level tests are possible; the two ignored tests can be revived (optional, not a Phase 2 requirement) |
| Own clock interface | `TimeProvider` | .NET 8 | No package, subclassable in tests |

**Deprecated/outdated:** none relevant.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | Many cards with the 40-blur `DropShadowEffect` stay smooth to scroll and drag; a swapped frozen hover effect is acceptable for "lift the shadow slightly, 150 ms ease" | Pattern 6, Pitfall 6 | Sluggish list; fallback is a lighter effect token or bitmap cache (USER-visible styling change within D-01/D-07 latitude) |
| A2 | `TextTrimming=CharacterEllipsis` + `TextWrapping=Wrap` + `MaxHeight = 2 × LineHeight` shows an ellipsis on the second line | Pattern 6 | Description clipped without ellipsis; fix with a converter that truncates, or a custom trimming helper |
| A3 | The PowerShell smoke process must be DPI-aware (`SetProcessDPIAware`) for UIA rectangles to match injected mouse coordinates at non-100% scaling | Pattern 8 | Drag scenario misses its target at 125/150%; trivial script fix |
| A4 | `Mouse.OverrideCursor` shows the move cursor for the whole drag, including over other elements | Pattern 8 | Cursor flicker only; cosmetic |
| A5 | `SendKeys` after `SetForegroundWindow` is reliable enough for `Ctrl+N`, `Esc`, `Ctrl+Z` in the smoke scenarios | Validation | Flaky scenarios; fall back to in-process view tests for key routing |
| A6 | UIA `FindAll(Descendants)` over `UserControl` cards inside an `ItemsControl` returns cards in visual order | Validation | Order assertions in the persistence smoke fail; read `BoundingRectangle.Top` and sort |
| A7 | Keyboard-focus assertions work in the in-process host on the USER's interactive machine but not in a non-interactive CI session | Pattern 11 | Focus tests need a category filter; only an issue if CI is introduced |
| A8 | Pasting multi-line text into the single-line Title/Description TextBox does not insert line breaks (or the card tolerates them via `NoWrap`) | Pitfall 14 | Odd stored value; add a newline-to-space normalisation at Create |

## Open Questions

1. **Where do `Ctrl+Z` / `Ctrl+Y` apply in Phase 2: BACKLOG only, or also the ARCHIVE and SETTINGS pages?**
   - What we know: `APP-05` and `system-use-cases.md` *Undo Last Change* preconditions name the BACKLOG, ARCHIVE and SETTINGS pages; `ui-ux-specs.md` §2.1 says the circular buttons are "shown on every page where a history applies"; CONTEXT D-15 only places them on the BACKLOG header; the ARCHIVE and SETTINGS pages have no undoable action until Phases 4 and 6.
   - What's unclear: whether the shortcut should act on a BACKLOG change while the SETTINGS page is shown (the data is restored and the BACKLOG shows it on next visit).
   - Recommendation: bind the shortcuts at window level so they work on all three pages (the history is shared, and the spec lists all three), add buttons only to the BACKLOG header now, and let Phases 4/6 add buttons to their pages. USER to confirm.

2. **Does "Default order" create a history step when the sequence does not change?**
   - What we know: D-13 makes a same-position drop a no-op without a step; the use case says nothing about an already-sorted BACKLOG.
   - Recommendation: no write and no step when the resulting sequence equals the current one, so Undo never appears to do nothing. USER to confirm.

3. **Delete of an ITEM that already carries LINKs to managed files (BKLG-08 is Phase 5).** Phase 2 cannot create LINKs, so no Phase 2 path produces such an ITEM. Recommendation: implement only 3a.1 and note in the service that Phase 5 adds the managed-files branch; no guard code now.

4. **Status icon choice for OPEN** (Pattern 10). Discretion; recommend `clock` for SCHEDULED and `play-circle` or `ellipsis-horizontal-circle` for OPEN. Needs a quick visual decision during execution.

5. **Expiry after midnight while the app stays open.** Recommendation: evaluate "expired" when the page is built or refreshed; no timer in Phase 2. A card may show stale expiry until the next refresh; acceptable unless the USER wants a rollover refresh.

6. **Scroll position on returning from the ITEM PAGE.** A fresh BACKLOG page starts at the top. Spec is silent. Recommendation: accept in Phase 2 (a fresh page re-reads persisted data, the simplest correct behaviour); revisit if it annoys in UAT.

7. **Spec observation, not a conflict:** `ui-ux-specs.md` §2 says a shortcut "MUST be unique within its surface", while `Backlog.CreateItem:Cancel` and `Backlog.ArchiveOrDelete:Cancel` both use `Esc` on the "Backlog" prefix. They are never active together (two modal dialogs), so the registry resolves it with dialog-specific `Surface` values (Pattern 9). No spec change requested.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | build, tests | ✓ | 10.0.403 (`global.json` 10.0.100, `latestFeature`) [VERIFIED: `dotnet --version`] | — |
| `scripts/verify.ps1` (build + test) | all automated checks | ✓ | baseline `VERIFY PASSED` (118 passed, 2 ignored) [VERIFIED: run this session] | — |
| Windows PowerShell 5.1 (`powershell.exe`) | verify, publish, smoke | ✓ (verify ran through it) | — | — |
| Interactive desktop session | smoke scenarios, keyboard-focus view tests | ✓ on the dev machine [ASSUMED: Phase 1 smoke ran] | — | Skip focus/drag scenarios and run UAT by hand |
| `artifacts/publish/win-x64` | smoke | ✓ but stale | re-run `scripts/publish.ps1` before smoke | — |
| LiteDB, YamlDotNet, Toolkit, DI packages | build | ✓ pinned | see Standard Stack | — |
| Network | package restore | not needed (no new packages) | — | — |

**Missing dependencies with no fallback:** none. **With fallback:** interactive desktop (see above).

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | MSTest 4.5.2, `[TestMethod]` / `[STATestMethod]`, categories `Unit` and `Wpf`, assembly-wide `[assembly: DoNotParallelize]` |
| Config file | `tests/Todo2026.Tests/Todo2026.Tests.csproj` (UseWPF, `System.IO` must be imported explicitly), `MSTestSettings.cs` |
| Quick run command | `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "TestCategory=Unit"` (add `--filter "FullyQualifiedName~BacklogService"` for one class) |
| Full suite command | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` (build with warnings as errors, then all tests) |
| UI smoke | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/publish.ps1`, then `… -File scripts/smoke-phase1.ps1 -Scenario <Name>` or `All` (UIA, published exe, interactive desktop) |

### Phase Requirements → Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| BKLG-01 | Cards listed in persisted order; Status as background; empty areas collapse; expiry pill from injected date | unit (VM, reconcile) + in-process view (template/triggers) | `dotnet test … --filter "FullyQualifiedName~BacklogPageViewModelTests|BacklogCardViewTests"` | ❌ Wave 0 (VM test exists but must be rewritten) |
| BKLG-01 | After relaunch the same cards in the same order | smoke `Persistence` | `smoke-phase1.ps1 -Scenario Persistence` | ❌ Wave 0 |
| BKLG-03 | Create inserts first, OPEN, Medium, dates = today, in one transaction; opens ITEM PAGE | unit (service + VM + dialog VM) | `--filter "FullyQualifiedName~BacklogServiceTests|CaptureItemDialogViewModelTests"` | ❌ Wave 0 |
| BKLG-03 | Ctrl+N or button, dialog, ITEM PAGE shown, menu gone | smoke `CreateItem` | `-Scenario CreateItem` | ❌ Wave 0 |
| BKLG-04 | Blank/whitespace Title cannot confirm; Cancel/Esc/dismiss creates nothing | unit | `--filter "FullyQualifiedName~CaptureItemDialogViewModelTests"` | ❌ Wave 0 |
| BKLG-05 | Toggle flips Status, ordering untouched, undoable | unit | `--filter "FullyQualifiedName~BacklogServiceTests"` | ❌ Wave 0 |
| BKLG-06 | Archive sets Status/ArchivedDate, removes from list, others keep order; Cancel changes nothing | unit + smoke `ArchiveDelete` | same + `-Scenario ArchiveDelete` | ❌ Wave 0 |
| BKLG-07 | Delete removes record and id, no extra confirmation, clears history | unit + smoke `ArchiveDelete` | same | ❌ Wave 0 |
| BKLG-09 | Five-criteria stable sort with expired Deadline/Reminder at today/earlier; skip when unchanged | unit (table-driven, fixed `TimeProvider`) | `--filter "FullyQualifiedName~DefaultOrderingTests"` | ❌ Wave 0 |
| BKLG-09 | Button reorders; survives restart | smoke `Ordering` | `-Scenario Ordering` | ❌ Wave 0 |
| BKLG-10 | `MoveItem(id, target)` semantics, range 0…N-1 rejected, same index no step | unit | `--filter "FullyQualifiedName~BacklogServiceTests"` | ❌ Wave 0 |
| BKLG-10 | Slot maths and auto-scroll step | unit (pure) | `--filter "FullyQualifiedName~InsertionSlotTests"` | ❌ Wave 0 |
| BKLG-10 | Thumb event sequence → command; Esc cancels with no change | in-process view test with scripted pointer | `--filter "FullyQualifiedName~CardReorderControllerTests"` | ❌ Wave 0 |
| BKLG-10 | Real mouse drag persists across restart | smoke `Reorder` (interactive, injected mouse, DPI-aware) | `-Scenario Reorder` | ❌ Wave 0 |
| BKLG-16 | Double-click on body opens; on Archive button/Thumb does not | in-process view test | `--filter "FullyQualifiedName~BacklogCardViewTests"` | ❌ Wave 0 |
| BKLG-17 | Ctrl+N bound; Enter confirms only when valid; Esc cancels; keys suppressed while dialog open | unit (`ActionKeyBindings`, VM gating) + in-process view + smoke `CreateItem` | `--filter "FullyQualifiedName~ActionKeyBindingsTests|DialogOverlayTests|DashboardViewModelTests"` | ✅ file exists, ❌ new tests |
| DASH-03 | Menu hidden and Ctrl+1..3 disabled while ITEM PAGE open; Close returns | unit + smoke `CreateItem` (`Nav.*` absent) | `--filter "FullyQualifiedName~DashboardViewModelTests"` | ✅ file exists, ❌ new tests |
| APP-05, APP-06 | Undo/Redo for create, toggle, archive, default order, move; ≥ 20 steps; buttons disabled when empty; tooltips | unit + smoke `UndoRedo` | `--filter "FullyQualifiedName~BacklogServiceTests|SessionHistoryCommandsTests|ChangeHistoryTests"` | ✅ ChangeHistoryTests, ❌ others |
| APP-07 | Delete empties history; history empty at start; not persisted | unit | `--filter "FullyQualifiedName~BacklogServiceTests"` | ❌ Wave 0 |
| APP-08 | Failed persist in Undo/Redo: DB unchanged (store snapshot), stacks unchanged, error notice shown | unit with failure injected by deleting the record behind the service | `--filter "FullyQualifiedName~BacklogServiceTests|SessionHistoryCommandsTests"` | ❌ Wave 0 |
| STORE-05 | Delete only via dialog's Delete choice; Cancel/Esc deletes nothing; no other path calls `Delete` | unit (VM + service) + code search assertion in `ArchitectureTests` | `--filter "FullyQualifiedName~BacklogPageViewModelTests|ArchitectureTests"` | ✅ ArchitectureTests exists |
| UI-06 (cross-cutting) | New registry rows equal the spec, shortcuts parse, surfaces unique | unit | `--filter "FullyQualifiedName~ActionRegistryConformanceTests"` | ✅ exists, must be updated |

### Sampling Rate
- **Per task commit:** `dotnet test … --filter "TestCategory=Unit"` (seconds) plus the touched class filter.
- **Per wave merge:** `scripts/verify.ps1` (full suite, warnings as errors).
- **Phase gate:** `verify.ps1` green, `publish.ps1` green, then `smoke-phase1.ps1 -Scenario All` including the new scenarios, then manual UAT for scaling at 100/150/200% (CONTEXT) and a 200-card scroll/drag feel check.

### Wave 0 Gaps
- [ ] `tests/Todo2026.Tests/Support/WpfTestHost.cs`: dedicated STA dispatcher thread, `Application` + `Theme.xaml`, `Run(Action)` helper (Pattern 11).
- [ ] `Support/FixedTimeProvider.cs` (subclass of `TimeProvider`).
- [ ] New test classes: `BacklogServiceTests`, `DefaultOrderingTests`, `InsertionSlotTests`, `CaptureItemDialogViewModelTests`, `ArchiveDeleteDialogViewModelTests`, `DialogHostTests`, `SessionHistoryCommandsTests`, `ItemPageViewModelTests`, `BacklogCardViewTests` / `DialogOverlayTests` / `CardReorderControllerTests` (use the host).
- [ ] Extend: `ChangeHistoryTests` (peek descriptions, `Applied`), `DashboardViewModelTests` (menu hidden, ITEM PAGE open/close, gating), `ActionKeyBindingsTests` (Esc, window-level subset), `ActionRegistryConformanceTests` (new ids, replace "three Dashboard actions" assumption), `IconTests` (new key set), `StoreRoundTripTests` or `TransactionTests` (Delete).
- [ ] Rewrite `BacklogPageViewModelTests` for the new constructor and observable collection; keep the "empty store creates no ordering document" assertion.
- [ ] `scripts/smoke-phase1.ps1`: helpers (invoke, set text via `ValuePattern`, `SendKeys`, element-by-name, `SetProcessDPIAware`, mouse drag) and scenarios `CreateItem`, `ArchiveDelete`, `Ordering`, `Reorder`, `UndoRedo`, `Persistence`. Items must be created through the UI (there is no seeding hook). Cards are `UserControl`s identified by `Backlog.Card` + Name.
- [ ] Framework install: none.

## Security Domain

`security_enforcement` is enabled (absent = enabled; `security_asvs_level: 1`).

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no | single-user offline app (arch §1.6) |
| V3 Session Management | no | — |
| V4 Access Control | no | Windows file permissions only |
| V5 Input Validation | yes | Title/Description are plain text rendered through `TextBlock.Text` (no markup parsing); blank check with `string.IsNullOrWhiteSpace`; storage through LiteDB typed API (no query strings built from input) |
| V6 Cryptography | no | none used |
| V7 Error Handling | yes | failures shown with `StoreFailure.Describe` texts; no stack traces in notices; Phase 1 accepted risk AR-4 (raw `Exception.Message` in the global handler) is untouched unless `App.xaml.cs` is edited |
| V10 Malicious code / integrity | yes | transactional writes (STORE-02), explicit-choice deletion (STORE-05) |

### Known Threat Patterns for WPF + LiteDB desktop

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Accidental or silent data loss (Delete, or a failed Undo half-applied) | Tampering | Delete only via the dialog's Delete choice; snapshot steps applied in one `InTransaction`; step moves only after success |
| Oversized pasted Title/Description exhausting memory or exceeding the LiteDB document limit | Denial of service | A LiteDB failure is a failed persist: rolled back, notice shown; do not add a length cap without a spec decision |
| Keyboard shortcut firing behind a modal dialog | Tampering | CanExecute gate `!DialogHost.IsOpen`, scrim blocks the mouse, focus cycles inside the panel |
| Error notice leaking internals | Information disclosure | Use `StoreFailure.Describe` plain texts for new notices |

## Sources

### Primary (HIGH confidence)
- Repository code read this session: `src/Todo2026.Core/{History,Storage,Domain,Actions}`, `src/Todo2026.App/**`, `tests/Todo2026.Tests/**`, `scripts/*.ps1`, `Directory.Packages.props`, `global.json`.
- `.specs/` documents (system-use-cases.md §1 Undo/Redo and §2 BACKLOG PAGE; ui-ux-specs.md §1, §2.1-§2.4; entity-model.md §2.1, §2.4, §3-§4; architectural-decisions.md §1.2-§1.4, §1.7).
- dotnet/wpf source: `Thumb.cs` (capture, `CancelDrag`, `Focusable=false`, `OnLostMouseCapture`) and `CommandManager.cs` `TranslateInput` (handled regardless of CanExecute), fetched from raw.githubusercontent.com `dotnet/wpf main`.
- Heroicons: `tailwindlabs/heroicons` git tree at tag `v2.2.0` via the GitHub API (names under `src/24/outline/`).
- Spikes run in the repo's test host this session (files removed afterwards, working tree clean): theme + view construction on a dedicated STA thread, focus and UIA peers, disabled-`KeyBinding` handled flag, `Border` has no automation peer, `Thumb` peer and `Focusable`.
- learn.microsoft.com: `TimeProvider.GetLocalNow`, `Enumerable.OrderBy` (stable sort).

### Secondary (MEDIUM confidence)
- none

### Tertiary (LOW confidence)
- Visual and performance behaviour of shadows, two-line trimming, DPI handling for injected mouse input (Assumptions A1-A4, marked `[ASSUMED]`).

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH, nothing new; pins read from the repo.
- Architecture: HIGH for service/history/dialog/keyboard design (grounded in the existing seams and verified behaviours); MEDIUM for the drag controller details until exercised.
- Pitfalls: HIGH for the verified ones (key swallowing, `Esc` parse, no peer on `Border`, pinned tests); MEDIUM for visual ones.
- Validation: HIGH on commands and existing tests; MEDIUM on smoke-driven drag.

**Research date:** 2026-11-11
**Valid until:** 2026-12-11 (stable stack; the repo may change under the phase, re-read the touched files if Phase 1 follow-ups land first)
