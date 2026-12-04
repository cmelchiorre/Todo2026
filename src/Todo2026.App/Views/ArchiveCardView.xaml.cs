using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

public partial class ArchiveCardView : UserControl
{
    private static readonly KeyGesture DeleteGesture =
        ActionKeyBindings.ParseGesture(ActionRegistry.ArchiveDeleteItem.Shortcuts[0]);

    public ArchiveCardView()
    {
        InitializeComponent();
    }

    // Archive.OpenItem, "also Enter on the focused card" (UI-07, D-08): Enter is the card's activation key, the way a button takes
    // Enter, not a registry shortcut. Only when the card itself has keyboard focus: Enter on the Reopen button inside it is that
    // button's own action (Open ITEM for Viewing 1a), so an event that started on a child is left alone. The command decides
    // whether it can run.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Ctrl+Delete acts on the selected card, also while one of its own buttons has the focus.
        if (!e.Handled && DeleteGesture.Matches(this, e))
        {
            if (!e.IsRepeat && DataContext is ArchiveCardViewModel { DeleteCommand: { } delete } && delete.CanExecute(null))
            {
                delete.Execute(null);
            }

            e.Handled = true;
            return;
        }

        if (e.Handled
            || Keyboard.Modifiers != ModifierKeys.None
            || !ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        // Up and Down select the previous or next card; consumed at both ends too, so the focus never moves to Reopen.
        if (e.Key is Key.Up or Key.Down)
        {
            CardSelection.SelectNeighbor(this, e.Key == Key.Down ? 1 : -1);
            e.Handled = true;
            return;
        }

        if (e.Key != Key.Enter
            || DataContext is not ArchiveCardViewModel { OpenCommand: { } open }
            || !open.CanExecute(null))
        {
            return;
        }

        open.Execute(null);
        e.Handled = true;
    }

    // A click anywhere on the card selects it. A click on Reopen then moves the focus on to that button.
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        Focus();
    }

    // A card TAG badge has no action: marking the left button handled keeps a click or double-click on a badge from reaching
    // the card body (Archive.OpenItem is a double-click on the card body only).
    private void OnTagsMouseLeftButtonDown(object sender, MouseButtonEventArgs e) => e.Handled = true;
}
