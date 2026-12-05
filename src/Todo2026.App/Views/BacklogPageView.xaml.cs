using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.Views.Reorder;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

public partial class BacklogPageView : UserControl
{
    private readonly List<KeyBinding> _filterBindings = [];

    public BacklogPageView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;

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
            () => DataContext is not BacklogPageViewModel { IsDialogOpen: false, Suggestions.IsOpen: false });
    }

    // The drag controller of this page (BKLG-10); it exists while the view is loaded.
    public CardReorderController? Reorder { get; private set; }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Reorder ??= new CardReorderController(
            Scroller,
            CardList,
            (id, target) => (DataContext as BacklogPageViewModel)?.MoveItemCommand.Execute(new MoveRequest(id, target)));
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Reorder?.Detach();
        Reorder = null;
    }

    // Follows the current view model only: the old one is unsubscribed, so a replaced page never drives this view.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is BacklogPageViewModel old)
        {
            old.RevealRequested -= OnRevealRequested;
            old.CaretRequested -= OnCaretRequested;
            old.FilterFocusRequested -= OnFilterFocusRequested;
        }

        foreach (var binding in _filterBindings)
        {
            FilterBox.InputBindings.Remove(binding);
        }

        _filterBindings.Clear();

        if (e.NewValue is BacklogPageViewModel current)
        {
            current.RevealRequested += OnRevealRequested;
            current.CaretRequested += OnCaretRequested;
            current.FilterFocusRequested += OnFilterFocusRequested;

            // Enter and Esc in the filter field come from the Backlog.Filter rows of the registry (DC-10), never from XAML.
            // Enter completes a highlighted suggestion before it filters (research Pitfall 11).
            AddFilterBindings(ActionKeyBindings.CreateScoped(ActionRegistry.BacklogFilter, current.FilterOrCompleteCommand));
            // Esc closes an open suggestion list first, then clears the filter (P4-02).
            AddFilterBindings(ActionKeyBindings.CreateScoped(ActionRegistry.BacklogFilterClear, current.CloseSuggestionsOrClearCommand));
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

    private void UpdateSuggestions() => (DataContext as BacklogPageViewModel)?.UpdateSuggestions(FilterBox.CaretIndex);

    private void OnCaretRequested(object? sender, int caret) => FilterBox.CaretIndex = caret;

    private void OnFilterFocusRequested(object? sender, EventArgs e)
    {
        FilterBox.Focus();
        FilterBox.SelectAll();
    }

    private void OnFilterPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not BacklogPageViewModel { Suggestions.IsOpen: true } page || e.Key is not (Key.Up or Key.Down))
        {
            return;
        }

        page.Suggestions.MoveHighlight(e.Key == Key.Down ? 1 : -1);
        e.Handled = true;
    }

    private void OnRevealRequested(object? sender, Guid itemId)
    {
        // A card that was just re-inserted has no container until the next layout pass (research Pitfall 10).
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => Reveal(itemId)));
    }

    private void Reveal(Guid itemId)
    {
        if (DataContext is not BacklogPageViewModel page)
        {
            return;
        }

        var card = page.Items.FirstOrDefault(candidate => candidate.Id == itemId);
        if (card is null || CardList.ItemContainerGenerator.ContainerFromItem(card) is not FrameworkElement container)
        {
            return;
        }

        container.BringIntoView();
        if (FindCardView(container) is { } cardView)
        {
            cardView.PlayHighlight();
        }
    }

    private static BacklogCardView? FindCardView(DependencyObject root)
    {
        if (root is BacklogCardView found)
        {
            return found;
        }

        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var match = FindCardView(System.Windows.Media.VisualTreeHelper.GetChild(root, i));
            if (match is not null)
            {
                return match;
            }
        }

        return null;
    }
}
