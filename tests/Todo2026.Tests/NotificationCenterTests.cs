using Todo2026.App.Services;

namespace Todo2026.Tests;

[TestClass]
public sealed class NotificationCenterTests
{
    private static readonly string[] ExpectedTitles = ["first", "second"];

    [TestMethod, TestCategory("Unit")]
    public void ShowError_AppendsInOrder()
    {
        var center = new NotificationCenter();

        center.ShowError("first", "one");
        center.ShowError("second", "two");

        CollectionAssert.AreEqual(ExpectedTitles, center.Items.Select(n => n.Title).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Dismiss_RemovesOnlyThatNotification()
    {
        var center = new NotificationCenter();
        center.ShowError("same", "text");
        center.ShowError("same", "text");
        var first = center.Items[0];
        var second = center.Items[1];

        center.Dismiss(second);

        Assert.AreEqual(1, center.Items.Count);
        Assert.AreSame(first, center.Items[0]);
    }
}
