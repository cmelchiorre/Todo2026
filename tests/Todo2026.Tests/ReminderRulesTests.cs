using System.Globalization;
using Todo2026.Core.Backlog;

namespace Todo2026.Tests;

[TestClass]
public sealed class ReminderRulesTests
{
    private static DateOnly D(string iso) => DateOnly.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    [TestMethod, TestCategory("Unit")]
    [DataRow("", null)]
    [DataRow("   ", null)]
    [DataRow(null, null)]
    [DataRow("1", 1)]
    [DataRow("7", 7)]
    [DataRow(" 7 ", 7)]
    [DataRow("2147483647", int.MaxValue)]
    public void TryParseInterval_AcceptsWholeNumbersAndEmpty(string? text, int? expected)
    {
        Assert.IsTrue(ReminderRules.TryParseInterval(text, out var interval));
        Assert.AreEqual(expected, interval);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("0")]
    [DataRow("-1")]
    [DataRow("+3")]
    [DataRow("1.5")]
    [DataRow("1,5")]
    [DataRow("1e3")]
    [DataRow("1 000")]
    [DataRow("٣")]
    [DataRow("99999999999")]
    [DataRow("2147483648")]
    [DataRow("abc")]
    public void TryParseInterval_RejectsEverythingElse(string text)
    {
        Assert.IsFalse(ReminderRules.TryParseInterval(text, out var interval));
        Assert.IsNull(interval);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("2026-01-01", 7, "2026-01-01", "2026-01-08")]
    [DataRow("2026-01-01", 7, "2026-01-07", "2026-01-08")]
    [DataRow("2026-01-01", 7, "2026-01-08", "2026-01-15")]
    [DataRow("2026-01-01", 7, "2026-01-09", "2026-01-15")]
    [DataRow("2026-01-01", 7, "2025-12-20", "2026-01-08")]
    [DataRow("2026-01-01", 1, "2026-04-11", "2026-04-12")]
    public void NextOccurrenceAfter_IsTheSmallestStepStrictlyAfterToday(string date, int interval, string today, string expected) =>
        Assert.AreEqual(D(expected), ReminderRules.NextOccurrenceAfter(D(date), interval, D(today)));

    [TestMethod, TestCategory("Unit")]
    public void NextOccurrenceAfter_IsNullWhenItWouldPassTheLastDate()
    {
        Assert.IsNull(ReminderRules.NextOccurrenceAfter(D("2026-01-01"), int.MaxValue, D("2026-01-01")));
        Assert.IsNull(ReminderRules.NextOccurrenceAfter(DateOnly.MaxValue, 1, DateOnly.MaxValue));
    }

    [TestMethod, TestCategory("Unit")]
    public void NextOccurrenceAfter_ReachesTheLastDateExactly()
    {
        var lastButOne = DateOnly.MaxValue.AddDays(-1);

        Assert.AreEqual(DateOnly.MaxValue, ReminderRules.NextOccurrenceAfter(lastButOne, 1, lastButOne));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(0)]
    [DataRow(-3)]
    public void NextOccurrenceAfter_RejectsAnIntervalBelowOne(int interval) =>
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            ReminderRules.NextOccurrenceAfter(D("2026-01-01"), interval, D("2026-01-02")));

    [TestMethod, TestCategory("Unit")]
    public void IsRefreshable_IsFalseWithoutAReminder() =>
        Assert.IsFalse(ReminderRules.IsRefreshable(null, D("2026-06-01")));

    [TestMethod, TestCategory("Unit")]
    public void IsRefreshable_IsFalseForAnExpiredOneTimeReminder() =>
        Assert.IsFalse(ReminderRules.IsRefreshable(new ReminderDraft(D("2026-05-01"), null), D("2026-06-01")));

    [TestMethod, TestCategory("Unit")]
    public void IsRefreshable_IsFalseForARecurringReminderDatedAfterToday() =>
        Assert.IsFalse(ReminderRules.IsRefreshable(new ReminderDraft(D("2026-06-02"), 7), D("2026-06-01")));

    [TestMethod, TestCategory("Unit")]
    public void IsRefreshable_IsTrueForARecurringReminderDatedToday() =>
        Assert.IsTrue(ReminderRules.IsRefreshable(new ReminderDraft(D("2026-06-01"), 7), D("2026-06-01")));

    [TestMethod, TestCategory("Unit")]
    public void IsRefreshable_IsTrueForARecurringReminderDatedLastYear() =>
        Assert.IsTrue(ReminderRules.IsRefreshable(new ReminderDraft(D("2025-06-01"), 30), D("2026-06-01")));

    [TestMethod, TestCategory("Unit")]
    public void IsRefreshable_IsFalseWhenTheNextOccurrenceOverflows() =>
        Assert.IsFalse(ReminderRules.IsRefreshable(new ReminderDraft(D("2026-05-01"), int.MaxValue), D("2026-06-01")));
}
