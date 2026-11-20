using System.Globalization;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// What a card knows about its ITEM: description tooltip, TAGs and the expired Deadline and Reminder (D-04..D-06, D-24).
[TestClass]
public sealed class BacklogCardViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] HomeAndWork = ["home", "work"];

    private static Item NewItem(string title = "item") => Item.Create(title, "", Today);

    [TestMethod, TestCategory("Unit")]
    public void ExpiredDeadline_ShowsAPill_WithTheCultureDate()
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            using var fixture = BacklogFixture.Create(Today);
            var item = NewItem();
            item.Deadline = Today.AddDays(-2);
            fixture.Seed(item);

            var card = fixture.NewPage().Items.Single();

            Assert.IsTrue(card.HasExpiredDeadline);
            Assert.IsTrue(card.HasExpiry);
            Assert.AreEqual("Deadline 08.11.2026", card.DeadlineText);
            Assert.IsFalse(card.HasExpiredReminder);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void DeadlineToday_IsExpired_TomorrowIsNot()
    {
        using var fixture = BacklogFixture.Create(Today);
        var due = NewItem("due");
        due.Deadline = Today;
        var later = NewItem("later");
        later.Deadline = Today.AddDays(1);
        fixture.Seed(due, later);

        var cards = fixture.NewPage().Items;

        Assert.IsTrue(cards[0].HasExpiredDeadline);
        Assert.AreEqual("Deadline " + Today.ToString("d", CultureInfo.CurrentCulture), cards[0].DeadlineText);
        Assert.IsFalse(cards[1].HasExpiredDeadline);
        Assert.IsFalse(cards[1].HasExpiry);
    }

    [TestMethod, TestCategory("Unit")]
    public void ExpiredReminder_ShowsAPill()
    {
        using var fixture = BacklogFixture.Create(Today);
        var due = NewItem("due");
        due.Reminder = new Reminder { Date = Today.AddDays(-1), IntervalDays = 7 };
        var later = NewItem("later");
        later.Reminder = new Reminder { Date = Today.AddDays(3), IntervalDays = 0 };
        fixture.Seed(due, later);

        var cards = fixture.NewPage().Items;

        Assert.IsTrue(cards[0].HasExpiredReminder);
        Assert.IsTrue(cards[0].HasExpiry);
        Assert.AreEqual("Reminder " + Today.AddDays(-1).ToString("d", CultureInfo.CurrentCulture), cards[0].ReminderText);
        Assert.IsFalse(cards[1].HasExpiredReminder);
        Assert.IsFalse(cards[1].HasExpiry);
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyDescription_HasNoTooltip()
    {
        using var fixture = BacklogFixture.Create(Today);
        var bare = NewItem("bare");
        var described = Item.Create("described", "the whole text", Today);
        fixture.Seed(bare, described);

        var cards = fixture.NewPage().Items;

        Assert.IsFalse(cards[0].HasDescription);
        Assert.IsNull(cards[0].DescriptionToolTip);
        Assert.IsTrue(cards[1].HasDescription);
        Assert.AreEqual("the whole text", cards[1].DescriptionToolTip);
    }

    [TestMethod, TestCategory("Unit")]
    public void Tags_AreListed_WhenPresent()
    {
        using var fixture = BacklogFixture.Create(Today);
        var tagged = NewItem("tagged");
        tagged.Tags = ["home", "work"];
        var plain = NewItem("plain");
        fixture.Seed(tagged, plain);

        var cards = fixture.NewPage().Items;

        Assert.IsTrue(cards[0].HasTags);
        CollectionAssert.AreEqual(HomeAndWork, cards[0].Badges.Select(badge => badge.Name).ToArray());
        Assert.IsFalse(cards[1].HasTags);
        Assert.AreEqual(0, cards[1].Badges.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void Expiry_FollowsTheDayOfTheLastRefresh()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = NewItem();
        item.Deadline = Today.AddDays(1);
        fixture.Seed(item);
        var page = fixture.NewPage();
        var card = page.Items.Single();
        Assert.IsFalse(card.HasExpiredDeadline);

        fixture.Time.SetDate(Today.AddDays(1));
        Assert.IsFalse(card.HasExpiredDeadline, "no timer: nothing changes until the page is refreshed");

        page.Refresh();

        Assert.AreSame(card, page.Items.Single());
        Assert.IsTrue(card.HasExpiredDeadline);
        Assert.AreEqual(Today.AddDays(1), page.Today);
    }
}
