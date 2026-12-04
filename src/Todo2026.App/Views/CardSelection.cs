using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

// Card selection by keyboard, shared by the BACKLOG and ARCHIVE pages.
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

        Select(list, list.ItemContainerGenerator.IndexFromContainer(container) + offset);
    }

    // Selects the card the page's view model asks for, once, when the view appears. Deferred to ApplicationIdle: after the
    // unsaved-changes dialog, DialogOverlay moves the focus at ContextIdle, and this must have the last word.
    public static void SelectPendingOnLoad(FrameworkElement page, ItemsControl list)
    {
        page.Loaded += (_, _) => page.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            if (page.IsLoaded && page.DataContext is ICardPage { PendingSelection: { } itemId } cards)
            {
                cards.PendingSelection = null;
                Select(list, cards.IndexOfItem(itemId));
            }
        }));
    }

    // Down while no card is selected selects the top card. It listens on the window, because the focus is then usually outside
    // the page (the navigation menu, or nowhere), and only while the page is loaded. It stays out of the way while the page is
    // busy with the key itself: an open dialog or TAG suggestion list.
    public static void SelectFirstOnDown(FrameworkElement page, ItemsControl list, Func<bool> isBlocked)
    {
        Window? window = null;

        void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Handled
                || e.Key != Key.Down
                || Keyboard.Modifiers != ModifierKeys.None
                || list.IsKeyboardFocusWithin
                || !list.IsVisible
                || isBlocked())
            {
                return;
            }

            e.Handled = Select(list, 0);
        }

        void Detach()
        {
            if (window is not null)
            {
                window.PreviewKeyDown -= OnPreviewKeyDown;
                window = null;
            }
        }

        page.Loaded += (_, _) =>
        {
            Detach();
            window = Window.GetWindow(page);
            if (window is not null)
            {
                window.PreviewKeyDown += OnPreviewKeyDown;
            }
        };
        page.Unloaded += (_, _) => Detach();
    }

    // Focuses the card at this index and scrolls it into view; false when there is none.
    private static bool Select(ItemsControl list, int index)
    {
        if (index < 0 || index >= list.Items.Count)
        {
            return false;
        }

        // A virtualized list (ARCHIVE) may have no container yet for a card outside the view.
        if (list.ItemContainerGenerator.ContainerFromIndex(index) is null && FindItemsHost(list) is { } panel)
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
            return true;
        }

        return false;
    }

    private static VirtualizingPanel? FindItemsHost(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is VirtualizingPanel { IsItemsHost: true } panel)
            {
                return panel;
            }

            if (FindItemsHost(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }
}
