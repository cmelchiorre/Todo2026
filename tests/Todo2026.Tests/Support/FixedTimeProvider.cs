namespace Todo2026.Tests.Support;

// A clock pinned to one calendar day (local time zone UTC, noon), so "today" is deterministic in every test.
internal sealed class FixedTimeProvider(DateOnly date) : TimeProvider
{
    private DateOnly _date = date;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() =>
        new(_date.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc), TimeSpan.Zero);

    public void SetDate(DateOnly newDate) => _date = newDate;
}
