using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

// The tag bar of the ITEM PAGE (Add TAG to ITEM, ITEM-03, UI-05). The names in the bar are the Tags of the DRAFT: adding one is one
// page-history step ("Add tag '<name>'"), Save writes them. The TAG itself is created in the global set at once, when the name
// is added (EnsureForItem), and that is no step: undoing the add leaves the TAG in the set (P4-11, research Pitfall 8).
public sealed partial class ItemPageViewModel
{
    private const int StepNameLimit = 40;

    // The color of each TAG by Tag.KeyOf(name), and the TAG names for the suggestions: read at page open and after each creation.
    private Dictionary<string, string> _tagColors = new(StringComparer.Ordinal);
    private IReadOnlyList<string> _tagNames = [];

    // What the USER is typing in the tag bar: "#name" or just "name" (P4-06).
    [ObservableProperty]
    public partial string TagEntryText { get; set; } = "";

    // The badges of the draft's TAGs in order, each with the color of its TAG (neutral when the TAG does not exist).
    public ObservableCollection<TagBadgeViewModel> TagBadges { get; } = [];

    // The shared suggestion list under the entry (the popup never takes the keyboard focus).
    public TagSuggestionsViewModel Suggestions { get; } = new();

    // The TagRules message of the last name that was not added; empty until then and again as soon as the entry changes.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTagHint))]
    public partial string TagHint { get; set; } = "";

    public bool HasTagHint => TagHint.Length > 0;

    // Set by the view while the entry holds the keyboard focus: the undo shortcuts then act on the entry only.
    public bool IsTagEntryFocused { get; set; }

    // False on a page opened for viewing (D-10): the tag entry and every badge "x" are disabled, and no tag command changes
    // anything (the TAGs of the ITEM are shown, never edited).
    public bool IsTagEntryEnabled => CanModifyTags();

    private bool CanModifyTags() => !IsReadOnly;

    partial void OnTagEntryTextChanged(string value)
    {
        TagHint = "";
        UpdateTagSuggestions(value);
        CancelTagEntryCommand.NotifyCanExecuteChanged();
    }

    // The prefix is the entry minus one leading "#"; an empty entry, or one with whitespace in it (a paste), has no list. A viewed
    // page never opens the list.
    private void UpdateTagSuggestions(string text)
    {
        var prefix = !CanModifyTags() || text.Length == 0 || text.Any(char.IsWhiteSpace) ? null : text.StartsWith('#') ? text[1..] : text;
        Suggestions.Update(_tagNames, prefix);
    }

    private void OnSuggestionsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TagSuggestionsViewModel.IsOpen))
        {
            CancelTagEntryCommand.NotifyCanExecuteChanged();
        }
    }

    // Enter in the entry (EditItem.AddTag:SelectExisting): a highlighted suggestion is added; otherwise the typed name.
    [RelayCommand(CanExecute = nameof(CanModifyTags))]
    private void SelectSuggestionOrCommit()
    {
        if (!Suggestions.AcceptHighlighted())
        {
            CommitTagEntry();
        }
    }

    // Esc in the entry (EditItem.AddTag:Cancel, P4-02): an open list closes first, then the entry is cleared and nothing is added.
    // With nothing to cancel the command is unavailable, so the key reaches the page's Close (Esc).
    [RelayCommand(CanExecute = nameof(CanCancelTagEntry))]
    private void CancelTagEntry()
    {
        if (Suggestions.IsOpen)
        {
            Suggestions.Dismiss();
            return;
        }

        TagEntryText = "";
    }

    private bool CanCancelTagEntry() => CanModifyTags() && (Suggestions.IsOpen || TagEntryText.Length > 0);

    // A suggestion was accepted (Enter on the highlight, or a click): it goes through the same add path as a typed name.
    private void OnSuggestionAccepted(object? sender, string name)
    {
        if (!CanModifyTags())
        {
            return;
        }

        var error = AddTag(name);
        if (error is null)
        {
            TagEntryText = "";
        }
        else
        {
            TagHint = error;
        }
    }

    // A terminator (Space, Tab, Enter) after the name. Whitespace inside the text ends each name in turn. A name that is empty
    // after the "#" adds nothing and the entry stays (4a).
    public void CommitTagEntry() => CommitTagText(TagEntryText, commitLast: true);

    // Pasted text with whitespace in it (the view cancels the paste and hands over the resulting entry text): every piece that
    // whitespace ended is added in order, and an unfinished last piece stays in the entry to be completed.
    public void PasteTagText(string text) => CommitTagText(text, commitLast: false);

    private void CommitTagText(string text, bool commitLast)
    {
        // A viewed page adds nothing and creates no TAG in the global set (D-10, T-06-11).
        if (!CanModifyTags())
        {
            return;
        }

        var pieces = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var unfinished = !commitLast && pieces.Length > 0 && !char.IsWhiteSpace(text[^1]);
        var complete = unfinished ? pieces.Length - 1 : pieces.Length;

        var added = false;
        for (var i = 0; i < complete; i++)
        {
            var name = TagNameOf(pieces[i]);
            if (name.Length == 0)
            {
                continue;
            }

            if (AddTag(name) is { } error)
            {
                // The names before it are in; this one and the rest stay in the entry, with the reason below it.
                TagEntryText = string.Join(' ', pieces[i..]);
                TagHint = error;
                return;
            }

            added = true;
        }

        TagEntryText = added ? (unfinished ? pieces[^1] : "") : text;
    }

    // One piece minus one leading "#", trimmed.
    private static string TagNameOf(string text)
    {
        var trimmed = text.Trim();
        return (trimmed.StartsWith('#') ? trimmed[1..] : trimmed).Trim();
    }

    // The one way a name enters the draft: the name is checked against TagRules, the TAG is ensured in the store (existing, or
    // created with an unused color), then the draft gains the TAG's own spelling as ONE page step. A name already on the ITEM is
    // no change and no step. Returns null when the name is in, otherwise the text to show under the bar ("" when a notice already
    // told the USER, T-4-21: the draft stays exactly as it was).
    private string? AddTag(string name)
    {
        if (TagRules.NewNameError(name) is { } rule)
        {
            return rule;
        }

        Tag tag;
        try
        {
            tag = _tagService.EnsureForItem(name);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The TAG could not be created", StoreFailure.Describe(ex) + " Your data is unchanged.");
            return "";
        }

        LoadTagColors();

        // The re-read may have failed: the TAG that EnsureForItem returned is known, so its own color and name are patched in
        // and the badge is never shown neutral by mistake (D-30, Phase 4 review IN-01).
        _tagColors[Tag.KeyOf(tag.Name)] = tag.Color;
        if (!_tagNames.Contains(tag.Name, StringComparer.Ordinal))
        {
            _tagNames = [.. _tagNames, tag.Name];
        }

        Edit($"Add tag '{ShortTagName(tag.Name)}'", draft => draft with { Tags = draft.Tags.Add(tag.Name) });
        return null;
    }

    // The "x" of a badge (EditItem.RemoveTag, Remove TAG from ITEM): the TAG leaves the DRAFT only, as one page step, with no
    // confirmation. The TAG itself stays in the global set, and Undo puts it back at its position (D-OPEN-5). A name that is not
    // on the ITEM is no change and no step.
    [RelayCommand(CanExecute = nameof(CanModifyTags))]
    private void RemoveTag(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Edit($"Remove tag '{ShortTagName(name)}'", draft => draft with { Tags = draft.Tags.Remove(name) });
    }

    // Dragging a badge to a new position (EditItem.ReorderTags, Order TAGs): the TAG ends at targetIndex of the resulting list (zero-
    // based) as one page step, named with the TAG (D-OPEN-5). A target that leaves the order as it was is no change and no step
    // (1a), and so is a name that is not on the ITEM. The view calls this once, when the badge is dropped.
    public void MoveTag(string name, int targetIndex)
    {
        ArgumentNullException.ThrowIfNull(name);
        Edit($"Move tag '{ShortTagName(name)}'", draft => draft with { Tags = draft.Tags.Move(name, targetIndex) });
    }

    private static string ShortTagName(string name) =>
        name.Length > StepNameLimit ? name[..(StepNameLimit - 1)] + "…" : name;

    // Reads the TAGs once; a failed read keeps what is known so far (the badges then show what they showed).
    private void LoadTagColors()
    {
        try
        {
            var all = _tagService.GetAllSorted();
            var colors = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var tag in all)
            {
                colors[Tag.KeyOf(tag.Name)] = tag.Color;
            }

            _tagColors = colors;
            _tagNames = [.. all.Select(tag => tag.Name)];
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Not shown: the badges and suggestions are decoration, the draft and its Tags are unaffected.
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
