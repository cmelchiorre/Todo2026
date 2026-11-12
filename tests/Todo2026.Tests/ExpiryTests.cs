using Todo2026.Core.Backlog;

namespace Todo2026.Tests;

// The single rule of "Expired" (entity-model §1): the date is today or earlier.
[TestClass]
public sealed class ExpiryTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Unit")]
    [DataRow(-400, true)]
    [DataRow(-1, true)]
    [DataRow(0, true)]
    [DataRow(1, false)]
    [DataRow(400, false)]
    public void IsExpired_IsTrueFromTodayBackwards(int daysFromToday, bool expected)
    {
        Assert.AreEqual(expected, Expiry.IsExpired(Today.AddDays(daysFromToday), Today));
    }

    [TestMethod, TestCategory("Unit")]
    public void IsExpired_WithoutADate_IsFalse()
    {
        Assert.IsFalse(Expiry.IsExpired(null, Today));
    }
}
