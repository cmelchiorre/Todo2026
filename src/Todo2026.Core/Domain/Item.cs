namespace Todo2026.Core.Domain;

public enum ItemStatus
{
    Open,
    Scheduled,
    Archived,
}

public enum Priority
{
    Highest,
    High,
    Medium,
    Low,
}

// ITEM (entity-model §2.1). Field names are part of the USER data format (DC-06).
public sealed class Item
{
    public Guid Id { get; set; }

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    // FlowDocument XAML; the format work is Phase 4.
    public string Contents { get; set; } = "";

    public List<string> Tags { get; set; } = [];

    public Priority Priority { get; set; } = Priority.Medium;

    public ItemStatus Status { get; set; } = ItemStatus.Open;

    public DateOnly CreatedDate { get; set; }

    public DateOnly LastModifiedDate { get; set; }

    public DateOnly? ArchivedDate { get; set; }

    public DateOnly? Deadline { get; set; }

    public Reminder? Reminder { get; set; }

    public List<Link> Links { get; set; } = [];

    // App-generated v7 ids survive undo re-insertion (research A11).
    public static Item Create(string title, string description, DateOnly today) => new()
    {
        Id = Guid.CreateVersion7(),
        Title = title,
        Description = description,
        CreatedDate = today,
        LastModifiedDate = today,
    };

    // A deep copy for history snapshots: no list, Link or Reminder is shared with the original.
    public Item Clone() => new()
    {
        Id = Id,
        Title = Title,
        Description = Description,
        Contents = Contents,
        Tags = [.. Tags],
        Priority = Priority,
        Status = Status,
        CreatedDate = CreatedDate,
        LastModifiedDate = LastModifiedDate,
        ArchivedDate = ArchivedDate,
        Deadline = Deadline,
        Reminder = Reminder is null ? null : new Reminder { Date = Reminder.Date, IntervalDays = Reminder.IntervalDays },
        Links = [.. Links.Select(link => new Link { Caption = link.Caption, Target = link.Target })],
    };
}
