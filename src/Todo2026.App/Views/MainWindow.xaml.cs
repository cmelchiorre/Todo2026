using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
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

    // True until the first placement is over (FitToMonitor): only the window's first placement is ever changed by the app.
    private bool _firstPlacementOpen = true;
    private bool _firstDpiChangeSeen;

    // The window-level keys taken before the focused element sees them.
    private static readonly (KeyGesture Gesture, string ActionId)[] PreviewGestures =
    [
        (ActionKeyBindings.ParseGesture(ActionRegistry.EditItemSaveAndClose.Shortcuts[0]), ActionRegistry.EditItemSaveAndClose.Id),
        (ActionKeyBindings.ParseGesture(ActionRegistry.ShowHelp.Shortcuts[0]), ActionRegistry.ShowHelp.Id),
    ];

    public MainWindow(DashboardViewModel viewModel)
    {
        InitializeComponent();
        Rebind(viewModel);
        Closing += OnClosing;
        SourceInitialized += OnSourceInitialized;
        DpiChanged += OnFirstDpiChanged;
        ContentRendered += OnFirstContentRendered;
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

    // Ctrl+Enter (EditItem.SaveAndClose) is taken before the focused element sees it: a focused button would treat it as a
    // click and the window binding would never run. Where the action is not available the key goes on as usual. A held key
    // acts once: the same keys open a BACKLOG card, so a repeat would close the ITEM PAGE it has just opened.
    // Ctrl+H (ShowHelp) is taken the same way: TextBox and RichTextBox read it as Backspace, so the window binding would never run
    // while a field has the focus. Where Help is not available (SETTINGS PAGE, a dialog is open) the key goes on as usual.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || DataContext is not DashboardViewModel dashboard)
        {
            return;
        }

        foreach (var (gesture, actionId) in PreviewGestures)
        {
            if (gesture.Matches(this, e)
                && dashboard.CommandsByActionId[actionId] is { } command
                && command.CanExecute(null))
            {
                if (!e.IsRepeat)
                {
                    command.Execute(null);
                }

                e.Handled = true;
                return;
            }
        }
    }

    // D-30, the first placement. Measured on the USER's desk (STATE "[Phase 2, product, open]": primary 2560x1600 at 200 %,
    // a 4K secondary at 200 % to its right): with the pointer on the secondary monitor at launch, the 1280x800 DIP window was
    // created at DPI 96 and came out 5120x3200 physical after WPF rescaled it to the monitor's DPI, partly outside every
    // monitor (a real click landed outside them all). The window is fitted to the work area of the monitor it is on
    // (WindowPlacement.Fit) at SourceInitialized, again after the first DpiChanged once WPF has applied its own rescale, and a
    // last time when the first frame has rendered; then the placement is over. A window that fits keeps its size and its
    // CenterScreen position. The USER's own moves and sizes, and WPF's per-monitor scaling when the window is dragged to
    // another monitor, are never changed by the app afterwards.
    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        SourceInitialized -= OnSourceInitialized;
        FitToMonitor();
    }

    private void OnFirstDpiChanged(object sender, DpiChangedEventArgs e)
    {
        if (!_firstPlacementOpen || _firstDpiChangeSeen)
        {
            return;
        }

        _firstDpiChangeSeen = true;
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(FitToMonitor));
    }

    private void OnFirstContentRendered(object? sender, EventArgs e)
    {
        ContentRendered -= OnFirstContentRendered;
        _ = Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            FitToMonitor();
            _firstPlacementOpen = false;
        }));
    }

    private void FitToMonitor()
    {
        if (!_firstPlacementOpen || WindowState != WindowState.Normal || double.IsNaN(Left) || double.IsNaN(Top))
        {
            return;
        }

        var width = ActualWidth > 0 ? ActualWidth : Width;
        var height = ActualHeight > 0 ? ActualHeight : Height;
        if (double.IsNaN(width) || double.IsNaN(height))
        {
            return;
        }

        var current = new Rect(Left, Top, width, height);
        var fitted = WindowPlacement.Fit(current, WindowPlacement.WorkAreaOf(this));
        if (fitted == current)
        {
            return;
        }

        Left = fitted.Left;
        Top = fitted.Top;
        Width = fitted.Width;
        Height = fitted.Height;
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
        if (IsWriting)
        {
            e.Cancel = true;
            return;
        }

        if (_closeConfirmed || PageWithUnsavedWork is not { } page)
        {
            return;
        }

        e.Cancel = true;

        // A close from the taskbar of a minimized window must show the question (code review 03 WR-03).
        if (WindowState == WindowState.Minimized)
        {
            SystemCommands.RestoreWindow(this);
        }

        Activate();
        _ = ConfirmThenCloseAsync(page);
    }

    // Windows is logging off or shutting down (code review 03 CR-02). WPF ignores Closing's Cancel during that shutdown, so
    // the session end itself has to be refused while closing now would lose something. True when it must be refused; the
    // window then closes the normal way, which asks Save / Discard / Cancel (or waits for the running write).
    public bool HoldSessionEnd()
    {
        if (!IsWriting && (_closeConfirmed || PageWithUnsavedWork is null))
        {
            return false;
        }

        _ = Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(Close));
        return true;
    }

    private bool IsWriting => DataContext is DashboardViewModel
    { Dialogs.Current: BusyDialogViewModel or ExportDialogViewModel { IsBusy: true } };

    private ItemPageViewModel? PageWithUnsavedWork =>
        DataContext is DashboardViewModel { ActivePage: ItemPageViewModel page }
        && (page.HasChanges || page.HasPendingOperations || page.HasUnlinkedCreatedFiles)
            ? page
            : null;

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
