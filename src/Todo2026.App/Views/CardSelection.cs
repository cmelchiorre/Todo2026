using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Todo2026.App.Views;

// Up and Down on a focused card, shared by the BACKLOG and ARCHIVE cards.
internal static class CardSelection
{
    // Focuses the card before or after this one in the order of the list that hosts them; nothing at either end.
    public static void SelectNeighbor(FrameworkElement card, int offset)
    {
        if (VisualTreeHelper.GetParent(card) is not ContentPresenter container
            || ItemsControl.ItemsControlFromItemContainer(container) is not { } list)
        {
            return;
        }

        var index = list.ItemContainerGenerator.IndexFromContainer(container) + offset;
        if (index < 0 || index >= list.Items.Count)
        {
            return;
        }

        // A virtualized list (ARCHIVE) may have no container yet for a card outside the view.
        if (list.ItemContainerGenerator.ContainerFromIndex(index) is null
            && VisualTreeHelper.GetParent(container) is VirtualizingPanel panel)
        {
            panel.BringIndexIntoViewPublic(index);
            list.UpdateLayout();
        }

        if (list.ItemContainerGenerator.ContainerFromIndex(index) is { } target
            && VisualTreeHelper.GetChildrenCount(target) > 0
            && VisualTreeHelper.GetChild(target, 0) is FrameworkElement neighbor)
        {
            neighbor.Focus();
            neighbor.BringIntoView();
        }
    }
}
