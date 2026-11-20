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

    public BacklogCardViewModel(Item item, BacklogPageViewModel owner)
    {
        _owner = owner;
        Id = item.Id;
        Update(item);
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

    // SCHEDULED shows the yellow background and the clock icon (D-02, D-03, D-23).
    [ObservableProperty]
    public partial bool IsScheduled { get; private set; }

    // States the Status in words as well, so colour is never the only signal (D-03).
    [ObservableProperty]
    public partial string StatusToolTip { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTags))]
    public partial IReadOnlyList<string> Tags { get; private set; } = [];

    public bool HasTags => Tags.Count > 0;

    // API surface only for now (RED step of plan 04-06): the colored badges and the grip state follow in the GREEN step.
    public IReadOnlyList<TagBadgeViewModel> Badges => Id == Guid.Empty ? [] : [];

    public bool IsGripVisible => Id == Guid.Empty;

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

    // Expiry is judged against the day the page was last built or refreshed, never against a timer (D-24).
    public void Update(Item item)
    {
        Title = item.Title;
        Description = item.Description;
        DescriptionToolTip = item.Description.Length > 0 ? item.Description : null;
        IsScheduled = item.Status == ItemStatus.Scheduled;
        StatusToolTip = IsScheduled
            ? "Scheduled. Click to set it back to open."
            : "Open. Click to schedule it.";
        Tags = [.. item.Tags];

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
