using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;

namespace Todo2026.Tests;

// The five criteria of Default order (BKLG-09), table-driven against the pure sort.
[TestClass]
public sealed class DefaultOrderingTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] AThenBThenC = ["A", "B", "C"];
    private static readonly string[] CThenAThenB = ["C", "A", "B"];
    private static readonly string[] BThenCThenA = ["B", "C", "A"];
    private static readonly string[] AllCriteriaExpected = ["S", "D", "R", "H", "M2", "M1"];
    private static readonly string[] BThenAThenC = ["B", "A", "C"];
    private static readonly string[] TodayThenTomorrow = ["today", "tomorrow"];
    private static readonly string[] RecurringThenPlain = ["recurring", "plain"];
    private static readonly string[] AThenB = ["A", "B"];
    private static readonly string[] ByPriority = ["Highest", "High", "Medium", "Low"];
    private static readonly string[] RankedCriteria = ["scheduled-low", "deadline-low", "reminder-low", "highest"];

    [TestMethod, TestCategory("Unit")]
    public void ScheduledComesFirst()
    {
        var sorted = DefaultOrdering.Apply([Make("A"), Make("B"), Make("C", status: ItemStatus.Scheduled)], Today);

        CollectionAssert.AreEqual(CThenAThenB, Titles(sorted));
    }

    [TestMethod, TestCategory("Unit")]
    public void ExpiredDeadlineComesSecond()
    {
        var sorted = DefaultOrdering.Apply(
            [Make("A"), Make("B", deadline: Today.AddDays(-1)), Make("C", deadline: Today.AddDays(5))],
            Today);

        CollectionAssert.AreEqual(BThenAThenC, Titles(sorted), "only the expired Deadline moves up");
    }

    [TestMethod, TestCategory("Unit")]
    public void ExpiredReminderComesThird()
    {
        var sorted = DefaultOrdering.Apply(
            [Make("A"), Make("B", reminder: Today.AddDays(-2)), Make("C", reminder: Today.AddDays(3))],
            Today);

        CollectionAssert.AreEqual(BThenAThenC, Titles(sorted), "only the expired Reminder moves up");
    }

    [TestMethod, TestCategory("Unit")]
    public void HigherPriorityComesFourth()
    {
        var sorted = DefaultOrdering.Apply(
            [
                Make("Low", priority: Priority.Low),
                Make("Medium", priority: Priority.Medium),
                Make("Highest", priority: Priority.Highest),
                Make("High", priority: Priority.High),
            ],
            Today);

        CollectionAssert.AreEqual(ByPriority, Titles(sorted));
    }

    [TestMethod, TestCategory("Unit")]
    public void TiesKeepTheCurrentOrder()
    {
        CollectionAssert.AreEqual(AThenBThenC, Titles(DefaultOrdering.Apply([Make("A"), Make("B"), Make("C")], Today)));
        CollectionAssert.AreEqual(BThenCThenA, Titles(DefaultOrdering.Apply([Make("B"), Make("C"), Make("A")], Today)));
    }

    [TestMethod, TestCategory("Unit")]
    public void AllCriteriaTogether()
    {
        var sorted = DefaultOrdering.Apply(
            [
                Make("M2"),
                Make("H", priority: Priority.High),
                Make("R", reminder: Today.AddDays(-1)),
                Make("M1"),
                Make("D", deadline: Today),
                Make("S", status: ItemStatus.Scheduled, priority: Priority.Low),
            ],
            Today);

        CollectionAssert.AreEqual(AllCriteriaExpected, Titles(sorted));
    }

    [TestMethod, TestCategory("Unit")]
    public void TheCriteriaRankInOrder_ScheduledBeatsExpiredBeatsPriority()
    {
        var sorted = DefaultOrdering.Apply(
            [
                Make("highest", priority: Priority.Highest),
                Make("reminder-low", reminder: Today, priority: Priority.Low),
                Make("deadline-low", deadline: Today, priority: Priority.Low),
                Make("scheduled-low", status: ItemStatus.Scheduled, priority: Priority.Low),
            ],
            Today);

        CollectionAssert.AreEqual(RankedCriteria, Titles(sorted));
    }

    [TestMethod, TestCategory("Unit")]
    public void TodayCountsAsExpired_TomorrowDoesNot()
    {
        var deadlines = DefaultOrdering.Apply(
            [Make("tomorrow", deadline: Today.AddDays(1)), Make("today", deadline: Today)],
            Today);
        var reminders = DefaultOrdering.Apply(
            [Make("tomorrow", reminder: Today.AddDays(1)), Make("today", reminder: Today)],
            Today);

        CollectionAssert.AreEqual(TodayThenTomorrow, Titles(deadlines), "a Deadline dated today is expired, tomorrow is not");
        CollectionAssert.AreEqual(TodayThenTomorrow, Titles(reminders), "a Reminder dated today is expired, tomorrow is not");
    }

    [TestMethod, TestCategory("Unit")]
    public void RecurringReminderInThePast_CountsAsExpired()
    {
        var recurring = Make("recurring");
        recurring.Reminder = new Reminder { Date = Today.AddDays(-3), IntervalDays = 7 };

        var sorted = DefaultOrdering.Apply([Make("plain"), recurring], Today);

        CollectionAssert.AreEqual(RecurringThenPlain, Titles(sorted));
    }

    [TestMethod, TestCategory("Unit")]
    public void NoDeadlineAndNoReminder_AreNotExpired()
    {
        var sorted = DefaultOrdering.Apply([Make("A"), Make("B")], Today);

        CollectionAssert.AreEqual(AThenB, Titles(sorted), "nothing moves when nothing is dated");
    }

    private static string[] Titles(IReadOnlyList<Item> items) => [.. items.Select(item => item.Title)];

    private static Item Make(
        string title,
        ItemStatus status = ItemStatus.Open,
        Priority priority = Priority.Medium,
        DateOnly? deadline = null,
        DateOnly? reminder = null)
    {
        var item = Item.Create(title, "", Today);
        item.Status = status;
        item.Priority = priority;
        item.Deadline = deadline;
        item.Reminder = reminder is { } date ? new Reminder { Date = date } : null;
        return item;
    }
}
