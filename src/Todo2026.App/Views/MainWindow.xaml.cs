using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

public partial class MainWindow : Window
{
    // Set once the USER has answered the unsaved-changes dialog with Save or Discard: the next Closing lets the window go.
    private bool _closeConfirmed;

    public MainWindow(DashboardViewModel viewModel)
    {
        InitializeComponent();
        Rebind(viewModel);
        Closing += OnClosing;
    }

    // Shows a DASHBOARD in this window: its view model and the window-level keys of its commands. A reload (D-28) calls this
    // with the DASHBOARD of the new composition root, so the window object, its position, size and state are kept.
    public void Rebind(DashboardViewModel viewModel)
    {
        InputBindings.Clear();
        DataContext = viewModel;
        foreach (var binding in ActionKeyBindings.Create(ActionRegistry.WindowLevel, viewModel.CommandsByActionId))
        {
            InputBindings.Add(binding);
        }
    }

    // D-08: closing the application (title bar, Alt+F4, CloseMainWindow) while the ITEM PAGE has unsaved changes is
    // cancelled and runs the same Save / Discard / Cancel flow as Close ITEM PAGE. So does a page still creating a document
    // (New document or an email copy in flight): the flow waits for it, then asks, so its file is never orphaned; and so does
    // a page holding a created file no LINK references any more (removed without a dialog). Otherwise the window closes at once.
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        // Pitfall 18: a busy dialog means a Data Path move is running (the store is closed and files are being copied). Closing
        // now would leave a partial copy, so the close is refused until the work completes the dialog. The same holds while the
        // export dialog is busy (D-22): the export file is being written, and the close waits for the write to end.
        if (DataContext is DashboardViewModel
            { Dialogs.Current: BusyDialogViewModel or ExportDialogViewModel { IsBusy: true } })
        {
            e.Cancel = true;
            return;
        }

        if (_closeConfirmed
            || DataContext is not DashboardViewModel { ActivePage: ItemPageViewModel page }
            || !(page.HasChanges || page.HasPendingOperations || page.HasUnlinkedCreatedFiles))
        {
            return;
        }

        e.Cancel = true;
        _ = ConfirmThenCloseAsync(page);
    }

    // The window is never closed from inside its own Closing event: after the USER's answer it closes again from the
    // dispatcher. Cancel, or a failed Save, leaves the window open with the draft.
    private async Task ConfirmThenCloseAsync(ItemPageViewModel page)
    {
        if (!await page.ConfirmLeaveAsync())
        {
            return;
        }

        _closeConfirmed = true;
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(Close));
    }
}
