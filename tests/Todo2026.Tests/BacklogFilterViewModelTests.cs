using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The BACKLOG filter state of the page view model (Filter BACKLOG, BKLG-11, BKLG-13, BKLG-14): not live, ranked, cleared, nothing written.
[TestClass]
public sealed class BacklogFilterViewModelTests
{
    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] PayRentThenGroceries = ["Pay rent", "Groceries"];
    private static readonly string[] AllThree = ["Pay rent", "Weekly report", "Groceries"];

    // "pay the rent online" is the plain text; "rent portal" is the caption of an embedded link and is not searched.
    private static string GroceriesContents() =>
        $"<FlowDocument xmlns=\"{P}\"><Paragraph>pay the rent online <Hyperlink NavigateUri=\"C:\\x\\y.docx\">rent portal</Hyperlink></Paragraph></FlowDocument>";

    private static Item NewItem(string title, string description = "", string contents = "")
    {
        var item = Item.Create(title, description, Today);
        item.Contents = contents;
        return item;
    }

    private static BacklogFixture SeededFixture()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.Seed(NewItem("Pay rent"), NewItem("Weekly report", "pay attention"), NewItem("Groceries", "", GroceriesContents()));
        return fixture;
    }

    private static string[] Titles(Todo2026.App.ViewModels.BacklogPageViewModel page) => [.. page.Items.Select(card => card.Title)];

    [TestMethod, TestCategory("Unit")]
    public void ApplyFilter_ShowsTheRankedMatches_AndMarksTheFilterActive()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        page.FilterText = "pay rent";
        page.ApplyFilterCommand.Execute(null);

        CollectionAssert.AreEqual(PayRentThenGroceries, Titles(page));
        Assert.IsTrue(page.IsFiltered);
        Assert.IsFalse(page.HasNoMatches);
        Assert.AreEqual(3, page.TotalCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void ApplyFilter_DoesNotSearchTheCaptionOfAnEmbeddedLink()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        page.FilterText = "portal";
        page.ApplyFilterCommand.Execute(null);

        Assert.AreEqual(0, page.Items.Count);
        Assert.IsTrue(page.HasNoMatches);
        Assert.IsFalse(page.IsEmpty, "the BACKLOG has ITEMs: this is the no-match message, not the empty-BACKLOG one");
        Assert.IsTrue(page.IsFiltered, "the filter stays active");
    }

    [TestMethod, TestCategory("Unit")]
    public void TypingWithoutApplying_ChangesNothing()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        page.FilterText = "groceries";

        CollectionAssert.AreEqual(AllThree, Titles(page));
        Assert.IsFalse(page.IsFiltered);
    }

    [TestMethod, TestCategory("Unit")]
    public void ClearFilter_EmptiesTheField_AndRestoresThePersistedOrdering()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();
        page.FilterText = "pay rent";
        page.ApplyFilterCommand.Execute(null);

        page.ClearFilterCommand.Execute(null);

        Assert.AreEqual("", page.FilterText);
        Assert.IsFalse(page.IsFiltered);
        CollectionAssert.AreEqual(AllThree, Titles(page));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("   ")]
    public void ApplyFilter_OnAnEmptyOrBlankField_ShowsTheWholeBacklog_AndLeavesTheFieldAsItIs(string text)
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();
        page.FilterText = "pay rent";
        page.ApplyFilterCommand.Execute(null);

        page.FilterText = text;
        page.ApplyFilterCommand.Execute(null);

        Assert.AreEqual(text, page.FilterText);
        Assert.IsFalse(page.IsFiltered);
        CollectionAssert.AreEqual(AllThree, Titles(page));
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyBacklog_WithAFilterApplied_ShowsTheEmptyBacklogMessage_NotTheNoMatchOne()
    {
        using var fixture = BacklogFixture.Create(Today);
        var page = fixture.NewPage();

        page.FilterText = "anything";
        page.ApplyFilterCommand.Execute(null);

        Assert.IsTrue(page.IsEmpty);
        Assert.IsFalse(page.HasNoMatches);
    }

    [TestMethod, TestCategory("Unit")]
    public void Filtering_AndClearing_WriteNothing()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        page.FilterText = "pay rent";
        page.ApplyFilterCommand.Execute(null);
        page.ClearFilterCommand.Execute(null);

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }
}
