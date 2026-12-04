---
phase: 02-backlog-core
reviewed: 2026-11-15T00:00:00Z
depth: standard
files_reviewed: 41
files_reviewed_list:
  - src/Todo2026.App/CompositionRoot.cs
  - src/Todo2026.App/App.xaml.cs
  - src/Todo2026.App/Resources/Styles/Inputs.xaml
  - src/Todo2026.App/Services/ActionKeyBindings.cs
  - src/Todo2026.App/Services/DialogHost.cs
  - src/Todo2026.App/Services/NotificationCenter.cs
  - src/Todo2026.App/Services/PageNavigator.cs
  - src/Todo2026.App/Services/SessionHistoryCommands.cs
  - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
  - src/Todo2026.App/ViewModels/BacklogCardViewModel.cs
  - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
  - src/Todo2026.App/ViewModels/DashboardViewModel.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/CaptureItemDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/DialogViewModel.cs
  - src/Todo2026.App/Views/BacklogCardView.xaml.cs
  - src/Todo2026.App/Views/BacklogPageView.xaml.cs
  - src/Todo2026.App/Views/DashboardView.xaml
  - src/Todo2026.App/Views/DialogOverlay.xaml.cs
  - src/Todo2026.App/Views/MainWindow.xaml.cs
  - src/Todo2026.App/Views/Dialogs/ArchiveDeleteDialogView.xaml.cs
  - src/Todo2026.App/Views/Dialogs/CaptureItemDialogView.xaml.cs
  - src/Todo2026.App/Views/Reorder/CardReorderController.cs
  - src/Todo2026.App/Views/Reorder/DragAdorner.cs
  - src/Todo2026.App/Views/Reorder/InsertionSlot.cs
  - src/Todo2026.Core/Backlog/BacklogService.cs
  - src/Todo2026.Core/Backlog/DefaultOrdering.cs
  - src/Todo2026.Core/Backlog/Expiry.cs
  - src/Todo2026.Core/Domain/Item.cs
  - src/Todo2026.Core/History/ChangeHistory.cs
  - src/Todo2026.Core/History/HistoryConfirmation.cs
  - src/Todo2026.Core/Storage/BacklogRepository.cs
  - src/Todo2026.Core/Storage/DataStore.cs
  - src/Todo2026.Core/Storage/ItemRepository.cs
  - src/Todo2026.Core/Storage/StoreFailure.cs
  - tests/Todo2026.Tests/CardReorderControllerTests.cs
  - tests/Todo2026.Tests/BacklogCardViewTests.cs
  - scripts/verify.ps1
  - scripts/smoke-phase1.ps1
findings:
  critical: 0
  warning: 1
  info: 5
  total: 6
status: issues_found
---

# Phase 02: Code Review Report

**Reviewed:** 2026-11-15
**Depth:** standard
**Files Reviewed:** 41
**Status:** issues_found

## Summary

This review replaces the one of 2026-11-12 and covers the whole phase after the gap plans 02-08..02-14. Production code under `src/` was read in full for the Core services, history, repositories, page and dashboard view models, dialogs and the reorder controller. Test files and `scripts/smoke-phase1.ps1` were only sampled (the smoke script injects real input and was not run). No build or test run was done.

The gap plans closed what the earlier review found:
- WR-01: the history subscription now comes after the first `Refresh()`.
- WR-02: `ChangeHistory` raises `Applied` through `SessionHistoryCommands.ForwardApplied`, which wraps each subscriber in its own `try`. A failing view refresh now shows "The list could not be refreshed" instead of "Your data is unchanged".
- WR-03: the drag watches the list (`OnListChanged`) and reads the card position from its id at drop time.
- WR-04: the `Drag` is assigned before any state is applied, and every piece is recorded on it, so `EndDrag` undoes exactly what was applied. Feedback and timer failures go through `CancelActiveDrag`.
- WR-05: every post-write refresh goes through `TryRefresh`, and `OpenItem` after Create is guarded.
- IN-01: the `ToggleStatus` comment now matches the spec.
- IN-03: the input template uses a constant `Border.Focus` thickness with a transparent brush, and the focus trigger changes only the brush.

No data-integrity or security defect was found. Every write is one `DataStore.InTransaction`, history is pushed only after commit, and `DeletePermanently` clears the history only after the commit. The one new warning is a navigation edge case on a store failure. The rest are carried-over or minor.

## Warnings

### WR-06: A failing page factory on a view-driven menu selection leaves the menu and the page out of step, with no notice

**File:** `src/Todo2026.App/ViewModels/DashboardViewModel.cs:222-257` (binding in `src/Todo2026.App/Views/DashboardView.xaml:39`)
**Issue:** The menu RadioButtons bind `IsChecked="{Binding IsActive, Mode=TwoWay}"`. A click sets `entry.IsActive = true` through the binding. That raises `PropertyChanged`, and `OnEntryPropertyChanged` calls `ActivateCore`, which calls `entry.CreatePage()`. For the BACKLOG page, `CreatePage` constructs `BacklogPageViewModel`, whose constructor reads the store, so a store failure makes it throw. The comment on `ActivateCore` says the menu and the page "stay as they were", and that holds for the command path (`Activate`), where `IsActive` has not been touched yet. On the binding path the setter has already run:
- The clicked entry reads `IsActive == true`.
- The old entry is not cleared, because `ActivateCore` never reached the loop.
- `ActivePage` is unchanged.

WPF's binding engine catches an exception thrown from a source setter and only traces it. So the user sees the highlight move while the old page stays, the global handler never runs, and no notice appears. A second click on the same entry does nothing, because `IsActive` is already true. Only the store-failure path triggers this, but that is the situation the calm-notice contract (D-17, DC-09) is for.
**Fix:** Catch the factory failure in `ActivateCore`, restore the previous active entry, and show one notice.
```csharp
private void ActivateCore(NavigationEntry entry)
{
    ObservableObject? page;
    try { page = entry.CreatePage?.Invoke(); }
    catch (Exception ex) when (ex is not OutOfMemoryException)
    {
        _notifications.ShowError("The page could not be opened", StoreFailure.Describe(ex));
        ResyncActiveFlags();   // set each entry.IsActive from ActivePage's entry, under _synchronizing
        return;
    }
    ...
}
```

## Info

### IN-02: Production class carries test-only constructor overloads and an unused registration

**File:** `src/Todo2026.App/ViewModels/DashboardViewModel.cs:23-48`, `src/Todo2026.App/CompositionRoot.cs:31`
**Issue:** Not changed by the gap plans and deferred by the USER. `DashboardViewModel` still has five constructors that only tests call. The shorter ones create a private `ChangeHistory` and `SessionHistoryCommands` that are not the singleton the pages bind. `AddTransient<BacklogPageViewModel>()` is still registered although the page factory uses `ActivatorUtilities`.
**Fix:** Keep one constructor and give the tests a builder in `Support/`. Drop the unused registration or mark it as test-only.

### IN-04: The Esc-cancel path of the drag controller is only partly exercised

**File:** `tests/Todo2026.Tests/CardReorderControllerTests.cs`, `tests/Todo2026.Tests/BacklogCardViewTests.cs`
**Issue:** The unit tests still synthesize `DragStarted/Delta/Completed` events on a Thumb that never captured the mouse, so `CancelDrag()` and `ReleaseMouseCapture()` are no-ops there. Seven `Thread.Sleep` calls remain in `tests/`, which can be flaky on a loaded agent. Plan 02-14 added real-input smoke scenarios (Reorder), which cover a real captured drag, but those are manual and not part of `scripts/verify.ps1`.
**Fix:** Keep the smoke Reorder scenario in the UAT checklist, and drive the timer with an injectable tick source where possible.

### IN-05: A step whose restore can never succeed would block the whole Undo stack

**File:** `src/Todo2026.Core/History/ChangeHistory.cs:58-72`, `src/Todo2026.Core/Backlog/BacklogService.cs:221-245`
**Issue:** Unchanged and deferred by the USER. After a permanent `RequireMatch` failure the step stays on top and every earlier step is unreachable. It cannot happen in Phase 2, because `DeletePermanently` is the only out-of-history change and it clears the history.
**Fix:** Decide the policy and record it in the spec when a later phase adds a data-changing path (needs a spec decision first).

### IN-06: Navigation commands that read the store are not guarded, so a failure shows the raw global notice

**File:** `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs:268`, `src/Todo2026.App/ViewModels/DashboardViewModel.cs:166-181`
**Issue:** `OpenItem(Guid)` (card click, BKLG-16) calls the navigator without a `try`, although the same call inside `NewItemAsync` is guarded. If the ITEM PAGE factory throws (`FindById` returns null for an ITEM removed meanwhile, or a damaged record), the exception reaches `App.OnDispatcherUnhandledException`, which shows "Todo2026 could not complete the last action" with the raw `Exception.Message`. `CloseItemPage` has the same exposure when `CreatePage` throws: the user stays on the ITEM PAGE with the menu hidden and gets the same technical banner. Nothing is lost and a retry works, so this is about notice quality, not data.
**Fix:** Wrap both calls like the one in `NewItemAsync`, with a calm notice built from `StoreFailure.Describe`.

### IN-07: A throwing `Changed` subscriber after a committed Undo, Redo or write is still reported as "Your data is unchanged"

**File:** `src/Todo2026.Core/History/ChangeHistory.cs:42-52, 69, 85`, `src/Todo2026.App/Services/SessionHistoryCommands.cs:112-119, 173-180`
**Issue:** The WR-02 fix isolates `Applied` subscribers, but `Changed` is still raised directly. It is raised after the step moved (Undo/Redo) or after the commit (`Push` inside `BacklogService.Record`). The only subscribers today are the internal `RefreshCommands` and `RefreshToolTips`, which do not throw in practice. If a `CanExecuteChanged` handler ever throws, the exception lands in the "Undo failed ... Your data is unchanged." catch, or in the "ITEM could not be created ... Your data is unchanged." catch after a committed Create. This is a theoretical residue of WR-02, not a reproduced defect.
**Fix:** Run `Changed` subscribers through the same per-handler isolation, or state in a comment that `Changed` subscribers must not throw.

---

_Reviewed: 2026-11-15_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
