using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;

namespace Todo2026.App.ViewModels;

// One card of the BACKLOG. The id is the identity: the page reconciles cards by id and calls Update on survivors.
public sealed partial class BacklogCardViewModel : ObservableObject
{
    private readonly BacklogPageViewModel _owner;

    public BacklogCardViewModel(Item item, BacklogPageViewModel owner, IReadOnlyDictionary<string, string> tagColors)
    {
        _owner = owner;
        Id = item.Id;
        Update(item, tagColors);
    }

    public Guid Id { get; }

    [ObservableProperty]
    public partial string Title { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDescription))]
    public partial string Description { get; private set; } = "";

    public bool HasDescription => !string.IsNullOrEmpty(Description);

    // The full text for the tooltip of the clipped Description; null when there is none (D-04).
    [ObservableProperty]
    public partial string? DescriptionToolTip { get; private set; }

    // The icon after the Title (ui-ux-specs §1.6); Medium shows none.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PriorityText))]
    public partial Priority Priority { get; private set; }

    public string PriorityText => "Priority: " + Priority;

    // SCHEDULED shows the yellow background and the clock icon (D-02, D-03, D-23).
    [ObservableProperty]
    public partial bool IsScheduled { get; private set; }

    // States the Status in words as well, so colour is never the only signal (D-03).
    [ObservableProperty]
    public partial string StatusToolTip { get; private set; } = "";

    // The ITEM's TAGs as colored badges, in the ITEM's order. A name with no TAG gets no color and shows neutral (P4-08).
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTags))]
    public partial IReadOnlyList<TagBadgeViewModel> Badges { get; private set; } = [];

    public bool HasTags => Badges.Count > 0;

    // The grip handle is hidden while filtered results are shown: no move is possible then (BKLG-13).
    public bool IsGripVisible => !_owner.IsFiltered;

    // The page calls this when the filtered state changes.
    public void NotifyFilteredChanged() => OnPropertyChanged(nameof(IsGripVisible));

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExpiry))]
    public partial bool HasExpiredDeadline { get; private set; }

    [ObservableProperty]
    public partial string DeadlineText { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExpiry))]
    public partial bool HasExpiredReminder { get; private set; }

    [ObservableProperty]
    public partial string ReminderText { get; private set; } = "";

    public bool HasExpiry => HasExpiredDeadline || HasExpiredReminder;

    // Expiry is judged against the day the page was last built or refreshed, never against a timer (D-24). The colors are
    // the TAG colors keyed by Tag.KeyOf(name).
    public void Update(Item item, IReadOnlyDictionary<string, string> tagColors)
    {
        Title = item.Title;
        Description = item.Description;
        Priority = item.Priority;
        DescriptionToolTip = item.Description.Length > 0 ? item.Description : null;
        IsScheduled = item.Status == ItemStatus.Scheduled;
        StatusToolTip = IsScheduled
            ? "Scheduled. Click to set it back to open."
            : "Open. Click to schedule it.";

        // Replaced only when something differs, so an unchanged TAG list does not rebuild the badges on every refresh.
        var badges = item.Tags.Select(name => new TagBadgeViewModel(name, tagColors.GetValueOrDefault(Tag.KeyOf(name)))).ToList();
        if (!badges.SequenceEqual(Badges))
        {
            Badges = badges;
        }

        HasExpiredDeadline = Expiry.IsExpired(item.Deadline, _owner.Today);
        DeadlineText = item.Deadline is { } deadline ? "Deadline " + DateText.Format(deadline) : "";

        var reminderDate = item.Reminder?.Date;
        HasExpiredReminder = Expiry.IsExpired(reminderDate, _owner.Today);
        ReminderText = reminderDate is { } reminder ? "Reminder " + DateText.Format(reminder) : "";
    }

    [RelayCommand]
    private void ToggleStatus() => _owner.ToggleStatus(Id);

    [RelayCommand]
    private void Open() => _owner.OpenItem(Id);

    [RelayCommand]
    private Task ArchiveOrDeleteAsync() => _owner.ArchiveOrDeleteAsync(Id);
}
