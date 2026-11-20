using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;

namespace Todo2026.App.ViewModels;

// The tag bar of the ITEM PAGE (Add TAG to ITEM, ITEM-03, UI-05). The names in the bar are the Tags of the DRAFT: adding one is one
// page-history step ("Add tag '<name>'"), Save writes them. The TAG itself is created in the global set at once, when the name
// is added (EnsureForItem), and that is no step: undoing the add leaves the TAG in the set (P4-11, research Pitfall 8).
public sealed partial class ItemPageViewModel
{
    private const int StepNameLimit = 40;

    // The color of each TAG by Tag.KeyOf(name), read at page open and after each creation; a name with no TAG has no color.
    private Dictionary<string, string> _tagColors = new(StringComparer.Ordinal);

    // What the USER is typing in the tag bar: "#name" or just "name" (P4-06).
    [ObservableProperty]
    public partial string TagEntryText { get; set; } = "";

    // The badges of the draft's TAGs in order, each with the color of its TAG (neutral when the TAG does not exist).
    public ObservableCollection<TagBadgeViewModel> TagBadges { get; } = [];

    // RED skeletons (compile only): replaced by the implementation in the GREEN commit.
    public TagSuggestionsViewModel Suggestions { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTagHint))]
    public partial string TagHint { get; set; } = "";

    public bool HasTagHint => TagHint.Length > 0;

    public bool IsTagEntryFocused { get; set; }

    [RelayCommand]
    private void SelectSuggestionOrCommit() => _ = Draft;

    [RelayCommand]
    private void CancelTagEntry() => _ = Draft;

    public void PasteTagText(string text) => _ = text.Length + Draft.Title.Length;

    // A terminator (Space, Tab, Enter) after the name. A name that is empty after the "#" adds nothing and the entry stays (4a).
    public void CommitTagEntry()
    {
        var name = TagNameOf(TagEntryText);
        if (name.Length == 0)
        {
            return;
        }

        if (AddTag(name))
        {
            TagEntryText = "";
        }
    }

    // The entry minus one leading "#", trimmed.
    private static string TagNameOf(string text)
    {
        var trimmed = text.Trim();
        return (trimmed.StartsWith('#') ? trimmed[1..] : trimmed).Trim();
    }

    // The one way a name enters the draft: the TAG is ensured in the store first (existing, or created with an unused color), then
    // the draft gains the TAG's own spelling as ONE page step. A name already on the ITEM is no change and no step.
    private bool AddTag(string name)
    {
        Tag tag;
        try
        {
            tag = _tagService.EnsureForItem(name);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // T-4-21: the draft stays exactly as it was.
            _notifications.ShowError("The TAG could not be created", StoreFailure.Describe(ex) + " Your data is unchanged.");
            return false;
        }

        LoadTagColors();
        var shown = tag.Name.Length > StepNameLimit ? tag.Name[..(StepNameLimit - 1)] + "…" : tag.Name;
        Edit($"Add tag '{shown}'", draft => draft with { Tags = draft.Tags.Add(tag.Name) });
        return true;
    }

    // Reads the TAG colors once; a failed read keeps the colors known so far (the badges then show what they showed).
    private void LoadTagColors()
    {
        try
        {
            var colors = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var tag in _tagService.GetAllSorted())
            {
                colors[Tag.KeyOf(tag.Name)] = tag.Color;
            }

            _tagColors = colors;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Not shown: the badges are decoration, the draft and its Tags are unaffected.
        }
    }

    // Rebuilds the badges from the draft only when they differ, so typing in the Title does not touch them.
    private void RefreshTagBadges()
    {
        var wanted = Draft.Tags.Names
            .Select(name => new TagBadgeViewModel(name, _tagColors.GetValueOrDefault(Tag.KeyOf(name))))
            .ToList();
        if (wanted.SequenceEqual(TagBadges))
        {
            return;
        }

        TagBadges.Clear();
        foreach (var badge in wanted)
        {
            TagBadges.Add(badge);
        }
    }
}
