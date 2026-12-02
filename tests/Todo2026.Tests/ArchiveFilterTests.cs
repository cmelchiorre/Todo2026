using Todo2026.Core.Archive;
using Todo2026.Core.Domain;
using Todo2026.Core.Search;

namespace Todo2026.Tests;

// The ARCHIVE filter engine (Filter ARCHIVE steps 3 and 4, ARCH-04, D-07): the BACKLOG's TAG-token AND rule and fuzzy free text,
// then the ARCHIVE's own sort. Pure: it reads materialized ITEMs and writes nothing.
[TestClass]
public sealed class ArchiveFilterTests
{
    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly string[] ContentsThenDepositThenTitle = ["Groceries", "Rent deposit", "Pay rent"];
    private static readonly string[] TitleBeforeContents = ["Pay rent", "Groceries"];
    private static readonly string[] WorkCarriers = ["B", "A"];
    private static readonly string[] OnlyB = ["B"];
    private static readonly string[] ArchiveOrder = ["newest", "middle", "oldest"];
    private static readonly string[] CafeOnly = ["Café visit"];
    private static readonly string[] RentByRelevance = ["Rent", "Pay rent", "Groceries"];
    private static readonly string[] RentByArchiveDate = ["Groceries", "Rent", "Pay rent"];
    private static readonly string[] SuggestedNames = ["work", "Home", "old-tag", "zeta"];
    private static readonly string[] AstralTitle = ["\U0001D400\U0001D401\U0001D402 report"];

    private static Item Archived(string title, DateOnly archivedDate, DateOnly createdDate, params string[] tags)
    {
        var item = Item.Create(title, "", createdDate);
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = archivedDate;
        item.Tags = [.. tags];
        return item;
    }

    private static string Paragraph(string text) => $"<FlowDocument xmlns=\"{P}\"><Paragraph>{text}</Paragraph></FlowDocument>";

    private static string[] Titles(IReadOnlyList<Item> archive, string text, ArchiveSort sort = ArchiveSort.ArchiveDate) =>
        [.. ArchiveFilter.Apply(archive, FilterQuery.Parse(text), sort).Select(item => item.Title)];

    // Step 3 and 4: only the ITEMs whose fuzzy score is above 0, ArchivedDate most recent first. A Contents match counts.
    [TestMethod, TestCategory("Unit")]
    public void FreeText_KeepsOnlyTheMatches_MostRecentArchivedDateFirst()
    {
        var groceries = Archived("Groceries", new(2026, 11, 28), new(2026, 11, 1));
        groceries.Contents = Paragraph("pay the rent online");
        Item[] archive =
        [
            Archived("Pay rent", new(2026, 11, 20), new(2026, 11, 1)),
            Archived("Weekly report", new(2026, 11, 29), new(2026, 11, 1)),
            groceries,
            Archived("Rent deposit", new(2026, 11, 25), new(2026, 11, 2)),
        ];

        CollectionAssert.AreEqual(ContentsThenDepositThenTitle, Titles(archive, "rent"), "Weekly report does not match and is dropped");
    }

    // D-30, Phase 4 review IN-05: the ARCHIVE shares the scorer, so a letter outside the Basic Multilingual Plane is found too.
    [TestMethod, TestCategory("Unit")]
    public void FreeText_FindsATitleWithLettersOutsideTheBasicMultilingualPlane()
    {
        Item[] archive =
        [
            Archived("\U0001D400\U0001D401\U0001D402 report", new(2026, 11, 20), new(2026, 11, 1)),
            Archived("Groceries", new(2026, 11, 25), new(2026, 11, 1)),
        ];

        CollectionAssert.AreEqual(AstralTitle, Titles(archive, "\U0001D400\U0001D401\U0001D402"));
    }

    // Ordering edge (step 4, Archive date): with free text, equal ArchivedDates are ordered by relevance, not by CreatedDate.
    [TestMethod, TestCategory("Unit")]
    public void EqualArchivedDates_WithFreeText_AreOrderedByScore()
    {
        var groceries = Archived("Groceries", new(2026, 11, 25), new(2026, 11, 10));
        groceries.Contents = Paragraph("pay the rent online");
        Item[] archive = [groceries, Archived("Pay rent", new(2026, 11, 25), new(2026, 11, 1))];

        CollectionAssert.AreEqual(TitleBeforeContents, Titles(archive, "rent"), "the Title match outranks the newer Contents match");
    }

    // Adjacency edge (3a): a TAG token matches a carried name exactly, ignoring case, also when no TAG of that name exists.
    [TestMethod, TestCategory("Unit")]
    public void TagTokens_MatchCarriedNames_IgnoringCase_AndAreAnded()
    {
        Item[] archive =
        [
            Archived("A", new(2026, 11, 20), new(2026, 11, 1), "Work"),
            Archived("B", new(2026, 11, 25), new(2026, 11, 1), "work", "home"),
            Archived("C", new(2026, 11, 28), new(2026, 11, 1), "home"),
        ];

        CollectionAssert.AreEqual(WorkCarriers, Titles(archive, "#work"));
        CollectionAssert.AreEqual(OnlyB, Titles(archive, "#WORK #Home"));
    }

    // Adjacency edge: a token that is only a prefix of a carried name, or names nothing, matches no ITEM.
    [TestMethod, TestCategory("Unit")]
    public void ATokenThatIsOnlyAPrefix_OrNamesNothing_MatchesNoItem()
    {
        Item[] archive = [Archived("A", new(2026, 11, 20), new(2026, 11, 1), "Work")];

        Assert.IsEmpty(Titles(archive, "#wor"));
        Assert.IsEmpty(Titles(archive, "#work #nope"));
    }

    // Empty edge: no query, an empty one or a blank one gives the whole ARCHIVE in the ARCHIVE order.
    [TestMethod, TestCategory("Unit")]
    public void NoQuery_ReturnsTheWholeArchive_InTheArchiveOrder()
    {
        Item[] archive =
        [
            Archived("oldest", new(2026, 11, 20), new(2026, 11, 1)),
            Archived("middle", new(2026, 11, 25), new(2026, 11, 2)),
            Archived("newest", new(2026, 11, 25), new(2026, 11, 10)),
        ];

        CollectionAssert.AreEqual(ArchiveOrder, ArchiveFilter.Apply(archive, null, ArchiveSort.ArchiveDate).Select(item => item.Title).ToArray());
        CollectionAssert.AreEqual(ArchiveOrder, Titles(archive, ""));
        CollectionAssert.AreEqual(ArchiveOrder, Titles(archive, "   "));
        CollectionAssert.AreEqual(ArchiveOrdering.Order(archive).Select(item => item.Title).ToArray(), Titles(archive, ""));
    }

    // Empty edge: a query of only punctuation has no token to score and does not filter (Pitfall 12).
    [TestMethod, TestCategory("Unit")]
    public void AQueryOfOnlyPunctuation_DoesNotFilter()
    {
        Item[] archive =
        [
            Archived("oldest", new(2026, 11, 20), new(2026, 11, 1)),
            Archived("middle", new(2026, 11, 25), new(2026, 11, 2)),
            Archived("newest", new(2026, 11, 25), new(2026, 11, 10)),
        ];

        CollectionAssert.AreEqual(ArchiveOrder, Titles(archive, "?!"));
        CollectionAssert.AreEqual(ArchiveOrder, Titles(archive, "#"));
    }

    // Step 4, Relevance: the score first (a Title match above a Contents match), equal scores by ArchivedDate most recent first.
    [TestMethod, TestCategory("Unit")]
    public void Relevance_OrdersByScore_ThenByArchivedDate()
    {
        var groceries = Archived("Groceries", new(2026, 11, 28), new(2026, 11, 1));
        groceries.Contents = Paragraph("pay the rent online");
        Item[] archive =
        [
            Archived("Pay rent", new(2026, 11, 10), new(2026, 11, 1)),
            groceries,
            Archived("Rent", new(2026, 11, 20), new(2026, 11, 1)),
        ];

        CollectionAssert.AreEqual(RentByRelevance, Titles(archive, "rent", ArchiveSort.Relevance));
        CollectionAssert.AreEqual(RentByArchiveDate, Titles(archive, "rent", ArchiveSort.ArchiveDate));
    }

    // Ordering edge: under Relevance, equal score and equal ArchivedDate order by CreatedDate most recent first, then by Id.
    [TestMethod, TestCategory("Unit")]
    public void Relevance_EqualScoreAndArchivedDate_OrdersByCreatedDate_ThenById()
    {
        var first = Archived("rent a", new(2026, 11, 20), new(2026, 11, 1));
        var second = Archived("rent b", new(2026, 11, 20), new(2026, 11, 1));
        Item[] archive = [first, second, Archived("rent c", new(2026, 11, 20), new(2026, 11, 5))];
        var byId = archive.Take(2).OrderBy(item => item.Id).Select(item => item.Title);

        CollectionAssert.AreEqual(byId.Prepend("rent c").ToArray(), Titles(archive, "rent", ArchiveSort.Relevance));
    }

    // Pitfall 12: only tokenized free text counts; TAG tokens and punctuation do not make Relevance selectable.
    [TestMethod, TestCategory("Unit")]
    public void HasScorableText_NeedsATokenOfFreeText()
    {
        Assert.IsFalse(ArchiveFilter.HasScorableText(null));
        Assert.IsFalse(ArchiveFilter.HasScorableText(FilterQuery.Parse("#work")));
        Assert.IsFalse(ArchiveFilter.HasScorableText(FilterQuery.Parse("?!")));
        Assert.IsFalse(ArchiveFilter.HasScorableText(FilterQuery.Parse("  ")));
        Assert.IsTrue(ArchiveFilter.HasScorableText(FilterQuery.Parse("rent")));
        Assert.IsTrue(ArchiveFilter.HasScorableText(FilterQuery.Parse("#work rent")));
    }

    // 1a, D-07: the existing TAGs and the names carried by ARCHIVED ITEMs, once each by Tag.KeyOf, the global spelling first.
    [TestMethod, TestCategory("Unit")]
    public void SuggestionNames_AreTheTagsThenTheCarriedNames_OnceEachIgnoringCase()
    {
        Tag[] tags = [Tag.Create("work", "#C9D6F5"), Tag.Create("Home", "#E1F3E6")];
        Item[] archive =
        [
            Archived("A", new(2026, 11, 20), new(2026, 11, 1), "Work", "old-tag"),
            Archived("B", new(2026, 11, 21), new(2026, 11, 1), "home", "OLD-TAG", "zeta"),
        ];

        CollectionAssert.AreEqual(SuggestedNames, ArchiveFilter.SuggestionNames(tags, archive).ToArray());
    }

    // Encoding edge (arch 1.4a): free text ignores case and diacritics.
    [TestMethod, TestCategory("Unit")]
    public void FreeText_IgnoresCaseAndDiacritics()
    {
        Item[] archive = [Archived("Café visit", new(2026, 11, 20), new(2026, 11, 1)), Archived("Tea", new(2026, 11, 21), new(2026, 11, 1))];

        CollectionAssert.AreEqual(CafeOnly, Titles(archive, "cafe"));
        CollectionAssert.AreEqual(CafeOnly, Titles(archive, "CAFÉ"));
    }
}
