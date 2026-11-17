using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

public partial class ItemPageView : UserControl
{
    private ItemPageViewModel? _page;

    public ItemPageView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => ScheduleNativeUndoReset();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Detach();
        if (e.NewValue is ItemPageViewModel page)
        {
            _page = page;
            page.TitleFocusRequested += OnTitleFocusRequested;
            page.Saved += OnSaved;
            ScheduleNativeUndoReset();
        }
    }

    private void Detach()
    {
        if (_page is null)
        {
            return;
        }

        _page.TitleFocusRequested -= OnTitleFocusRequested;
        _page.Saved -= OnSaved;
        _page = null;
    }

    // Ctrl+T (EditItem.EditTitle, D-11): the caret goes to the Title with its text selected. Nothing takes the focus on
    // load: the first Tab stop is the Close control.
    private void OnTitleFocusRequested(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            TitleBox.Focus();
            TitleBox.SelectAll();
        });

    private void OnSaved(object? sender, EventArgs e) => ScheduleNativeUndoReset();

    // D-04 and research Pitfall 1: the text that was loaded or just saved must not be reachable by a native Ctrl+Z. Toggling
    // IsUndoEnabled clears the undo stack. It runs from the dispatcher, never inside a text-change event (the toggle throws
    // while a change block is open), and after the bindings have applied.
    private void ScheduleNativeUndoReset() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(ResetBothBoxes));

    private void ResetBothBoxes()
    {
        ResetNativeUndo(TitleBox);
        ResetNativeUndo(DescriptionBox);
    }

    private static void ResetNativeUndo(TextBox box)
    {
        box.IsUndoEnabled = false;
        box.IsUndoEnabled = true;
    }
}
