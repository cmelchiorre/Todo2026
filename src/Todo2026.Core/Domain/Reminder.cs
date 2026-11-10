namespace Todo2026.Core.Domain;

public sealed class Reminder
{
    public DateOnly Date { get; set; }

    public int? IntervalDays { get; set; }
}
