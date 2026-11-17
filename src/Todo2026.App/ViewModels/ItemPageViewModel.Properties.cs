using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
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

    // True while the draft has a Deadline: the small "x" and the in-selector "Clear" are shown only then (ITEM-08).
    public bool HasDeadline => Draft.Deadline is not null;

    // The Deadline control's text: the date, or nothing at all (icon only, ui-ux-specs §1.11) when there is none.
    public string DeadlineText => Draft.Deadline is { } deadline ? DateText.Format(deadline) : "";

    // D-02: the date selector shows the DRAFT Deadline as its selection each time it opens.
    public DateTime? DeadlineSelection => Draft.Deadline?.ToDateTime(TimeOnly.MinValue);

    // The month the selector shows when the draft has no Deadline.
    public DateTime TodayDisplayDate => _editService.Today().ToDateTime(TimeOnly.MinValue);

    // *Set ITEM Deadline*: today and past dates are accepted (the Deadline is then expired); the same date is no change.
    [RelayCommand]
    private void SetDeadline(DateOnly date) => Edit("Set deadline", draft => draft with { Deadline = date });

    // *Set ITEM Deadline* 3b: only while a Deadline is set; it never touches the Reminder.
    [RelayCommand(CanExecute = nameof(HasDeadline))]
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
    [RelayCommand]
    private void SetPriority(Priority value) => Edit($"Set priority '{value}'", draft => draft with { Priority = value });

    private void RaisePropertiesChanged()
    {
        OnPropertyChanged(nameof(PriorityText));
        foreach (var option in PriorityOptions)
        {
            option.IsSelected = option.Value == Draft.Priority;
        }

        OnPropertyChanged(nameof(HasDeadline));
        OnPropertyChanged(nameof(DeadlineText));
        OnPropertyChanged(nameof(DeadlineSelection));
        ClearDeadlineCommand.NotifyCanExecuteChanged();
    }
}
