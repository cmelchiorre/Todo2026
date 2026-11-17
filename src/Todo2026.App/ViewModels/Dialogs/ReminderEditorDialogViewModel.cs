using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Backlog;

namespace Todo2026.App.ViewModels.Dialogs;

// The result of the Reminder editor: the Reminder to set, or null to clear it. A null dialog result means Cancel
// (Set ITEM Reminder 3d).
public sealed record ReminderEditorResult(ReminderDraft? Reminder);

// The Reminder editor of Set ITEM Reminder (D-06). It is seeded with the Reminder it is given: the page passes its DRAFT
// Reminder (D-02), so the editor shows what the USER would save. The editor rejects an invalid confirmation by disabling
// "Set reminder" (3a, 3b); the page compares the returned Reminder with its draft, so confirming the same date and interval
// changes nothing (3c). The interval grammar lives in ReminderRules; nothing here parses it.
public sealed partial class ReminderEditorDialogViewModel : DialogViewModel<ReminderEditorResult>
{
    public ReminderEditorDialogViewModel(ReminderDraft? current, DateOnly today)
    {
        IsClearAvailable = current is not null;
        DisplayDate = (current?.Date ?? today).ToDateTime(TimeOnly.MinValue);
        SelectedDate = current?.Date.ToDateTime(TimeOnly.MinValue);
        IntervalText = current?.IntervalDays?.ToString(CultureInfo.InvariantCulture) ?? "";
    }

    public string Heading { get; } = "Reminder";

    public string IntervalPlaceholder { get; } = "Repeat every … days (optional)";

    public string ConfirmLabel { get; } = "Set reminder";

    public string ClearLabel { get; } = "Clear reminder";

    public string DateHint { get; } = "Choose a date.";

    public string IntervalHint { get; } = "Enter a whole number of days, 1 or more.";

    // The month the calendar opens on: the month of the given Reminder, or of today.
    public DateTime DisplayDate { get; }

    // "Clear reminder" is offered only when there is a Reminder to clear (2a).
    public bool IsClearAvailable { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    [NotifyPropertyChangedFor(nameof(IsDateHintVisible))]
    public partial DateTime? SelectedDate { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    [NotifyPropertyChangedFor(nameof(IsIntervalHintVisible))]
    public partial string IntervalText { get; set; } = "";

    public bool IsDateHintVisible => SelectedDate is null;

    public bool IsIntervalHintVisible => !ReminderRules.TryParseInterval(IntervalText, out _);

    // The date is required (3a) and an empty interval is a one-time Reminder (2b); anything else must satisfy the one
    // grammar of ReminderRules (3b).
    private bool CanConfirm() => SelectedDate is not null && ReminderRules.TryParseInterval(IntervalText, out _);

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        if (SelectedDate is not { } date || !ReminderRules.TryParseInterval(IntervalText, out var interval))
        {
            return;
        }

        Complete(new ReminderEditorResult(new ReminderDraft(DateOnly.FromDateTime(date), interval)));
    }

    [RelayCommand(CanExecute = nameof(IsClearAvailable))]
    private void Clear() => Complete(new ReminderEditorResult(null));
}
