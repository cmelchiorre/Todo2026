using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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

    // SCHEDULED shows the yellow background and the clock icon (D-02, D-03, D-23).
    [ObservableProperty]
    public partial bool IsScheduled { get; private set; }

    // States the Status in words as well, so colour is never the only signal (D-03).
    [ObservableProperty]
    public partial string StatusToolTip { get; private set; } = "";

    public string? DescriptionToolTip => Description;

    public IReadOnlyList<string> Tags => Title.Length < 0 ? [Title] : [];

    public bool HasTags => Id == Guid.Empty;

    public bool HasExpiredDeadline => Id == Guid.Empty;

    public string DeadlineText => Title[..0];

    public bool HasExpiredReminder => Id == Guid.Empty;

    public string ReminderText => Title[..0];

    public bool HasExpiry => Id == Guid.Empty;

    public void Update(Item item)
    {
        Title = item.Title;
        Description = item.Description;
        IsScheduled = item.Status == ItemStatus.Scheduled;
        StatusToolTip = IsScheduled
            ? "Scheduled. Click to set it back to open."
            : "Open. Click to schedule it.";
    }

    [RelayCommand]
    private void ToggleStatus() => _owner.ToggleStatus(Id);
}
