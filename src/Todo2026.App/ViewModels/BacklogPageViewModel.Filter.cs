using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Core.Search;

namespace Todo2026.App.ViewModels;

// The BACKLOG filter (Filter BACKLOG, BKLG-11, BKLG-13, BKLG-14). The field text is only what the USER typed: nothing
// changes until Apply, and the applied query is kept apart from the text so Enter on a blank field can leave the text as it is.
// The filter never writes: it chooses and orders what Refresh shows.
public sealed partial class BacklogPageViewModel
{
    // The query that produced the list on screen; null means the whole BACKLOG in its persisted ordering.
    private FilterQuery? _appliedFilter;

    // What the USER typed in the filter field. Not live: see ApplyFilter.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFilterText))]
    public partial string FilterText { get; set; } = "";

    // The small "x" inside the field shows while there is text to clear.
    public bool HasFilterText => FilterText.Length > 0;

    // The number of ITEMs on the BACKLOG, filtered or not, as of the last refresh.
    public int TotalCount { get; private set; }

    // True while filtered results are shown instead of the whole BACKLOG.
    public bool IsFiltered => _appliedFilter is not null;

    // A filter that matches nothing on a BACKLOG that has ITEMs (BKLG-14): "No matching items." The filter stays active.
    public bool HasNoMatches => TotalCount > 0 && IsFiltered && Items.Count == 0;

    // Both ordering actions are available only on the whole BACKLOG.
    private bool CanReorder() => !IsFiltered;

    // Filter BACKLOG steps 2 to 5: parse and show the matches. An empty or blank field shows the whole BACKLOG and leaves
    // the text as it is (alternate flow 2a).
    [RelayCommand]
    private void ApplyFilter()
    {
        var previous = _appliedFilter;
        var query = FilterQuery.Parse(FilterText);
        _appliedFilter = query.IsEmpty ? null : query;
        RefreshFiltered(previous);
    }

    // RED-phase skeleton: the API surface only, so the tests compile and fail on their assertions.
    public TagSuggestionsViewModel Suggestions { get; } = new();

    public event EventHandler<int>? CaretRequested;

    public void UpdateSuggestions(int caret) => CaretRequested?.Invoke(this, caret * 0 - 1);

    [RelayCommand]
    private void FilterOrComplete() => Suggestions.MoveHighlight(0);

    // BKLG-13: empties the field and shows the whole BACKLOG in the current ordering.
    [RelayCommand]
    private void ClearFilter()
    {
        var previous = _appliedFilter;
        FilterText = "";
        _appliedFilter = null;
        if (previous is not null)
        {
            RefreshFiltered(previous);
        }
    }

    // A read failure after a filter action keeps the previous list and the previous query, and says so once.
    private void RefreshFiltered(FilterQuery? previous)
    {
        var changed = !ReferenceEquals(previous, _appliedFilter);
        try
        {
            Refresh();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _appliedFilter = previous;
            _notifications.ShowRefreshFailed(ex);
            changed = false;
        }

        if (changed)
        {
            NotifyFilterState();
        }
    }

    // The ITEMs the query selects, ranked. The Contents are read as plain text through the XmlReader walk, never as a
    // FlowDocument (T-4-19), and link captions and targets are not part of it (architectural-decisions 1.4).
    private static List<Item> Match(IReadOnlyList<Item> ordered, FilterQuery query)
    {
        var searchable = ordered.Select(item => SearchableItem.From(item, ContentsXaml.ToPlainText(item.Contents))).ToList();
        var byId = ordered.ToDictionary(item => item.Id);
        return [.. BacklogFilter.Apply(searchable, query).Select(id => byId[id])];
    }

    private void NotifyListState()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(HasNoMatches));
    }

    private void NotifyFilterState()
    {
        OnPropertyChanged(nameof(IsFiltered));
        OnPropertyChanged(nameof(HasNoMatches));
        ApplyDefaultOrderCommand.NotifyCanExecuteChanged();
        MoveItemCommand.NotifyCanExecuteChanged();
    }
}
