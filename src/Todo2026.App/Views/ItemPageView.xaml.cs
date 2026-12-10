using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

public partial class ItemPageView : UserControl
{
    private ItemPageViewModel? _page;

    public ItemPageView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) =>
        {
            ScheduleNativeUndoReset();

            // Create New ITEM step 2: a new ITEM starts with the caret in the Title.
            if (_page?.IsNew == true)
            {
                _page.FocusTitle();
            }
        };

        // D-04: all the typing of one focus visit of a text field is one page-history step, so the visit opens when the field
        // takes the keyboard focus and is committed when it loses it. Native undo never reaches back across a visit.
        TitleBox.GotKeyboardFocus += (_, _) => _page?.BeginTextEdit(ItemTextField.Title);
        TitleBox.LostKeyboardFocus += (_, _) => LeaveField(TitleBox);
        DescriptionBox.GotKeyboardFocus += (_, _) => _page?.BeginTextEdit(ItemTextField.Description);
        DescriptionBox.LostKeyboardFocus += (_, _) => LeaveField(DescriptionBox);

        // Ctrl+D (EditItem.EditDescription) and Ctrl+G (EditItem.EditTags): bound on this view, from the registry rows (DC-10), and
        // not on the window: Ctrl+D is also the window key of Backlog.ApplyDefaultOrder. The keys bubble up from every field, the
        // Contents editor included, which has no Ctrl+D or Ctrl+G of its own. Nothing happens behind a dialog.
        AddFocusBinding(ActionRegistry.EditItemEditDescription, () =>
        {
            DescriptionBox.Focus();
            DescriptionBox.SelectAll();
        });
        AddFocusBinding(ActionRegistry.EditItemEditTags, () => TagBar.FocusEntry());

        // D-07: the property controls of the top bar open popups anchored under them; a click on the control toggles its popup.
        _ = new PopupAnchorToggle(PriorityPopup, PriorityButton);
        _ = new PopupAnchorToggle(DeadlinePopup, DeadlineButton);

        // Ctrl+Up / Ctrl+Down (EditItem.PriorityUp / PriorityDown) are inert while a popup is open: the calendar uses them.
        foreach (var popup in new[] { PriorityPopup, DeadlinePopup })
        {
            popup.Opened += (_, _) => SetPopupOpen(true);
            popup.Closed += (_, _) => SetPopupOpen(false);
        }

        // The "x" disappears with the Deadline it clears: the keyboard focus stays in the top bar, on the Deadline control.
        DeadlineClearButton.Click += (_, _) => DeadlineButton.Focus();

        // The refresh icon and the "x" of the Reminder disappear with what they act on: the focus stays on the Reminder control.
        ReminderRefreshButton.Click += (_, _) => ReminderButton.Focus();
        ReminderClearButton.Click += (_, _) => ReminderButton.Focus();
    }

    private void AddFocusBinding(ActionDefinition action, Action focus)
    {
        var command = new RelayCommand(focus, () => _page is { IsDialogOpen: false });
        foreach (var binding in ActionKeyBindings.CreateScoped(action, command))
        {
            InputBindings.Add(binding);
        }
    }

    // Up and Down walk the column Title, Description, Tags, Contents (ITEM-23, ui-ux-specs 2.4 Rules). Rules, not registry rows,
    // like the arrows of the calendar: no modifier, and only for a key that comes from one of the four fields. The focus moves by
    // explicit Focus() on the named controls, never MoveFocus: the "x" of each badge is a Tab stop and traversal would land on it.
    // The tag entry leaves its arrows to the suggestion list while it is open (the tag bar moves the highlight), and the
    // editor keeps them for the caret except at its first line (Up) and last line (Down). A field that cannot take the focus
    // (the disabled tag entry of a page opened for viewing, D-10) is skipped: the focus goes on to the next field.
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Up or Key.Down) || Keyboard.Modifiers != ModifierKeys.None)
        {
            return;
        }

        var down = e.Key == Key.Down;
        var source = e.OriginalSource;
        if (ReferenceEquals(source, TitleBox))
        {
            // Nothing is above the Title: Up does nothing and keeps the arrow from moving anything else.
            if (down)
            {
                DescriptionBox.Focus();
            }

            e.Handled = true;
        }
        else if (ReferenceEquals(source, DescriptionBox))
        {
            if (down)
            {
                if (!TagBar.FocusEntry())
                {
                    ContentsEditor.FocusEditor();
                }
            }
            else
            {
                TitleBox.Focus();
            }

            e.Handled = true;
        }
        else if (TagBar.IsEntry(source))
        {
            if (_page?.Suggestions.IsOpen == true)
            {
                return;
            }

            if (down)
            {
                ContentsEditor.FocusEditor();
            }
            else
            {
                DescriptionBox.Focus();
            }

            e.Handled = true;
        }
        else if (ContentsEditor.IsEditor(source))
        {
            if (down && ContentsEditor.IsCaretOnLastLine())
            {
                e.Handled = true;
            }
            else if (!down && ContentsEditor.IsCaretOnFirstLine())
            {
                if (!TagBar.FocusEntry())
                {
                    DescriptionBox.Focus();
                }

                e.Handled = true;
            }
        }
    }

    // A choice was made in the Priority popup: the button's own command sets the Priority, then the popup closes (after the
    // command ran, and after the click completed). Choosing the current value closes it too.
    private void OnPriorityChosen(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Button)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () => PriorityPopup.IsOpen = false);
        }
    }

    private void SetPopupOpen(bool open)
    {
        if (_page is not null)
        {
            _page.IsPopupOpen = open;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Detach();
        if (e.NewValue is ItemPageViewModel page)
        {
            _page = page;

            // Choosing a day, or Clear, edits the draft and closes the popup (the selector reports after the click completed).
            DeadlineSelector.PickCommand = new ClosingCommand(page.SetDeadlineCommand, DeadlinePopup);
            DeadlineSelector.ClearCommand = new ClosingCommand(page.ClearDeadlineCommand, DeadlinePopup);
            page.TitleFocusRequested += OnTitleFocusRequested;
            page.Saved += OnSaved;
            page.DraftRestored += OnDraftRestored;
            page.NativeUndoRequested += OnNativeUndoRequested;
            page.NativeRedoRequested += OnNativeRedoRequested;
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
        _page.DraftRestored -= OnDraftRestored;
        _page.NativeUndoRequested -= OnNativeUndoRequested;
        _page.NativeRedoRequested -= OnNativeRedoRequested;
        _page = null;
        DeadlineSelector.PickCommand = null;
        DeadlineSelector.ClearCommand = null;
        DeadlinePopup.IsOpen = false;
        PriorityPopup.IsOpen = false;
    }

    // Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z while a text field has the focus (D-04): only that field's own undo or redo, and nothing
    // at all when it has nothing to undo or redo (gap G4). The page history never answers in that case.
    private void OnNativeUndoRequested(object? sender, EventArgs e)
    {
        if (FocusedField() is { CanUndo: true } box)
        {
            box.Undo();
        }
    }

    private void OnNativeRedoRequested(object? sender, EventArgs e)
    {
        if (FocusedField() is { CanRedo: true } box)
        {
            box.Redo();
        }
    }

    private TextBox? FocusedField() =>
        TitleBox.IsKeyboardFocused ? TitleBox : DescriptionBox.IsKeyboardFocused ? DescriptionBox : null;

    // Ctrl+T (EditItem.EditTitle, D-11): the caret goes to the Title with its text selected. Nothing takes the focus on
    // load of an existing ITEM: the first Tab stop is the Close control.
    private void OnTitleFocusRequested(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            TitleBox.Focus();
            TitleBox.SelectAll();
        });

    private void OnSaved(object? sender, EventArgs e) => ScheduleNativeUndoReset();

    // A page Undo or Redo replaced the draft: the native undo of the boxes must not reach back across it (D-04).
    private void OnDraftRestored(object? sender, EventArgs e) => ScheduleNativeUndoReset();

    // The field lost the keyboard focus: its typing is committed as one page step, then the native undo of the box is emptied
    // so a later visit starts with nothing to undo. Not inside a text change, so the toggle is safe (Pitfall 1).
    private void LeaveField(TextBox box)
    {
        _page?.EndTextEdit();
        ResetNativeUndo(box);
    }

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

    // Runs a page command and then closes the popup that the choice was made in: choosing a value always closes it, also when the
    // value is the current one and the command changes nothing. Enablement is the page command's own.
    private sealed class ClosingCommand(ICommand inner, Popup popup) : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add => inner.CanExecuteChanged += value;
            remove => inner.CanExecuteChanged -= value;
        }

        public bool CanExecute(object? parameter) => inner.CanExecute(parameter);

        public void Execute(object? parameter)
        {
            inner.Execute(parameter);
            popup.IsOpen = false;
        }
    }
}
