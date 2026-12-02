using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.Views.Reorder;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

// The tag bar of the ITEM PAGE (Add TAG to ITEM). The entry takes "#name" and ends the name with Space, Tab or Enter. Enter and Esc
// come from the registry rows EditItem.AddTag:SelectExisting and EditItem.AddTag:Cancel (DC-10); Space, Tab and the arrow keys
// of the open suggestion list are the rules of the tag bar itself.
public partial class TagBarView : UserControl
{
    private readonly List<KeyBinding> _bindings = [];
    private readonly List<KeyBinding> _cancelBindings = [];
    private ItemPageViewModel? _page;

    public TagBarView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as ItemPageViewModel);
        Loaded += (_, _) => Attach(DataContext as ItemPageViewModel);
        Unloaded += (_, _) => Release();

        TagEntry.PreviewKeyDown += OnEntryPreviewKeyDown;
        TagEntry.GotKeyboardFocus += (_, _) => SetFocused(true);
        TagEntry.LostKeyboardFocus += (_, _) => LeaveEntry();
        DataObject.AddPastingHandler(TagEntry, (_, e) => HandlePaste(e));
    }

    // The entry as the target of the page's Up/Down map (ITEM-23): the map asks whether a key came from it, and puts the focus in it.
    internal bool IsEntry(object? source) => ReferenceEquals(source, TagEntry);

    // False when the entry cannot take the focus (it is disabled on a page opened for viewing, D-10): the caller moves on.
    internal bool FocusEntry() => TagEntry.Focus();

    // The drag controller of the badges (ITEM-05); it exists while the bar has a page. A completed drop is the page's MoveTag.
    public TagReorderController? Reorder { get; private set; }

    // Pasted text with whitespace in it is not one name: the paste is cancelled and each name the whitespace ended is added in order
    // (P4-06). Text without whitespace pastes natively. Public so a test can call it without the system clipboard.
    public void HandlePaste(DataObjectPastingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        var source = e.SourceDataObject;
        var text = source.GetDataPresent(DataFormats.UnicodeText, true)
            ? source.GetData(DataFormats.UnicodeText, true) as string
            : source.GetDataPresent(DataFormats.Text, true) ? source.GetData(DataFormats.Text, true) as string : null;
        if (_page is { IsReadOnly: true })
        {
            // A viewed page takes no tag text at all (D-10).
            e.CancelCommand();
            return;
        }

        if (_page is null || text is null || !text.Any(char.IsWhiteSpace))
        {
            return;
        }

        var current = TagEntry.Text;
        var start = Math.Min(TagEntry.SelectionStart, current.Length);
        var length = Math.Min(TagEntry.SelectionLength, current.Length - start);
        e.CancelCommand();
        _page.PasteTagText(current.Remove(start, length).Insert(start, text));
        TagEntry.CaretIndex = TagEntry.Text.Length;
    }

    // The "x" of a badge goes away with its badge, and with it the keyboard focus: it is handed to the entry first (the Click event
    // is raised before the button's command runs). The removal itself is the button's command.
    private void OnRemoveTagClick(object sender, RoutedEventArgs e)
    {
        TagEntry.Focus();
        Keyboard.Focus(TagEntry);
    }

    private void Attach(ItemPageViewModel? page)
    {
        if (ReferenceEquals(page, _page))
        {
            return;
        }

        Release();
        if (page is null)
        {
            return;
        }

        _page = page;

        // The badges of a page opened for viewing cannot be dragged (D-10): no drag controller.
        Reorder = page.IsReadOnly ? null : new TagReorderController(this, Badges, page.MoveTag, page: page);
        foreach (var binding in ActionKeyBindings.CreateScoped(ActionRegistry.EditItemAddTagSelectExisting, page.SelectSuggestionOrCommitCommand))
        {
            Add(binding);
        }

        // WPF treats a key whose ICommand cannot execute as handled all the same, so the Esc binding is on the entry only while there
        // is something to cancel (an open list or text): an Esc on an empty entry then bubbles to the page's Close (P4-02).
        _cancelBindings.AddRange(ActionKeyBindings.CreateScoped(ActionRegistry.EditItemAddTagCancel, page.CancelTagEntryCommand));
        page.CancelTagEntryCommand.CanExecuteChanged += OnCancelAvailabilityChanged;
        SyncCancelBindings();

        page.NativeUndoRequested += OnNativeUndoRequested;
        page.NativeRedoRequested += OnNativeRedoRequested;
        page.DraftRestored += OnNativeUndoShouldReset;
        page.Saved += OnNativeUndoShouldReset;
        ScheduleNativeUndoReset();
    }

    private void Add(KeyBinding binding)
    {
        TagEntry.InputBindings.Add(binding);
        _bindings.Add(binding);
    }

    private void OnCancelAvailabilityChanged(object? sender, EventArgs e) => SyncCancelBindings();

    private void SyncCancelBindings()
    {
        var wanted = _page?.CancelTagEntryCommand.CanExecute(null) == true;
        foreach (var binding in _cancelBindings)
        {
            if (wanted && !TagEntry.InputBindings.Contains(binding))
            {
                TagEntry.InputBindings.Add(binding);
            }
            else if (!wanted)
            {
                TagEntry.InputBindings.Remove(binding);
            }
        }
    }

    private void Release()
    {
        Reorder?.Detach();
        Reorder = null;
        if (_page is not { } page)
        {
            return;
        }

        page.IsTagEntryFocused = false;
        page.CancelTagEntryCommand.CanExecuteChanged -= OnCancelAvailabilityChanged;
        foreach (var binding in _cancelBindings)
        {
            TagEntry.InputBindings.Remove(binding);
        }

        _cancelBindings.Clear();
        page.NativeUndoRequested -= OnNativeUndoRequested;
        page.NativeRedoRequested -= OnNativeRedoRequested;
        page.DraftRestored -= OnNativeUndoShouldReset;
        page.Saved -= OnNativeUndoShouldReset;
        foreach (var binding in _bindings)
        {
            TagEntry.InputBindings.Remove(binding);
        }

        _bindings.Clear();
        _page = null;
    }

    private void OnEntryPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Nothing is typed into the tag bar of a page opened for viewing (D-10).
        if (_page is not { IsReadOnly: false } page)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Space:
                // A space never enters a name: it ends it (Add TAG 3).
                page.CommitTagEntry();
                e.Handled = true;
                break;

            case Key.Tab when Keyboard.Modifiers == ModifierKeys.None && TagEntry.Text.Length > 0:
                // Tab ends the name and the entry keeps the focus when the text was taken (a TAG added, or the entry changed);
                // on an empty entry, and after text that adds nothing (a lone "#", a refused or too long name), it moves the
                // focus as usual, so the keyboard is never trapped (UI-07, D-30, Phase 4 review IN-04). The hint of a refused
                // name stays under the bar.
                var before = page.TagEntryText;
                page.CommitTagEntry();
                e.Handled = !string.Equals(page.TagEntryText, before, StringComparison.Ordinal);
                break;

            case Key.Up or Key.Down when page.Suggestions.IsOpen:
                page.Suggestions.MoveHighlight(e.Key == Key.Down ? 1 : -1);
                e.Handled = true;
                break;

            default:
                break;
        }
    }

    // While the entry has the focus the undo shortcuts are its own (D-04 of Phase 3); the page asks through these two events.
    private void SetFocused(bool focused)
    {
        if (_page is not null)
        {
            _page.IsTagEntryFocused = focused;
        }
    }

    // The native undo is emptied when the entry loses the focus, so a later visit starts with nothing to undo (not inside a text
    // change: the toggle is not safe there).
    private void LeaveEntry()
    {
        SetFocused(false);
        ResetNativeUndo();
    }

    private void OnNativeUndoRequested(object? sender, EventArgs e)
    {
        if (TagEntry.IsKeyboardFocused && TagEntry.CanUndo)
        {
            TagEntry.Undo();
        }
    }

    private void OnNativeRedoRequested(object? sender, EventArgs e)
    {
        if (TagEntry.IsKeyboardFocused && TagEntry.CanRedo)
        {
            TagEntry.Redo();
        }
    }

    private void OnNativeUndoShouldReset(object? sender, EventArgs e) => ScheduleNativeUndoReset();

    private void ScheduleNativeUndoReset() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(ResetNativeUndo));

    private void ResetNativeUndo()
    {
        TagEntry.IsUndoEnabled = false;
        TagEntry.IsUndoEnabled = true;
    }
}
