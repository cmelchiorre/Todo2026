using Todo2026.Core.Search;

namespace Todo2026.Tests;

// The grammar of the filter field: "#tag" tokens and free text (use case Filter BACKLOG step 3, P4-03).
[TestClass]
public sealed class FilterQueryTests
{
    private static readonly string[] WorkAndHome = ["work", "Home"];
    private static readonly string[] OnlyWork = ["work"];
    private static readonly string[] Nothing = [];
    private static readonly string[] HashInsideTag = ["a#b"];

    [TestMethod, TestCategory("Unit")]
    public void TagTokensAndFreeTextAreSeparated()
    {
        var query = FilterQuery.Parse("#work #Home report");

        CollectionAssert.AreEqual(WorkAndHome, query.Tags.ToArray());
        Assert.AreEqual("report", query.FreeText);
        Assert.IsFalse(query.IsEmpty);
    }

    [TestMethod, TestCategory("Unit")]
    public void TagsDifferingByCaseCountOnce()
    {
        var query = FilterQuery.Parse("#work #WORK");

        CollectionAssert.AreEqual(OnlyWork, query.Tags.ToArray());
        Assert.IsFalse(query.HasFreeText);
    }

    [TestMethod, TestCategory("Unit")]
    public void HashInsideAWordStaysFreeText()
    {
        var query = FilterQuery.Parse("C# notes");

        CollectionAssert.AreEqual(Nothing, query.Tags.ToArray());
        Assert.AreEqual("C# notes", query.FreeText);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("#")]
    [DataRow("a # b")]
    [DataRow("  #  ")]
    public void ALoneHashStaysFreeText(string text)
    {
        var query = FilterQuery.Parse(text);

        CollectionAssert.AreEqual(Nothing, query.Tags.ToArray());
        Assert.AreEqual(text.Trim(), query.FreeText);
    }

    [TestMethod, TestCategory("Unit")]
    public void HashInsideATagTokenBelongsToTheName()
    {
        var query = FilterQuery.Parse("#a#b");

        CollectionAssert.AreEqual(HashInsideTag, query.Tags.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void TagTokenAfterFreeTextIsRecognized()
    {
        var query = FilterQuery.Parse("report  #work later");

        CollectionAssert.AreEqual(OnlyWork, query.Tags.ToArray());
        Assert.AreEqual("report later", query.FreeText);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("   ")]
    public void BlankTextIsAnEmptyQuery(string text)
    {
        Assert.IsTrue(FilterQuery.Parse(text).IsEmpty);
    }

    [TestMethod, TestCategory("Unit")]
    public void HostileLongInputParsesQuickly()
    {
        var query = FilterQuery.Parse(new string('#', 200_000) + " " + string.Concat(Enumerable.Repeat("# ", 50_000)));

        Assert.HasCount(1, query.Tags);
    }
}
