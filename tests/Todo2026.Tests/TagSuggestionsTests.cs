using Todo2026.Core.Tags;

namespace Todo2026.Tests;

// TAG suggestions for the filter field and the tag bar (BKLG-12 core; Filter BACKLOG 1a, Add TAG to ITEM step 3).
[TestClass]
public sealed class TagSuggestionsTests
{
    private static readonly string[] Names = ["Work", "web", "Home", "WEEKEND"];
    private static readonly string[] WebAndWeekend = ["web", "WEEKEND"];
    private static readonly string[] AllSorted = ["Home", "web", "WEEKEND", "Work"];
    private static readonly string[] WNames = ["web", "WEEKEND", "Work"];
    private static readonly string[] NoNames = [];

    [TestMethod, TestCategory("Unit")]
    public void MatchReturnsPrefixMatchesSortedIgnoringCase()
    {
        CollectionAssert.AreEqual(WebAndWeekend, TagSuggestions.Match(Names, "we").ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyPrefixReturnsEveryNameSorted()
    {
        CollectionAssert.AreEqual(AllSorted, TagSuggestions.Match(Names, "").ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void PrefixIsTrimmedAndCaseInsensitive()
    {
        CollectionAssert.AreEqual(WNames, TagSuggestions.Match(Names, " W").ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void UnknownPrefixReturnsNothing()
    {
        CollectionAssert.AreEqual(NoNames, TagSuggestions.Match(Names, "x").ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void TokenAtTheCaretIsFoundWithItsPrefix()
    {
        Assert.IsTrue(TagSuggestions.TryGetTagToken("report #wo", 10, out var token));

        Assert.AreEqual(new TagToken(7, 3, "wo"), token);
    }

    [TestMethod, TestCategory("Unit")]
    public void CaretRightAfterTheHashGivesAnEmptyPrefix()
    {
        Assert.IsTrue(TagSuggestions.TryGetTagToken("report #wo", 8, out var token));

        Assert.AreEqual(new TagToken(7, 3, ""), token);
    }

    [TestMethod, TestCategory("Unit")]
    public void CaretInTheMiddleOfATokenUsesTheTextBeforeIt()
    {
        Assert.IsTrue(TagSuggestions.TryGetTagToken("#work later", 3, out var token));

        Assert.AreEqual(new TagToken(0, 5, "wo"), token, "the token still covers the whole word");
    }

    [TestMethod, TestCategory("Unit")]
    public void HashInsideAWordIsNoToken()
    {
        Assert.IsFalse(TagSuggestions.TryGetTagToken("C#x", 3, out _));
    }

    [TestMethod, TestCategory("Unit")]
    public void CaretInAFreeWordIsNoToken()
    {
        Assert.IsFalse(TagSuggestions.TryGetTagToken("report #wo", 4, out _));
    }

    [TestMethod, TestCategory("Unit")]
    public void CaretPastTheTokenIsNoToken()
    {
        Assert.IsFalse(TagSuggestions.TryGetTagToken("#work later", 11, out _), "whitespace lies between the # and the caret");
    }

    [TestMethod, TestCategory("Unit")]
    public void CaretBeforeTheHashIsNoToken()
    {
        Assert.IsFalse(TagSuggestions.TryGetTagToken("a #b", 2, out _));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("", 0)]
    [DataRow("abc", 9)]
    [DataRow("abc", -1)]
    public void CaretOutsideTheTextIsNoToken(string text, int caret)
    {
        Assert.IsFalse(TagSuggestions.TryGetTagToken(text, caret, out _));
    }

    [TestMethod, TestCategory("Unit")]
    public void CompleteAtTheEndInsertsTheNameAndATrailingSpace()
    {
        Assert.IsTrue(TagSuggestions.TryGetTagToken("report #wo", 10, out var token));

        var (text, caret) = TagSuggestions.Complete("report #wo", token, "Work");

        Assert.AreEqual("report #Work ", text);
        Assert.AreEqual(13, caret);
    }

    [TestMethod, TestCategory("Unit")]
    public void CompleteInTheMiddleReplacesOnlyTheToken()
    {
        Assert.IsTrue(TagSuggestions.TryGetTagToken("#wo later", 3, out var token));

        var (text, caret) = TagSuggestions.Complete("#wo later", token, "Work");

        Assert.AreEqual("#Work later", text, "the existing space is kept, no second one is added");
        Assert.AreEqual(6, caret, "the caret sits after the space, ready for the next word");
    }
}
