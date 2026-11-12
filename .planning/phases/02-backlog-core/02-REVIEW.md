---
phase: 02-backlog-core
reviewed: 2026-11-12T00:00:00Z
depth: standard
files_reviewed: 82
files_reviewed_list:
  - src/Todo2026.App/CompositionRoot.cs
  - src/Todo2026.App/Resources/Icons.README.md
  - src/Todo2026.App/Resources/Styles/Buttons.xaml
  - src/Todo2026.App/Resources/Styles/Card.xaml
  - src/Todo2026.App/Resources/Styles/Dialog.xaml
  - src/Todo2026.App/Resources/Styles/Icon.xaml
  - src/Todo2026.App/Resources/Styles/Inputs.xaml
  - src/Todo2026.App/Resources/Theme.xaml
  - src/Todo2026.App/Resources/Tokens/Icons.xaml
  - src/Todo2026.App/Resources/Tokens/Tokens.xaml
  - src/Todo2026.App/Services/ActionKeyBindings.cs
  - src/Todo2026.App/Services/DialogHost.cs
  - src/Todo2026.App/Services/PageNavigator.cs
  - src/Todo2026.App/Services/SessionHistoryCommands.cs
  - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
  - src/Todo2026.App/ViewModels/BacklogCardViewModel.cs
  - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
  - src/Todo2026.App/ViewModels/DashboardViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/ArchiveDeleteDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/CaptureItemDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/DialogViewModel.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
  - src/Todo2026.App/ViewModels/SettingsPageViewModel.cs
  - src/Todo2026.App/Views/ArchivePageView.xaml
  - src/Todo2026.App/Views/BacklogCardView.xaml
  - src/Todo2026.App/Views/BacklogCardView.xaml.cs
  - src/Todo2026.App/Views/BacklogPageView.xaml
  - src/Todo2026.App/Views/BacklogPageView.xaml.cs
  - src/Todo2026.App/Views/DashboardView.xaml
  - src/Todo2026.App/Views/DialogOverlay.xaml
  - src/Todo2026.App/Views/DialogOverlay.xaml.cs
  - src/Todo2026.App/Views/Dialogs/ArchiveDeleteDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/ArchiveDeleteDialogView.xaml.cs
  - src/Todo2026.App/Views/Dialogs/CaptureItemDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/CaptureItemDialogView.xaml.cs
  - src/Todo2026.App/Views/HistoryButtonsView.xaml
  - src/Todo2026.App/Views/HistoryButtonsView.xaml.cs
  - src/Todo2026.App/Views/ItemPageView.xaml
  - src/Todo2026.App/Views/ItemPageView.xaml.cs
  - src/Todo2026.App/Views/MainWindow.xaml.cs
  - src/Todo2026.App/Views/Reorder/CardReorderController.cs
  - src/Todo2026.App/Views/Reorder/DragAdorner.cs
  - src/Todo2026.App/Views/Reorder/InsertionSlot.cs
  - src/Todo2026.App/Views/SettingsPageView.xaml
  - src/Todo2026.Core/Actions/ActionRegistry.cs
  - src/Todo2026.Core/Backlog/BacklogService.cs
  - src/Todo2026.Core/Backlog/BacklogSnapshot.cs
  - src/Todo2026.Core/Backlog/DefaultOrdering.cs
  - src/Todo2026.Core/Backlog/Expiry.cs
  - src/Todo2026.Core/Domain/Item.cs
  - src/Todo2026.Core/History/ChangeHistory.cs
  - src/Todo2026.Core/History/HistoryStep.cs
  - src/Todo2026.Core/Storage/ItemRepository.cs
  - tests/Todo2026.Tests/ActionKeyBindingsTests.cs
  - tests/Todo2026.Tests/ActionRegistryConformanceTests.cs
  - tests/Todo2026.Tests/ArchitectureTests.cs
  - tests/Todo2026.Tests/ArchiveDeleteDialogViewModelTests.cs
  - tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs
  - tests/Todo2026.Tests/BacklogCardViewModelTests.cs
  - tests/Todo2026.Tests/BacklogCardViewTests.cs
  - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
  - tests/Todo2026.Tests/BacklogPageViewTests.cs
  - tests/Todo2026.Tests/BacklogServiceTests.cs
  - tests/Todo2026.Tests/CaptureItemDialogViewModelTests.cs
  - tests/Todo2026.Tests/CardReorderControllerTests.cs
  - tests/Todo2026.Tests/ChangeHistoryTests.cs
  - tests/Todo2026.Tests/CompositionRootTests.cs
  - tests/Todo2026.Tests/CreateItemFlowTests.cs
  - tests/Todo2026.Tests/DashboardViewModelTests.cs
  - tests/Todo2026.Tests/DefaultOrderFlowTests.cs
  - tests/Todo2026.Tests/DefaultOrderingTests.cs
  - tests/Todo2026.Tests/DialogHostTests.cs
  - tests/Todo2026.Tests/DialogOverlayTests.cs
  - tests/Todo2026.Tests/ExpiryTests.cs
  - tests/Todo2026.Tests/HistoryButtonsViewTests.cs
  - tests/Todo2026.Tests/IconTests.cs
  - tests/Todo2026.Tests/InsertionSlotTests.cs
  - tests/Todo2026.Tests/ItemPageViewModelTests.cs
  - tests/Todo2026.Tests/KeyboardFlowTests.cs
  - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs
  - tests/Todo2026.Tests/StoreRoundTripTests.cs
  - tests/Todo2026.Tests/Support/BacklogFixture.cs
  - tests/Todo2026.Tests/Support/FixedTimeProvider.cs
  - tests/Todo2026.Tests/Support/MainWindowHost.cs
  - tests/Todo2026.Tests/Support/WpfTestHost.cs
  - tests/Todo2026.Tests/UndoRedoFlowTests.cs
findings:
  critical: 0
  warning: 5
  info: 5
  total: 10
  necessity: 0
status: issues_found
---

# Phase 02: Code Review Report

**Reviewed:** 2026-11-12
**Depth:** standard
**Files Reviewed:** 82
**Status:** issues_found

## Summary

Production code under `src/` was read in full (Core services, history, repositories, view models, views, XAML styles, reorder controller). Test files were sampled: `ChangeHistoryTests`, `CardReorderControllerTests`, `ArchitectureTests`, the Wpf support classes, and the time-polling parts of `BacklogCardViewTests`. The rest was grepped for flaky or vacuous patterns. No test results or builds were run. The XAML resource keys the code looks up (`Opacity.Dragged`, `Size.AutoScrollBand`, `Style.Input.ReadOnly`, and others) were checked and exist.

The core data-integrity design holds up. Every `BacklogService` write goes through one `DataStore.InTransaction`. The nested `Restore` joins the outer transaction (`DataStore` documents this and LiteDB `BeginTrans` returns false when nested). The history step is pushed only after the commit. `ChangeHistory` moves a step only after its delegate returned. `DeletePermanently` clears the history only after the commit. `ToggleStatus` correctly leaves `LastModifiedDate` alone, as entity-model §2.1 says. The default-ordering criteria match the use case. I found no data-loss or security defect.

The remaining issues are in failure and edge-case handling around the transactions:
- subscription lifetime in the page view model
- misreported errors on the Undo/Redo path
- the drag controller's cleanup guarantee (the guarantee that every exit path restores everything it changed)
- a drag that continues while the list changes underneath it

## Warnings

### WR-01: BacklogPageViewModel subscribes to the singleton history before its first Refresh

**File:** `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs:42-44`
**Issue:** The constructor registers `History.Applied += OnHistoryApplied` and only then calls `Refresh()`. `Refresh()` reads the store (`GetOrderedBacklog`) and can throw, for example on a damaged record or an I/O error. When the constructor throws, the half-built object is discarded. Nothing can call `Dispose`, because the caller never receives the instance. The handler stays attached to the singleton `SessionHistoryCommands`, which keeps the ghost page alive. On the next Undo or Redo the ghost calls `Refresh()` again and throws again (WR-02). This is the exact leak the class comment says `Dispose` exists to prevent. `ActivateCore` and `CloseItemPage` call the page factory, so a store failure at navigation time reaches this path.
**Fix:** Subscribe only after the first read has succeeded.
```csharp
Items.CollectionChanged += OnItemsChanged;
Refresh();
History.Applied += OnHistoryApplied;
```

### WR-02: A failing view refresh after a committed Undo/Redo is reported as "Your data is unchanged"

**File:** `src/Todo2026.Core/History/ChangeHistory.cs:62-67` (also `src/Todo2026.App/Services/SessionHistoryCommands.cs:61-82`, `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs:241-248`)
**Issue:** `Undo()` runs the delegate (committed), moves the step between the stacks, raises `Changed`, then raises `Applied` synchronously. `Applied` reaches `BacklogPageViewModel.OnHistoryApplied`, which calls `Refresh()` and `Reveal()`. If either throws, the exception leaves `ChangeHistory.Undo()` and lands in `SessionHistoryCommands.ExecuteUndo`. That method catches it and shows "Undo failed ... Your data is unchanged." That is false on three counts:
- The data was changed and committed.
- The stack has already moved.
- The page now shows stale cards.

A retry of "the same step" actually undoes the previous step.

The `ChangeHistory.Undo` comment ("a throwing delegate leaves both stacks unchanged") is correct for the delegate only, not for the `Applied` subscribers.
**Fix:** Do not let `Applied` subscriber failures masquerade as a failed restore. Either wrap the `Applied` raise in `ChangeHistory` and surface it separately, or catch in `OnHistoryApplied`.
```csharp
private void OnHistoryApplied(object? sender, HistoryAppliedEventArgs args)
{
    try { Refresh(); }
    catch (Exception ex) when (ex is not OutOfMemoryException)
    {
        _notifications.ShowError("The list could not be refreshed", StoreFailure.Describe(ex) + " Reopen the page to reload it.");
        return;
    }
    if (args.Step.AffectedItemId is { } affected) { Reveal(affected); }
}
```

### WR-03: A running drag is not invalidated when the card list changes under it

**File:** `src/Todo2026.App/Views/Reorder/CardReorderController.cs:72-88, 94-109, 231-240`
**Issue:** The `Drag` records `SourceIndex` once at drag start. Nothing watches the list afterwards. While the mouse button is held, these can still run:
- Ctrl+Z / Ctrl+Y: `SessionHistoryCommands` only checks `IsAvailable`, dialog state and history.
- Ctrl+N: opens a dialog.
- A tick or toggle from outside.

Undo then reconciles `Items`, so the source card may now sit at a different index. On drop, `TargetIndex(drag.SourceIndex)` computes the target from the stale index and `_onMove(drag.CardId, index)` moves the card to a wrong position. It can also move a card that was just undone out of existence, which fails in `MoveItem` with "The ITEM is not on the BACKLOG". The ghost and insertion line are also drawn from a stale `SourceIndex` during the drag. A wrong move is undoable, so this is not data loss, but the user gets a placement they did not choose.
**Fix:** End the drag (without moving) when the collection changes or when a dialog opens, for example:
```csharp
// in BeginDrag
((INotifyCollectionChanged)_list.Items).CollectionChanged += _itemsChanged;   // handler: EndDrag(); drag.Thumb.CancelDrag();
// in EndDrag: unsubscribe
```
As an alternative or addition, compute `sourceIndex` from `drag.CardId` at drop time (`_list.Items.IndexOf` of the card) instead of using the value captured at start.

### WR-04: BeginDrag is not exception-safe, so the cleanup guarantee has a hole

**File:** `src/Todo2026.App/Views/Reorder/CardReorderController.cs:85-86, 131-168, 204-228`
**Issue:** The class comment promises that "nothing is ever left dimmed, overridden or ticking". `BeginDrag` changes global state step by step:
1. `Mouse.OverrideCursor = Cursors.SizeAll`
2. dims the container
3. adds the adorner
4. subscribes `window.PreviewKeyDown`
5. starts a timer

`EndDrag` only undoes what is recorded on `_drag`, and `_drag` is assigned only after `BeginDrag` returns. Anything after step 1 that throws leaves the app-wide cursor stuck on SizeAll, the card dimmed, the adorner on the layer and the key handler attached, with no drag object to clean up. Candidates are `_scroller.FindResource("Opacity.Dragged")`, the `DragAdorner` constructor (`FindResource` x3), and `GetAdornerLayer`. A renamed token is enough to trigger it.

A similar problem exists in `OnDragStarted`: `UpdateFeedback()` runs after `_drag` is set. If it throws (`FindResource("Size.AutoScrollBand")`), the drag stays active and the 16 ms timer re-raises the exception on every tick.
**Fix:** Create the `Drag` first and assign `_drag` before applying any state. Wrap setup so a failure calls `EndDrag`.
```csharp
_drag = new Drag(card.Id, sourceIndex, thumb, Mouse.OverrideCursor);
try { Apply(_drag); UpdateFeedback(); }
catch { EndDrag(); throw; }
```
Also make the timer's `OnTick` call `EndDrag` if `UpdateFeedback` throws.

### WR-05: Refresh after a failed write is unguarded, which produces a second, technical notice

**File:** `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs:125-130, 145-151, 163-169, 180-186, 207-228`
**Issue:** Every command catches the service failure, shows a calm notice, and then calls `Refresh()` outside any `try`. A store failure (I/O error, locked file) is exactly the case where the read in `Refresh` fails as well. The exception then escapes the command. `App.OnDispatcherUnhandledException` shows a second banner, "Todo2026 could not complete the last action", with the raw `e.Exception.Message` (technical text). The user gets two stacked notices for one failure, and the list is not refreshed. The `catch` path in `NewItemAsync` returns before `OpenItem`, so it is the same pattern. The `try` also leaves `_navigator.OpenItem(item.Id)` (line 134) unguarded after a successful `Create`. If the ITEM PAGE factory throws, the global handler runs and the new ITEM is created but not shown.
**Fix:** Route all post-write refreshes through one guarded helper.
```csharp
private void RefreshSafely()
{
    try { Refresh(); }
    catch (Exception ex) when (ex is not OutOfMemoryException)
    {
        _notifications.ShowError("The list could not be refreshed", StoreFailure.Describe(ex));
    }
}
```

## Info

### IN-01: Misleading comment on ToggleStatus contradicts the spec wording (the code is right)

**File:** `src/Todo2026.Core/Backlog/BacklogService.cs:46-47`
**Issue:** The comment reads "only the Status changes, LastModifiedDate included (entity-model §2.1)". Entity-model §2.1 says the reverse: LastModifiedDate is not changed by a Status toggle. The code is correct, because it clones and flips only `Status`. A reader fixing the code to match the comment would introduce a spec violation.
**Fix:** Rewrite as "only Status changes; LastModifiedDate stays as it is (entity-model §2.1)."

### IN-02: Production class carries test-only constructor overloads and an unused registration

**File:** `src/Todo2026.App/ViewModels/DashboardViewModel.cs:23-48`, `src/Todo2026.App/CompositionRoot.cs:31`
**Issue:**
- `DashboardViewModel` has six constructors. `CompositionRoot.cs:69` (the only `src/` call site) uses the 7-argument one. The other overloads are called only from tests (`DashboardViewModelTests.cs`, `BacklogPageViewModelTests.cs`, `SessionHistoryCommandsTests.cs`).
- The shorter overloads silently create a private `new ChangeHistory()` and `SessionHistoryCommands`. A caller that picks the wrong overload gets a history that is not the singleton the pages bind, and Undo then does nothing.
- `services.AddTransient<BacklogPageViewModel>()` is never resolved by the app, since the page factory uses `ActivatorUtilities.CreateInstance`. Only `CompositionRootTests.cs:33` resolves it. It is an `IDisposable` registered as transient, which is the pitfall the factory comment says it avoids.

**Fix:** Keep one constructor and give tests a small factory/builder in `Support/`. Drop the unused registration or note that it exists only for the test.

### IN-03: Focus ring on the text input changes the layout

**File:** `src/Todo2026.App/Resources/Styles/Inputs.xaml:22, 41-44`
**Issue:** The template sets `BorderThickness="{StaticResource Border.None}"` (0) and the focus trigger sets it to `Border.Focus` (2). A Border's thickness takes space, so on focus the inner `ScrollViewer` and the placeholder shift by 2 DIP and the control may grow. Typed text jumps when the field gains focus.
**Fix:** Use a constant `BorderThickness="{StaticResource Border.Focus}"` with a `Transparent` `BorderBrush`, and let the trigger change only the brush.

### IN-04: The Esc-cancel path of the drag controller is only partly exercised

**File:** `tests/Todo2026.Tests/CardReorderControllerTests.cs:243-312`
**Issue:** The tests synthesize `DragStarted/Delta/Completed` events on a Thumb that never actually captured the mouse. So in `Esc_CancelsTheDrag_WithNoChangeAndNoStep` the `drag.Thumb.CancelDrag()` and `ReleaseMouseCapture()` calls of `OnPreviewKeyDown` are no-ops (`Thumb.IsDragging` is false). The "completion that still arrives is ignored" step is simulated by hand, not produced by `CancelDrag`. `Esc_WithoutADrag_IsNotHandledByTheController` cannot fail for the reason it names, because the controller subscribes to `window.PreviewKeyDown` only inside `BeginDrag`. With no drag there is no handler to leave `Handled` set. The test comment already defers the real drag to the smoke scenario and UAT. Several tests also rely on wall-clock polling (`Pump(150/200)`, `Thread.Sleep(15)` loops in `BacklogCardViewTests`), which can be flaky on a loaded CI agent.
**Fix:** Make sure the 02-08 smoke or UAT scenario covers a real Esc during a mouse-captured drag. Where possible, drive the timer deterministically (an injectable tick source) instead of sleeping.

### IN-05: A step whose restore can never succeed would block the whole Undo stack

**File:** `src/Todo2026.Core/History/ChangeHistory.cs:55-69`, `src/Todo2026.Core/Backlog/BacklogService.cs:218-244`
**Issue:** When `Restore` throws `RequireMatch` ("The ITEM no longer matches the session history") the step stays on top of the stack, by design, so the user can retry. If the mismatch is permanent, the Undo button fails forever and every earlier step is unreachable until the session ends. In Phase 2 this cannot happen: the spec empties the history on every out-of-history change, and `DeletePermanently` does so (`BacklogService.cs:120`). It becomes reachable as soon as a later phase adds a data-changing path that does not call `history.Clear()`. This rests on judgment, not on a failure shown in the repo.
**Fix:** Decide the policy now. For example, after a `RequireMatch` failure, drop that step and everything older (the history can no longer be trusted) and say so in the notice. Record the decision in the spec (the project rule says decisions go back into `.specs/` after confirmation).

---

_Reviewed: 2026-11-12_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
