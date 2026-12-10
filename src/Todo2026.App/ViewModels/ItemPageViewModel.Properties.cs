using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;

namespace Todo2026.App.ViewModels;

// One of the four Priority choices of the top-bar popup; IsSelected marks the Priority of the draft.
public sealed partial class PriorityOption(Priority value) : ObservableObject
{
    public Priority Value { get; } = value;

    public string Label { get; } = value.ToString();

    // The automation id of the choice, e.g. ItemPage.Priority.High (the smoke and the tests find it by this).
    public string AutomationId { get; } = "ItemPage.Priority." + value;

    // What UI Automation reads: "Selected" for the marked choice, nothing otherwise.
    public string Status => IsSelected ? "Selected" : "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    public partial bool IsSelected { get; set; }
}

// The compact properties of the ITEM PAGE top bar that this file owns: Priority (*Edit ITEM Priority*) and Deadline
// (*Set ITEM Deadline*). Every edit changes the DRAFT only and is one step of the page history; Save writes it.
public sealed partial class ItemPageViewModel
{
    // The one way a property is edited (D-03, D-04): the pending text typing is committed first, the change is computed on the
    // draft, an equal result is no change at all (use cases 3a: no step, the draft is not marked as changed), otherwise the
    // draft becomes the new value and ONE named step is pushed.
    private void Edit(string stepName, Func<ItemDraft, ItemDraft> change)
    {
        // Defence in depth (D-10, T-06-11): a page opened for viewing never changes its draft, even when a command is run past
        // its CanExecute.
        if (IsReadOnly)
        {
            return;
        }

        FlushTextEdit();

        var before = Draft;
        var after = change(before);
        if (after == before)
        {
            return;
        }

        // An open text visit continues from the new draft, so leaving the field afterwards does not record this edit as typing.
        RebaseTextEdit(after);
        Draft = after;
        PushStep(stepName, before, after);
    }

    // False on a page opened for viewing (D-10): the Priority, Deadline and Reminder controls and their small buttons are then
    // disabled (muted, not Tab stops) while they keep showing the stored values.
    public bool CanModifyProperties => !IsReadOnly;

    // True while the draft has a Deadline: the small "x" and the in-selector "Clear" are shown only then (ITEM-08).
    public bool HasDeadline => Draft.Deadline is not null;

    private bool CanClearDeadline() => CanModifyProperties && HasDeadline;

    // The Deadline control's text: the date, or nothing at all (icon only, ui-ux-specs §1.11) when there is none.
    public string DeadlineText => Draft.Deadline is { } deadline ? DateText.Format(deadline) : "";

    // D-02: the date selector shows the DRAFT Deadline as its selection each time it opens.
    public DateTime? DeadlineSelection => Draft.Deadline?.ToDateTime(TimeOnly.MinValue);

    // The month the selector shows when the draft has no Deadline.
    public DateTime TodayDisplayDate => _editService.Today().ToDateTime(TimeOnly.MinValue);

    // *Set ITEM Deadline*: today and past dates are accepted (the Deadline is then expired); the same date is no change.
    [RelayCommand(CanExecute = nameof(CanModifyProperties))]
    private void SetDeadline(DateOnly date) => Edit("Set deadline", draft => draft with { Deadline = date });

    // *Set ITEM Deadline* 3b: only while a Deadline is set; it never touches the Reminder.
    [RelayCommand(CanExecute = nameof(CanClearDeadline))]
    private void ClearDeadline() => Edit("Clear deadline", draft => draft with { Deadline = null });

    // The Priority control's text: there is no unset Priority, so the control always shows the icon and this value (ITEM-07).
    public string PriorityText => Draft.Priority.ToString();

    // The four choices, always Highest, High, Medium, Low; the one of the draft is marked (D-02: the draft, not the saved value).
    public IReadOnlyList<PriorityOption> PriorityOptions { get; } =
    [
        new(Priority.Highest),
        new(Priority.High),
        new(Priority.Medium),
        new(Priority.Low),
    ];

    // *Edit ITEM Priority*: the step is named with the NEW value (D-03); the same value is no change and no step.
    [RelayCommand(CanExecute = nameof(CanModifyProperties))]
    private void SetPriority(Priority value) => Edit($"Set priority '{value}'", draft => draft with { Priority = value });

    // Set by the view while the Priority or the Deadline popup is open: Ctrl+Up / Ctrl+Down then do nothing (the calendar uses them).
    public bool IsPopupOpen { get; set; }

    // *Raise / Lower ITEM Priority on the ITEM PAGE* (Ctrl+Up / Ctrl+Down): one level, clamped at Low and Highest (no wrap).
    // Highest is the first of PriorityOptions, so a positive direction moves towards index 0.
    public void StepPriority(int direction)
    {
        var index = -1;
        for (var i = 0; i < PriorityOptions.Count; i++)
        {
            if (PriorityOptions[i].Value == Draft.Priority)
            {
                index = i;
            }
        }

        var target = index - direction;
        if (index < 0 || target < 0 || target >= PriorityOptions.Count)
        {
            return;
        }

        SetPriority(PriorityOptions[target].Value);
    }

    // *Toggle ITEM Status on the ITEM PAGE* (Ctrl+P, EditItem.ToggleStatus): OPEN becomes SCHEDULED and back, in the draft only; the
    // step is named with the NEW state. Not offered on a page opened for viewing (the draft then holds ARCHIVED, which is left alone).
    public void ToggleStatus()
    {
        if (IsReadOnly)
        {
            return;
        }

        Edit(
            Draft.Status == ItemStatus.Scheduled ? "Set back to open" : "Schedule",
            draft => draft.Status switch
            {
                ItemStatus.Open => draft with { Status = ItemStatus.Scheduled },
                ItemStatus.Scheduled => draft with { Status = ItemStatus.Open },
                _ => draft,
            });
    }

    // True while the draft has a Reminder: the control then shows its text (icon only otherwise, ui-ux-specs §1.11).
    public bool HasReminder => Draft.Reminder is not null;

    // D-06: the date, then the recurrence ("15/11/2026, every 7 days"); nothing when there is no Reminder.
    public string ReminderText => Draft.Reminder is { } reminder ? DateText.FormatReminder(reminder) : "";

    // *Set ITEM Reminder*: the editor opens on the DRAFT Reminder (D-02) and its answer is awaited BEFORE anything changes, so no
    // edit spans an await. Cancel (null) changes nothing (3d); Clear (a null Reminder) clears it (2a); a Reminder equal to the
    // draft one is no change and no step (3c, decided by Edit). The Deadline is never touched.
    [RelayCommand(CanExecute = nameof(CanModifyProperties))]
    private async Task EditReminderAsync()
    {
        if (IsReadOnly || _dialogs.IsOpen)
        {
            return;
        }

        FlushTextEdit();
        var result = await _dialogs.ShowAsync(new ReminderEditorDialogViewModel(Draft.Reminder, _editService.Today()));
        if (result is null)
        {
            return;
        }

        if (result.Reminder is null)
        {
            Edit("Clear reminder", draft => draft with { Reminder = null });
        }
        else
        {
            Edit("Set reminder", draft => draft with { Reminder = result.Reminder });
        }
    }

    // ITEM-10: Refresh is offered only for an expired, recurring DRAFT Reminder whose next occurrence exists. Evaluated each time
    // it is read, with today from the service: no timer (D-12), so a day that changes while the page is open is seen the next
    // time the draft changes or a command runs.
    public bool IsRefreshAvailable => ReminderRules.IsRefreshable(Draft.Reminder, _editService.Today());

    private bool CanRefreshReminder() => CanModifyProperties && IsRefreshAvailable;

    // *Set ITEM Reminder* 2c: the date becomes the next occurrence after today, the interval stays; the draft only, nothing is
    // written before Save. The availability is checked again here, because the day may have changed since the icon was shown.
    [RelayCommand(CanExecute = nameof(CanRefreshReminder))]
    private void RefreshReminder()
    {
        var today = _editService.Today();
        if (!ReminderRules.IsRefreshable(Draft.Reminder, today))
        {
            return;
        }

        Edit("Refresh reminder", draft =>
            draft.Reminder is { IntervalDays: { } interval } reminder
            && ReminderRules.NextOccurrenceAfter(reminder.Date, interval, today) is { } next
                ? draft with { Reminder = reminder with { Date = next } }
                : draft);
    }

    // *Set ITEM Reminder* 1a: the small "x" clears date and interval of the draft, only while there is a Reminder; never the Deadline.
    [RelayCommand(CanExecute = nameof(CanClearReminder))]
    private void ClearReminder() => Edit("Clear reminder", draft => draft with { Reminder = null });

    private bool CanClearReminder() => CanModifyProperties && HasReminder;

    private void RaisePropertiesChanged()
    {
        OnPropertyChanged(nameof(PriorityText));
        foreach (var option in PriorityOptions)
        {
            option.IsSelected = option.Value == Draft.Priority;
        }

        OnPropertyChanged(nameof(IsScheduledIndicatorVisible));
        OnPropertyChanged(nameof(HasDeadline));
        OnPropertyChanged(nameof(DeadlineText));
        OnPropertyChanged(nameof(DeadlineSelection));
        ClearDeadlineCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(HasReminder));
        OnPropertyChanged(nameof(ReminderText));
        OnPropertyChanged(nameof(IsRefreshAvailable));
        RefreshReminderCommand.NotifyCanExecuteChanged();
        ClearReminderCommand.NotifyCanExecuteChanged();
    }
}
