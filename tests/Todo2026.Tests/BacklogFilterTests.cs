using Todo2026.Core.Domain;
using Todo2026.Core.Search;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The filter engine of BKLG-11 over ITEMs read from a real store (architectural-decisions 1.4a Ranking).
[TestClass]
public sealed class BacklogFilterTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] PayRentRanking = ["Pay rent", "Groceries"];
    private static readonly string[] RentAndTitleFirst = ["Pay rent", "Groceries"];
    private static readonly string[] PaymentOnly = ["Payment due"];
    private static readonly string[] ZetaThenAlpha = ["Zeta task", "Alpha task"];
    private static readonly string[] SeededOrder = ["Weekly report", "Pay rent", "Groceries"];
    private static readonly string[] OnlyBoth = ["Both"];
    private static readonly string[] WorkCarriers = ["Both", "WorkOnly"];
    private static readonly string[] ZetaThenAlphaTitles = ["Zeta", "Alpha"];
    private static readonly string[] TitleThenDescription = ["Pay rent", "Rent notes"];

    [TestMethod, TestCategory("Unit")]
    public void TitleMatchRanksAboveContentsMatchAndNonMatchesAreDropped()
    {
        using var fixture = SeedRentScenario();

        var titles = Titles(fixture, "pay rent");

        CollectionAssert.AreEqual(PayRentRanking, titles, "Pay rent (Title) first, Groceries (Contents) second, Weekly report dropped");
    }

    [TestMethod, TestCategory("Unit")]
    public void TransposedLettersStillMatch()
    {
        using var fixture = SeedRentScenario();

        var titles = Titles(fixture, "rnet");

        CollectionAssert.AreEqual(RentAndTitleFirst, titles, "rnet finds rent by one transposition; the Description of Weekly report has nothing close");
    }

    [TestMethod, TestCategory("Unit")]
    public void PartialWordMatchesAsPrefix()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Item.Create("Payment due", "", Today), Item.Create("Errands", "", Today));

        var titles = Titles(fixture, "pay");

        CollectionAssert.AreEqual(PaymentOnly, titles);
    }

    [TestMethod, TestCategory("Unit")]
    public void WordOrderDoesNotMatter()
    {
        using var fixture = SeedRentScenario();

        var forward = Titles(fixture, "pay rent");
        var reversed = Titles(fixture, "rent pay");

        CollectionAssert.AreEqual(PayRentRanking, forward);
        CollectionAssert.AreEqual(forward, reversed);
    }

    [TestMethod, TestCategory("Unit")]
    public void EqualScoresKeepTheGivenOrdering()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Item.Create("Zeta task", "", Today), Item.Create("Alpha task", "", Today));

        var titles = Titles(fixture, "task");

        CollectionAssert.AreEqual(ZetaThenAlpha, titles, "ties keep the BACKLOG position, they are not sorted by name");
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyAndWhitespaceQueriesReturnEveryIdInOrder()
    {
        using var fixture = SeedRentScenario();

        CollectionAssert.AreEqual(SeededOrder, Titles(fixture, ""));
        CollectionAssert.AreEqual(SeededOrder, Titles(fixture, "   "));
    }

    [TestMethod, TestCategory("Unit")]
    public void TagTokensAreAndedIgnoringCase()
    {
        using var fixture = SeedTagged();

        CollectionAssert.AreEqual(OnlyBoth, Titles(fixture, "#work #HOME"), "only the ITEM carrying both TAGs");
        CollectionAssert.AreEqual(WorkCarriers, Titles(fixture, "#WORK"), "#WORK finds the TAG Work");
    }

    [TestMethod, TestCategory("Unit")]
    public void ATokenNamingNoCarriedTagMatchesNothing()
    {
        using var fixture = SeedTagged();

        Assert.IsEmpty(Titles(fixture, "#nope"));
        Assert.IsEmpty(Titles(fixture, "#work #nope"));
    }

    [TestMethod, TestCategory("Unit")]
    public void OnlyTagTokensKeepTheGivenOrdering()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Tagged("Zeta", "work"), Tagged("Alpha", "work"), Tagged("Mid"));

        CollectionAssert.AreEqual(ZetaThenAlphaTitles, Titles(fixture, "#work"));
    }

    [TestMethod, TestCategory("Unit")]
    public void TagTokensWithFreeTextRankTheTagCarriers()
    {
        using var fixture = BacklogFixture.Create(Today);
        var inDescription = Tagged("Rent notes", "work");
        inDescription.Description = "pay rent today";
        fixture.Seed(inDescription, Tagged("Pay rent", "work"), Tagged("Pay rent"));

        var titles = Titles(fixture, "#work pay rent");

        CollectionAssert.AreEqual(TitleThenDescription, titles, "the untagged Pay rent is excluded; Title ranks above Description");
    }

    [TestMethod, TestCategory("Unit")]
    public void AQueryOfOnlyPunctuationDoesNotFilter()
    {
        using var fixture = SeedRentScenario();

        CollectionAssert.AreEqual(SeededOrder, Titles(fixture, "#"));
        CollectionAssert.AreEqual(SeededOrder, Titles(fixture, "?!"));
    }

    private static BacklogFixture SeedTagged()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.Seed(Tagged("Both", "Work", "Home"), Tagged("WorkOnly", "Work"), Tagged("Untagged"));
        return fixture;
    }

    private static Item Tagged(string title, params string[] tags)
    {
        var item = Item.Create(title, "", Today);
        item.Tags.AddRange(tags);
        return item;
    }

    private static BacklogFixture SeedRentScenario()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.Seed(
            Item.Create("Weekly report", "pay attention", Today),
            Item.Create("Pay rent", "", Today),
            Item.Create("Groceries", "", Today));
        return fixture;
    }

    // The titles of the ranked result, mapping the real BACKLOG ordering to SearchableItems.
    private static string[] Titles(BacklogFixture fixture, string text)
    {
        var contents = new Dictionary<string, string> { ["Groceries"] = "pay the rent online" };
        var ordered = fixture.Backlog.GetOrderedBacklog()
            .Select(item => SearchableItem.From(item, contents.GetValueOrDefault(item.Title, "")))
            .ToList();
        var byId = ordered.ToDictionary(item => item.Id, item => item.Title);

        var ids = BacklogFilter.Apply(ordered, FilterQuery.Parse(text));

        return [.. ids.Select(id => byId[id])];
    }
}
