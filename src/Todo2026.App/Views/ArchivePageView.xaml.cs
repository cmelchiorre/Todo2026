using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;
using Todo2026.Core.Archive;

namespace Todo2026.App.Views;

public partial class ArchivePageView : UserControl
{
    private const string ReopenButtonId = "Archive.Card.Reopen";

    private readonly List<KeyBinding> _filterBindings = [];

    public ArchivePageView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;

        // The "#" suggestions follow the text and the caret of the field; Up and Down move the highlight only while the list is open.
        FilterBox.TextChanged += (_, _) => UpdateSuggestions();
        FilterBox.SelectionChanged += (_, _) => UpdateSuggestions();
        FilterBox.PreviewKeyDown += OnFilterPreviewKeyDown;

        // Back from the ITEM PAGE, the card of the ITEM it showed is selected again.
        CardSelection.SelectPendingOnLoad(this, CardList);

        // Down with no card selected selects the top card.
        CardSelection.SelectFirstOnDown(
            this,
            CardList,
            () => DataContext is not ArchivePageViewModel { IsDialogOpen: false, Suggestions.IsOpen: false });
        SortBy.PreviewKeyDown += OnSortByPreviewKeyDown;
    }

    // Follows the current view model only: the old one is unsubscribed, so a replaced page never drives this view.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is ArchivePageViewModel old)
        {
            old.ReopenFocusRequested -= OnReopenFocusRequested;
            old.DeleteFocusRequested -= OnDeleteFocusRequested;
            old.CaretRequested -= OnCaretRequested;
            old.FilterFocusRequested -= OnFilterFocusRequested;
        }

        foreach (var binding in _filterBindings)
        {
            FilterBox.InputBindings.Remove(binding);
        }

        _filterBindings.Clear();

        if (e.NewValue is ArchivePageViewModel current)
        {
            current.ReopenFocusRequested += OnReopenFocusRequested;
            current.DeleteFocusRequested += OnDeleteFocusRequested;
            current.CaretRequested += OnCaretRequested;
            current.FilterFocusRequested += OnFilterFocusRequested;

            // Enter and Esc in the filter field come from the Archive.Filter rows of the registry (DC-10), never from XAML.
            // Enter completes a highlighted suggestion before it filters (research Pitfall 11); Esc closes an open suggestion list
            // first, then clears the filter.
            AddFilterBindings(ActionKeyBindings.CreateScoped(ActionRegistry.ArchiveFilter, current.FilterOrCompleteCommand));
            AddFilterBindings(ActionKeyBindings.CreateScoped(ActionRegistry.ArchiveFilterClear, current.CloseSuggestionsOrClearCommand));
        }
    }

    private void AddFilterBindings(IReadOnlyList<KeyBinding> bindings)
    {
        foreach (var binding in bindings)
        {
            FilterBox.InputBindings.Add(binding);
            _filterBindings.Add(binding);
        }
    }

    private void UpdateSuggestions() => (DataContext as ArchivePageViewModel)?.UpdateSuggestions(FilterBox.CaretIndex);

    private void OnCaretRequested(object? sender, int caret) => FilterBox.CaretIndex = caret;

    private void OnFilterFocusRequested(object? sender, EventArgs e)
    {
        FilterBox.Focus();
        FilterBox.SelectAll();
    }

    // D-02: Left and Right switch the segment of the sort toggle (a pointer-free path, §1.10), and the keyboard focus follows the
    // chosen segment, the toggle's only Tab stop. With two segments both arrows go to the other one; while Relevance is disabled
    // the choice stays Archive date. The arrows are handled here, so they never leave the toggle.
    private void OnSortByPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not ArchivePageViewModel page || e.Key is not (Key.Left or Key.Right))
        {
            return;
        }

        e.Handled = true;
        page.SortChoice = page.SortChoice == ArchiveSort.ArchiveDate ? ArchiveSort.Relevance : ArchiveSort.ArchiveDate;
        (page.SortChoice == ArchiveSort.Relevance ? SortByRelevance : SortByArchiveDate).Focus();
    }

    private void OnFilterPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not ArchivePageViewModel { Suggestions.IsOpen: true } page || e.Key is not (Key.Up or Key.Down))
        {
            return;
        }

        page.Suggestions.MoveHighlight(e.Key == Key.Down ? 1 : -1);
        e.Handled = true;
    }

    // Deferred to ApplicationIdle: the confirmation dialog gives the focus back to its invoker at ContextIdle (DialogOverlay), and
    // that invoker, the Reopen button of the card that just left, no longer exists, so its fallback would move the focus. Running
    // after it, this is the last word on where the focus goes (D-14).
    private void OnReopenFocusRequested(object? sender, int index) =>
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => FocusAfterReopen(index)));

    // After a deletion the next card is selected, else the previous one, else the filter field takes the focus. Deferred like the
    // Reopen focus, so it runs after the focus return of the dialog.
    private void OnDeleteFocusRequested(object? sender, int index) =>
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            if (DataContext is ArchivePageViewModel page && IsLoaded
                && !CardSelection.Select(CardList, Math.Min(index, page.Items.Count - 1)))
            {
                FilterBox.Focus();
            }
        }));

    // D-14: the Reopen button of the card now at the index the reopened card had (the next card), else of the previous card, else
    // the filter field, which is always shown. The list is virtualized, so the card is realized first through the panel
    // (Pitfall 6): a card off screen has no container until it is brought into view.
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

        if (!FilterBox.Focus())
        {
            MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }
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
