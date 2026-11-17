using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

public partial class MainWindow : Window
{
    // Set once the USER has answered the unsaved-changes dialog with Save or Discard: the next Closing lets the window go.
    private bool _closeConfirmed;

    public MainWindow(DashboardViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        foreach (var binding in ActionKeyBindings.Create(ActionRegistry.WindowLevel, viewModel.CommandsByActionId))
        {
            InputBindings.Add(binding);
        }

        Closing += OnClosing;
    }

    // D-08: closing the application (title bar, Alt+F4, CloseMainWindow) while the ITEM PAGE has unsaved changes is
    // cancelled and runs the same Save / Discard / Cancel flow as Close ITEM PAGE. With no unsaved changes nothing
    // changes: the window closes at once, as before.
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_closeConfirmed
            || DataContext is not DashboardViewModel { ActivePage: ItemPageViewModel { HasChanges: true } page })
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
