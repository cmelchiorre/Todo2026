using System.Text.RegularExpressions;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;

namespace Todo2026.Core.Backlog;

// The Reminder of an ITEM PAGE draft: a date plus an optional recurring interval in days (entity-model "Reminder").
// A null interval is a one-time Reminder.
public sealed record ReminderDraft(DateOnly Date, int? IntervalDays);

// The editable fields of the ITEM PAGE: what the USER changes before Save ITEM (D-14). The draft is an immutable value,
// so "has unsaved changes" is simply draft != baseline. Equality is the record's ordinal value equality (no trimming,
// no Unicode normalization). Contents is part of the draft since Phase 4 (the stored FlowDocument XAML, or "" when empty);
// Tags (Phase 4) and Links (Phase 5) are part of it too, each compared by sequence.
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

    // The LINKs of the ITEM in their order (ITEM-11, ITEM-15, D-14). An init property for the same reason; compared by sequence
    // (same captions and targets, same order, ordinal). Duplicates are allowed.
    public LinkList Links { get; init; } = LinkList.Empty;

    // OPEN or SCHEDULED (ui-ux-specs EditItem.ToggleStatus, Ctrl+P); an init property for the same reason. ARCHIVED appears only in the
    // draft of a page opened for viewing, which never changes or saves it. Compared by value, so a toggle is an unsaved change.
    public ItemStatus Status { get; init; } = ItemStatus.Open;

    // The managed files this draft will delete at Save (D-24; Remove LINK from ITEM 2a.2a). Part of the draft value, so it is an
    // unsaved change (Close ITEM PAGE 2) and the page history's snapshots carry it (an Undo of the removal unstages the file).
    // Never written by ApplyTo (the record has no such field) and empty in From; Save's no-op test ignores it (Pitfall 10).
    public StagedDeletions StagedDeletions { get; init; } = StagedDeletions.Empty;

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
        Status = item.Status,
        Tags = TagList.From(item.Tags),
        Links = LinkList.From(item.Links.Select(link => new LinkDraft(link.Caption, link.Target))),
    };

    // Writes exactly the draft fields and nothing else: the dates stay as they are, and so does an ARCHIVED Status (the draft can
    // only switch OPEN and SCHEDULED). The Links are a draft field since
    // Phase 5 (D-14): the stored list becomes the draft's list, in its order.
    public void ApplyTo(Item item)
    {
        item.Title = Title;
        item.Description = Description;
        item.Contents = Contents;
        item.Tags = [.. Tags.Names];
        item.Links = [.. Links.Items.Select(link => new Link { Caption = link.Caption, Target = link.Target })];
        item.Priority = Priority;
        if (item.Status != ItemStatus.Archived && Status != ItemStatus.Archived)
        {
            item.Status = Status;
        }

        item.Deadline = Deadline;
        item.Reminder = Reminder is null ? null : new Reminder { Date = Reminder.Date, IntervalDays = Reminder.IntervalDays };
    }

    // The draft as it is saved: line breaks in Title and Description become single spaces (D-09).
    public ItemDraft Normalized() => this with { Title = SingleLine(Title), Description = SingleLine(Description) };

    // The one single-line rule, for Title and Description: each run of line breaks becomes
    // one space and the text is otherwise kept exactly as typed.
    public static string SingleLine(string text) => LineBreaks().Replace(text, " ");

    // Every character WPF treats as a line break in pasted text, not only CR and LF.
    [GeneratedRegex(@"[\r\n\v\f\u0085\u2028\u2029]+")]
    private static partial Regex LineBreaks();
}
