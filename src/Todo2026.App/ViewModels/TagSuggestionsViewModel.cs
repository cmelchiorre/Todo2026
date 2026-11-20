using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

// One line of the suggestion list: a TAG name and whether it is the highlighted one.
public sealed record TagSuggestionItem(string Name, bool IsHighlighted)
{
    // What UI Automation reads as ItemStatus.
    public string Status => IsHighlighted ? "Highlighted" : "";
}

// The TAG suggestion state shared by the BACKLOG filter field (Filter BACKLOG 1a) and the ITEM PAGE tag bar (Add TAG to ITEM).
// It knows nothing about the input it serves: the host feeds it the names and the typed prefix, forwards Up/Down to
// MoveHighlight, and reacts to Accepted by editing its own text. The list is only a view of the TAG names: nothing here writes.
public sealed partial class TagSuggestionsViewModel : ObservableObject
{
    // The prefix of the last Update (null when the caret is not in a token), and whether the USER closed the list for it.
    private string? _prefix;
    private bool _dismissed;

    public IReadOnlyList<TagSuggestionItem> Items { get; private set; } = [];

    // Index of the highlighted item; -1 means none (a freshly opened list has no highlight, so Enter keeps its normal meaning).
    public int HighlightIndex { get; private set; } = -1;

    public string? Highlighted => HighlightIndex < 0 ? null : Items[HighlightIndex].Name;

    // The list is shown while it has items and the USER did not close it for the current prefix.
    public bool IsOpen => Items.Count > 0 && !_dismissed;

    // Raised with the TAG name when a suggestion is accepted (click or Enter on the highlight).
    public event EventHandler<string>? Accepted;

    // Matches the names against the prefix (the text after "#", without it); a null prefix means no token and closes the list.
    // A changed prefix clears a dismissal and the highlight; the same prefix keeps both, so a caret move or a refresh does
    // not reopen a list the USER closed.
    public void Update(IEnumerable<string> names, string? prefix)
    {
        ArgumentNullException.ThrowIfNull(names);

        var wasOpen = IsOpen;
        var prefixChanged = !string.Equals(prefix, _prefix, StringComparison.Ordinal);
        _prefix = prefix;
        if (prefixChanged)
        {
            _dismissed = false;
        }

        var matches = prefix is null ? [] : TagSuggestions.Match(names, prefix);
        var highlightedName = prefixChanged ? null : Highlighted;
        var highlight = highlightedName is null ? -1 : IndexOf(matches, highlightedName);
        SetState(matches, highlight);

        if (wasOpen != IsOpen)
        {
            OnPropertyChanged(nameof(IsOpen));
        }
    }

    // Up or Down while the list is open: the highlight starts from none and stays inside the list.
    public void MoveHighlight(int delta)
    {
        if (!IsOpen)
        {
            return;
        }

        var next = Math.Clamp(HighlightIndex + delta, 0, Items.Count - 1);
        if (next != HighlightIndex)
        {
            SetState([.. Items.Select(item => item.Name)], next);
        }
    }

    // Esc closes only the list; it stays closed until the typed prefix changes.
    public void Dismiss()
    {
        if (!IsOpen)
        {
            return;
        }

        _dismissed = true;
        SetState([.. Items.Select(item => item.Name)], -1);
        OnPropertyChanged(nameof(IsOpen));
    }

    // Enter on the highlighted suggestion; false (and nothing raised) when none is highlighted.
    public bool AcceptHighlighted()
    {
        if (!IsOpen || Highlighted is not { } name)
        {
            return false;
        }

        Accepted?.Invoke(this, name);
        return true;
    }

    // A click on a suggestion.
    [RelayCommand]
    private void Accept(string name) => Accepted?.Invoke(this, name);

    private void SetState(IReadOnlyList<string> names, int highlight)
    {
        Items = [.. names.Select((name, index) => new TagSuggestionItem(name, index == highlight))];
        HighlightIndex = highlight;
        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(HighlightIndex));
        OnPropertyChanged(nameof(Highlighted));
    }

    private static int IndexOf(IReadOnlyList<string> names, string name)
    {
        for (var i = 0; i < names.Count; i++)
        {
            if (string.Equals(names[i], name, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
