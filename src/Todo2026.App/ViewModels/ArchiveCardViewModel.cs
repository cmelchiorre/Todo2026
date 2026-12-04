using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.Core.Domain;

namespace Todo2026.App.ViewModels;

// One card of the ARCHIVE (Show ARCHIVE PAGE, D-03): Title, Description, the TAG badges and the ArchivedDate. A calm, neutral
// card: no Status, no expiry, no grip, no Status or Archive/Delete button; its one control is the Reopen button (deleting is a key, Ctrl+Delete). The id is the identity: the page reconciles cards by
// id and calls Update on survivors, so a recycled container always shows the current values.
public sealed partial class ArchiveCardViewModel : ObservableObject
{
    // The page the card belongs to; the card actions (Open for viewing, Reopen) go through it.
    private readonly ArchivePageViewModel _owner;

    public ArchiveCardViewModel(Item item, ArchivePageViewModel owner, IReadOnlyDictionary<string, string> tagColors)
    {
        _owner = owner;
        Id = item.Id;
        Update(item, tagColors);
    }

    public Guid Id { get; }

    // Shown exactly as stored: no trimming, no normalization (ARCH-01).
    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDescription))]
    public partial string Description { get; private set; } = "";

    public bool HasDescription => !string.IsNullOrEmpty(Description);

    // The full text for the tooltip of the clipped Description; null when there is none.
    [ObservableProperty]
    public partial string? DescriptionToolTip { get; private set; }

    // The ITEM's TAG names as badges, in the ITEM's order and spelled as the ITEM carries them. A name whose TAG no longer
    // exists gets no color and renders neutral (ARCH-08, D-04); a name differing from a TAG only in case takes that TAG's color.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTags))]
    public partial IReadOnlyList<TagBadgeViewModel> Badges { get; private set; } = [];

    public bool HasTags => Badges.Count > 0;

    // "Archived <short date>" in the USER's short date format (D-03, DateText).
    [ObservableProperty]
    public partial string ArchivedText { get; private set; } = "";

    // Archive.OpenItem: a double-click on the card body opens the ITEM for viewing (Open ITEM for Viewing 1).
    [RelayCommand]
    private void Open() => _owner.OpenItem(Id);

    // Archive.ReopenItem: the circular Reopen button of the card asks first, then puts the ITEM back on the BACKLOG (Reopen ITEM).
    [RelayCommand]
    private Task Reopen() => _owner.ReopenAsync(Id);

    // Archive.DeleteItem: Ctrl+Delete on the selected card asks first, then deletes the ITEM for good (Delete ARCHIVED ITEM).
    [RelayCommand]
    private Task Delete() => _owner.DeleteAsync(Id);

    // The colors are the TAG colors keyed by Tag.KeyOf(name).
    public void Update(Item item, IReadOnlyDictionary<string, string> tagColors)
    {
        Title = item.Title;
        Description = item.Description;
        DescriptionToolTip = item.Description.Length > 0 ? item.Description : null;

        // Replaced only when something differs, so an unchanged TAG list does not rebuild the badges on every refresh.
        var badges = item.Tags.Select(name => new TagBadgeViewModel(name, tagColors.GetValueOrDefault(Tag.KeyOf(name)))).ToList();
        if (!badges.SequenceEqual(Badges))
        {
            Badges = badges;
        }

        // An ARCHIVED ITEM always has an ArchivedDate; a record written by another program without one still shows a card.
        ArchivedText = item.ArchivedDate is { } archived ? "Archived " + DateText.Format(archived) : "Archived";
    }
}
