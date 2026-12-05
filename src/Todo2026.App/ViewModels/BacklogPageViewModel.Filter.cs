using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Core.Search;
using Todo2026.Core.Tags;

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
        Suggestions.Dismiss();
        var previous = _appliedFilter;
        var query = FilterQuery.Parse(FilterText);
        _appliedFilter = query.IsEmpty ? null : query;
        RefreshFiltered(previous);
    }

    // The shared "#" suggestion list of the filter field (Filter BACKLOG 1a). The view shows it in a popup that never takes the
    // keyboard focus, and feeds it the caret through UpdateSuggestions.
    public TagSuggestionsViewModel Suggestions { get; } = new();

    // Asks the field to move its caret (after a completion the caret goes behind the inserted "#name ").
    public event EventHandler<int>? CaretRequested;

    // Ctrl+F (Filter:Focus): the view focuses the field and selects its text.
    public event EventHandler? FilterFocusRequested;

    public void FocusFilter() => FilterFocusRequested?.Invoke(this, EventArgs.Empty);

    // The TAG names as of the last refresh: read once there, matched in memory per keystroke (T-4-33).
    private IReadOnlyList<string> _tagNames = [];

    // The caret of the last UpdateSuggestions, where the token to complete was found.
    private int _suggestionCaret;

    private void SetTagNames(IReadOnlyList<string> names) => _tagNames = names;

    // Called by the view on every text and caret change: the "#" token at the caret opens the list, anything else closes it.
    public void UpdateSuggestions(int caret)
    {
        _suggestionCaret = caret;
        var prefix = TagSuggestions.TryGetTagToken(FilterText, caret, out var token) ? token.Prefix : null;
        Suggestions.Update(_tagNames, prefix);
    }

    // FilterOrCompleteCommand: Enter in the field (Backlog.Filter): a highlighted suggestion is completed into the text and nothing is filtered
    // (research Pitfall 11); otherwise the text is applied as a filter. Completing only edits the field text.
    [RelayCommand]
    private void FilterOrComplete()
    {
        if (!Suggestions.AcceptHighlighted())
        {
            ApplyFilter();
        }
    }

    // CloseSuggestionsOrClearCommand: Esc in the field (Backlog.Filter:Clear, P4-02): an open suggestion list closes first, keeping the text and the filter
    // state; with no open list Esc clears the filter.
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

    // BKLG-13: empties the field and shows the whole BACKLOG in the current ordering. When the list cannot be re-read,
    // RefreshFiltered keeps the previous filter, so the field gets the text of that filter back: text, filter and list stay
    // consistent (D-30, Phase 4 review WR-03).
    [RelayCommand]
    private void ClearFilter()
    {
        var previous = _appliedFilter;
        var previousText = FilterText;
        FilterText = "";
        _appliedFilter = null;
        if (previous is not null)
        {
            RefreshFiltered(previous);
            if (_appliedFilter is not null)
            {
                FilterText = previousText;
            }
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
