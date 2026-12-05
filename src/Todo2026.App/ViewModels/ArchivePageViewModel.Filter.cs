using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Archive;
using Todo2026.Core.Domain;
using Todo2026.Core.Search;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

// The filtering area of the ARCHIVE PAGE (Filter ARCHIVE, ARCH-04, D-01, D-07), modelled on the BACKLOG filter. The field text is
// only what the USER typed: nothing changes until Apply, and the applied query is kept apart from the text, so Enter on a blank
// field can leave the text as it is (2a). The page view model is transient: entering the page again starts with an empty field
// and the whole ARCHIVE (Filter ARCHIVE, Additional Information). The filter never writes: it chooses and orders what Refresh shows.
public sealed partial class ArchivePageViewModel
{
    // The query that produced the list on screen; null means the whole ARCHIVE.
    private FilterQuery? _appliedFilter;

    // The names the "#" suggestions are matched against, as of the last refresh: read once there, matched in memory per keystroke.
    private IReadOnlyList<string> _suggestionNames = [];

    // The caret of the last UpdateSuggestions, where the token to complete was found.
    private int _suggestionCaret;

    private ArchiveSort _sortChoice = ArchiveSort.ArchiveDate;

    // The ITEMs the applied criteria selected at the last refresh, with their scores, and the TAG colors read with them: a change
    // of the sort choice re-orders these and reads nothing (4b). A Reopen removes its ITEM here too, so a re-sort never brings it back.
    private IReadOnlyList<ArchiveMatch> _matches = [];
    private IReadOnlyDictionary<string, string> _colors = new Dictionary<string, string>();

    // What the USER typed in the filter field. Not live: see ApplyFilter.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFilterText))]
    public partial string FilterText { get; set; } = "";

    // The small "x" inside the field shows while there is text to clear.
    public bool HasFilterText => FilterText.Length > 0;

    // True while filtered results are shown instead of the whole ARCHIVE.
    public bool IsFiltered => _appliedFilter is not null;

    // The sort choice of Archive.SortBy (Filter ARCHIVE step 4, D-02). Choosing it re-orders the shown ITEMs without re-evaluating the
    // criteria and without a store read (4b). Relevance is refused while it is not available: the choice stays Archive date.
    public ArchiveSort SortChoice
    {
        get => _sortChoice;
        set
        {
            if (value == ArchiveSort.Relevance && !IsRelevanceAvailable)
            {
                value = ArchiveSort.ArchiveDate;
            }

            if (!SetProperty(ref _sortChoice, value))
            {
                return;
            }

            NotifySortState();
            Reconcile(ArchiveOrdering.Sort(_matches, value, IsRelevanceAvailable), _colors);
        }
    }

    // The two segments of the toggle, for the view's RadioButtons. Unchecking a segment does nothing: checking the other one decides.
    public bool IsArchiveDateSort
    {
        get => SortChoice == ArchiveSort.ArchiveDate;
        set
        {
            if (value)
            {
                SortChoice = ArchiveSort.ArchiveDate;
            }
        }
    }

    public bool IsRelevanceSort
    {
        get => SortChoice == ArchiveSort.Relevance;
        set
        {
            if (value)
            {
                SortChoice = ArchiveSort.Relevance;
            }
        }
    }

    // Relevance is selectable only while the applied criteria carry free text that can be scored (4b, Pitfall 12).
    public bool IsRelevanceAvailable => ArchiveFilter.HasScorableText(_appliedFilter);

    // A filter that matches nothing on an ARCHIVE that has ITEMs (4a, D-05): "No matching items." The filter stays active. On an
    // empty ARCHIVE the empty-ARCHIVE message shows instead.
    public bool HasNoMatches => TotalCount > 0 && IsFiltered && Items.Count == 0;

    // The shared "#" suggestion list of the filter field (Filter ARCHIVE 1a). The view shows it in a popup that never takes the
    // keyboard focus, and feeds it the caret through UpdateSuggestions.
    public TagSuggestionsViewModel Suggestions { get; } = new();

    // Asks the field to move its caret (after a completion the caret goes behind the inserted "#name ").
    public event EventHandler<int>? CaretRequested;

    // Ctrl+F (Filter:Focus): the view focuses the field and selects its text.
    public event EventHandler? FilterFocusRequested;

    public void FocusFilter() => FilterFocusRequested?.Invoke(this, EventArgs.Empty);

    // Called by the view on every text and caret change: the "#" token at the caret opens the list, anything else closes it.
    public void UpdateSuggestions(int caret)
    {
        _suggestionCaret = caret;
        var prefix = TagSuggestions.TryGetTagToken(FilterText, caret, out var token) ? token.Prefix : null;
        Suggestions.Update(_suggestionNames, prefix);
    }

    // Filter ARCHIVE steps 2 to 4: parse and show the matches in the current sort choice. An empty or blank field behaves as Clear
    // for the list, the sort included, and leaves the text as it is (2a). New criteria without free text revert Relevance (5b).
    [RelayCommand]
    private void ApplyFilter()
    {
        Suggestions.Dismiss();
        var query = FilterQuery.Parse(FilterText);
        if (query.IsEmpty)
        {
            TrySetFilter(null, ArchiveSort.ArchiveDate);
            return;
        }

        TrySetFilter(query, SortChoice);
    }

    // 5a: empties the field, sets the sort to Archive date and shows the whole ARCHIVE. When the list cannot be re-read the field
    // keeps the query of the list still on screen, so text, filter, sort and list stay consistent (the WR-03 lesson).
    [RelayCommand]
    private void ClearFilter()
    {
        Suggestions.Dismiss();
        if ((_appliedFilter is not null || SortChoice != ArchiveSort.ArchiveDate) && !TrySetFilter(null, ArchiveSort.ArchiveDate))
        {
            return;
        }

        FilterText = "";
    }

    // Enter in the field (Archive.Filter): a highlighted suggestion is completed into the text and nothing is filtered (research
    // Pitfall 11); otherwise the text is applied as a filter. Completing only edits the field text.
    [RelayCommand]
    private void FilterOrComplete()
    {
        if (!Suggestions.AcceptHighlighted())
        {
            ApplyFilter();
        }
    }

    // Esc in the field (Archive.Filter:Clear): an open suggestion list closes first, keeping the text and the filter state; with
    // no open list Esc clears the filter.
    [RelayCommand]
    private void CloseSuggestionsOrClear()
    {
        if (Suggestions.IsOpen)
        {
            Suggestions.Dismiss();
            return;
        }

        ClearFilter();
    }

    // Replaces the token at the caret by "#name " and puts the caret behind it. The list closes: the caret left the token.
    private void OnSuggestionAccepted(object? sender, string name)
    {
        if (!TagSuggestions.TryGetTagToken(FilterText, _suggestionCaret, out var token))
        {
            return;
        }

        var (text, caret) = TagSuggestions.Complete(FilterText, token, name);
        FilterText = text;
        UpdateSuggestions(caret);
        CaretRequested?.Invoke(this, caret);
    }

    // Shows the list for the given query and sort. Criteria without free text always sort by Archive date (5b). A read failure keeps
    // the previous list, query and sort, and says so once.
    private bool TrySetFilter(FilterQuery? query, ArchiveSort sort)
    {
        var previous = _appliedFilter;
        var previousSort = _sortChoice;
        _appliedFilter = query;
        _sortChoice = ArchiveFilter.HasScorableText(query) ? sort : ArchiveSort.ArchiveDate;
        try
        {
            Refresh();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _appliedFilter = previous;
            _sortChoice = previousSort;
            _notifications.ShowRefreshFailed(ex);
            return false;
        }

        NotifyFilterState();
        return true;
    }

    // The matches and colors of a refresh, and the list in the current sort choice. Called by Refresh once every read succeeded.
    private void ShowMatches(IReadOnlyList<Item> archive, IReadOnlyList<Tag> tags)
    {
        ReadTagData(tags, archive);
        _matches = ArchiveFilter.Evaluate(archive, _appliedFilter);
        Reconcile(ArchiveOrdering.Sort(_matches, _sortChoice, IsRelevanceAvailable), _colors);
    }

    // What depends on the global TAG set: the badge colors and the "#" suggestion names.
    private void ReadTagData(IReadOnlyList<Tag> tags, IReadOnlyList<Item> archive)
    {
        _colors = tags.ToDictionary(tag => Tag.KeyOf(tag.Name), tag => tag.Color);
        _suggestionNames = ArchiveFilter.SuggestionNames(tags, archive);
    }

    // A reopened ITEM leaves the results for good (Filter ARCHIVE, Additional Information).
    private void ForgetMatch(Guid id) => _matches = [.. _matches.Where(match => match.Item.Id != id)];

    private void NotifyFilterState()
    {
        OnPropertyChanged(nameof(IsFiltered));
        OnPropertyChanged(nameof(HasNoMatches));
        OnPropertyChanged(nameof(SortChoice));
        NotifySortState();
    }

    private void NotifySortState()
    {
        OnPropertyChanged(nameof(IsRelevanceAvailable));
        OnPropertyChanged(nameof(IsArchiveDateSort));
        OnPropertyChanged(nameof(IsRelevanceSort));
    }
}
