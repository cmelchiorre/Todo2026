using System.Text.RegularExpressions;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Backlog;

// The Reminder of an ITEM PAGE draft: a date plus an optional recurring interval in days (entity-model "Reminder").
// A null interval is a one-time Reminder.
public sealed record ReminderDraft(DateOnly Date, int? IntervalDays);

// The editable fields of the ITEM PAGE: what the USER changes before Save ITEM (D-14). The draft is an immutable value,
// so "has unsaved changes" is simply draft != baseline. Equality is the record's ordinal value equality (no trimming,
// no Unicode normalization). Contents is part of the draft since Phase 4 (the stored FlowDocument XAML, or "" when empty);
// Tags and Links are added by later plans, with sequence equality.
public sealed partial record ItemDraft(
    string Title,
    string Description,
    Priority Priority,
    DateOnly? Deadline,
    ReminderDraft? Reminder)
{
    // The Contents of the ITEM as stored: the XAML of the FlowDocument, or "" for an empty editor (the Contents of a new
    // ITEM). An init property, not a positional parameter, so every existing construction of a draft keeps compiling;
    // record value equality includes it.
    public string Contents { get; init; } = "";

    // The TAG names of the ITEM in their order (ITEM-03). An init property for the same reason as Contents; compared by value
    // (same names, same order).
    public TagList Tags { get; init; } = TagList.Empty;

    // D-01: the one sentence shown by the ITEM PAGE, the Save tooltip and the unsaved-changes dialog.
    public const string TitleRequiredMessage = "A title is required to save.";

    // A Title with no visible character cannot be saved (Edit ITEM Title 3a); an empty Description is allowed.
    public bool IsTitleValid => !string.IsNullOrWhiteSpace(Title);

    public static ItemDraft From(Item item) => new(
        item.Title,
        item.Description,
        item.Priority,
        item.Deadline,
        item.Reminder is null ? null : new ReminderDraft(item.Reminder.Date, item.Reminder.IntervalDays))
    {
        Contents = item.Contents,
        Tags = TagList.From(item.Tags),
    };

    // Writes exactly the draft fields and nothing else: Status, dates and Links stay as they are.
    public void ApplyTo(Item item)
    {
        item.Title = Title;
        item.Description = Description;
        item.Contents = Contents;
        item.Tags = [.. Tags.Names];
        item.Priority = Priority;
        item.Deadline = Deadline;
        item.Reminder = Reminder is null ? null : new Reminder { Date = Reminder.Date, IntervalDays = Reminder.IntervalDays };
    }

    // The draft as it is saved: line breaks in Title and Description become single spaces (D-09).
    public ItemDraft Normalized() => this with { Title = SingleLine(Title), Description = SingleLine(Description) };

    // The one single-line rule, shared with the capture dialog of Create New ITEM: each run of line breaks becomes
    // one space and the text is otherwise kept exactly as typed.
    public static string SingleLine(string text) => LineBreaks().Replace(text, " ");

    [GeneratedRegex("[\r\n]+")]
    private static partial Regex LineBreaks();
}
