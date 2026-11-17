using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Backlog;

namespace Todo2026.App.ViewModels.Dialogs;

// Null Reminder = Clear reminder; a null dialog result = Cancel.
public sealed record ReminderEditorResult(ReminderDraft? Reminder);

// RED skeleton: compiles, behaves wrongly on purpose until the GREEN commit.
public sealed partial class ReminderEditorDialogViewModel(ReminderDraft? current, DateOnly today) : DialogViewModel<ReminderEditorResult>
{
    public DateTime? SelectedDate { get; set; }

    public string IntervalText { get; set; } = "";

    public DateTime DisplayDate { get; } = DateTime.MinValue;

    public bool IsClearAvailable { get; }

    public bool IsDateHintVisible { get; }

    public string DateHint { get; } = "";

    public bool IsIntervalHintVisible { get; }

    public string IntervalHint { get; } = "";

    public string Heading { get; } = "";

    public string IntervalPlaceholder { get; } = "";

    public string ConfirmLabel { get; } = "";

    public string ClearLabel { get; } = "";

    [RelayCommand(CanExecute = nameof(IsClearAvailable))]
    private void Clear() => Complete(new ReminderEditorResult(current));

    [RelayCommand(CanExecute = nameof(IsClearAvailable))]
    private void Confirm() => Complete(new ReminderEditorResult(new ReminderDraft(today, null)));
}
