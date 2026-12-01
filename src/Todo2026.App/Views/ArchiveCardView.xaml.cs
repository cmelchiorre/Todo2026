using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

public partial class ArchiveCardView : UserControl
{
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
        if (e.Handled
            || e.Key != Key.Enter
            || Keyboard.Modifiers != ModifierKeys.None
            || !ReferenceEquals(e.OriginalSource, this)
            || DataContext is not ArchiveCardViewModel { OpenCommand: { } open }
            || !open.CanExecute(null))
        {
            return;
        }

        open.Execute(null);
        e.Handled = true;
    }

    // A card TAG badge has no action: marking the left button handled keeps a click or double-click on a badge from reaching
    // the card body (Archive.OpenItem is a double-click on the card body only).
    private void OnTagsMouseLeftButtonDown(object sender, MouseButtonEventArgs e) => e.Handled = true;
}
