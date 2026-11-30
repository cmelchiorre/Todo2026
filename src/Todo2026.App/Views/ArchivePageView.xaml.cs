using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

public partial class ArchivePageView : UserControl
{
    private const string ReopenButtonId = "Archive.Card.Reopen";

    public ArchivePageView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    // Follows the current view model only: the old one is unsubscribed, so a replaced page never drives this view.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is ArchivePageViewModel old)
        {
            old.ReopenFocusRequested -= OnReopenFocusRequested;
        }

        if (e.NewValue is ArchivePageViewModel current)
        {
            current.ReopenFocusRequested += OnReopenFocusRequested;
        }
    }

    // Deferred to ApplicationIdle: the confirmation dialog gives the focus back to its invoker at ContextIdle (DialogOverlay), and
    // that invoker, the Reopen button of the card that just left, no longer exists, so its fallback would move the focus. Running
    // after it, this is the last word on where the focus goes (D-14).
    private void OnReopenFocusRequested(object? sender, int index) =>
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => FocusAfterReopen(index)));

    // D-14: the Reopen button of the card now at the index the reopened card had (the next card), else of the previous card, else
    // the first focusable element of the page (plan 06-08 makes that the filter field). The list is virtualized, so the card is
    // realized first through the panel (Pitfall 6): a card off screen has no container until it is brought into view.
    private void FocusAfterReopen(int index)
    {
        if (DataContext is not ArchivePageViewModel page || !IsLoaded)
        {
            return;
        }

        if (page.Items.Count > 0 && ReopenButtonAt(Math.Min(index, page.Items.Count - 1)) is { } button && button.Focus())
        {
            return;
        }

        MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    private Button? ReopenButtonAt(int index)
    {
        if (CardList.ItemContainerGenerator.ContainerFromIndex(index) is null
            && FindDescendant<VirtualizingStackPanel>(CardList, panel => panel.IsItemsHost) is { } panel)
        {
            panel.BringIndexIntoViewPublic(index);
            CardList.UpdateLayout();
        }

        return CardList.ItemContainerGenerator.ContainerFromIndex(index) is DependencyObject container
            ? FindDescendant<Button>(container, button => AutomationProperties.GetAutomationId(button) == ReopenButtonId)
            : null;
    }

    private static T? FindDescendant<T>(DependencyObject root, Func<T, bool> match)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found && match(found))
            {
                return found;
            }

            if (FindDescendant(child, match) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }
}
