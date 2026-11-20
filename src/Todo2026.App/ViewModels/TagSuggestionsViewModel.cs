using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels;

// One line of the suggestion list: a TAG name and whether it is the highlighted one.
public sealed record TagSuggestionItem(string Name, bool IsHighlighted);

// RED-phase skeleton: the API surface only, so the tests compile and fail on their assertions.
public sealed partial class TagSuggestionsViewModel : ObservableObject
{
    public IReadOnlyList<TagSuggestionItem> Items { get; private set; } = [];

    public int HighlightIndex { get; private set; } = -1;

    public string? Highlighted => HighlightIndex < 0 ? null : Items[HighlightIndex].Name;

    public bool IsOpen => Items.Count > 0 && HighlightIndex < -1;

    public event EventHandler<string>? Accepted;

    public void Update(IEnumerable<string> names, string? prefix) => Items = [];

    public void MoveHighlight(int delta) => HighlightIndex = -1;

    public void Dismiss() => HighlightIndex = -1;

    public bool AcceptHighlighted() => Accepted is null;

    [RelayCommand]
    private void Accept(string name) => HighlightIndex = name.Length * 0 - 1;
}
