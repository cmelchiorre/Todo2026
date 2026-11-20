using Todo2026.App.ViewModels;

namespace Todo2026.Tests;

// The shared suggestion state used by the BACKLOG filter field and the ITEM PAGE tag bar: items, highlight, open, dismiss, accept.
[TestClass]
public sealed class TagSuggestionsViewModelTests
{
    private static readonly string[] Names = ["work", "Web", "home"];
    private static readonly string[] WebThenWork = ["Web", "work"];
    private static readonly string[] EveryName = ["home", "Web", "work"];
    private static readonly string[] OnlyWork = ["work"];
    private static readonly string[] OnlyWeb = ["Web"];

    private static string[] NamesOf(TagSuggestionsViewModel suggestions) => [.. suggestions.Items.Select(item => item.Name)];

    [TestMethod, TestCategory("Unit")]
    public void Update_ListsTheMatchingNames_WithoutHighlight_AndOpens()
    {
        var suggestions = new TagSuggestionsViewModel();

        suggestions.Update(Names, "w");

        CollectionAssert.AreEqual(WebThenWork, NamesOf(suggestions));
        Assert.AreEqual(-1, suggestions.HighlightIndex);
        Assert.IsNull(suggestions.Highlighted);
        Assert.IsTrue(suggestions.IsOpen);
        Assert.IsFalse(suggestions.Items.Any(item => item.IsHighlighted));
    }

    [TestMethod, TestCategory("Unit")]
    public void Update_WithAnEmptyPrefix_ListsEveryName()
    {
        var suggestions = new TagSuggestionsViewModel();

        suggestions.Update(Names, "");

        CollectionAssert.AreEqual(EveryName, NamesOf(suggestions));
        Assert.IsTrue(suggestions.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void Update_WithNoMatch_IsClosed()
    {
        var suggestions = new TagSuggestionsViewModel();

        suggestions.Update(Names, "zzz");

        Assert.AreEqual(0, suggestions.Items.Count);
        Assert.IsFalse(suggestions.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void Update_WithANullPrefix_Closes()
    {
        var suggestions = new TagSuggestionsViewModel();
        suggestions.Update(Names, "w");

        suggestions.Update(Names, null);

        Assert.AreEqual(0, suggestions.Items.Count);
        Assert.IsFalse(suggestions.IsOpen);
        Assert.AreEqual(-1, suggestions.HighlightIndex);
    }

    [TestMethod, TestCategory("Unit")]
    public void MoveHighlight_StartsFromNone_ClampsAtBothEnds_AndMarksTheItem()
    {
        var suggestions = new TagSuggestionsViewModel();
        suggestions.Update(Names, "w");

        suggestions.MoveHighlight(+1);
        Assert.AreEqual("Web", suggestions.Highlighted);
        Assert.IsTrue(suggestions.Items[0].IsHighlighted);
        Assert.IsFalse(suggestions.Items[1].IsHighlighted);

        suggestions.MoveHighlight(+1);
        Assert.AreEqual("work", suggestions.Highlighted);

        suggestions.MoveHighlight(+1);
        Assert.AreEqual("work", suggestions.Highlighted, "stays on the last one");

        suggestions.MoveHighlight(-1);
        Assert.AreEqual("Web", suggestions.Highlighted);

        suggestions.MoveHighlight(-1);
        Assert.AreEqual("Web", suggestions.Highlighted, "stays on the first one");
    }

    [TestMethod, TestCategory("Unit")]
    public void MoveHighlight_WhileClosed_DoesNothing()
    {
        var suggestions = new TagSuggestionsViewModel();
        suggestions.Update(Names, "zzz");

        suggestions.MoveHighlight(+1);

        Assert.AreEqual(-1, suggestions.HighlightIndex);
        Assert.IsNull(suggestions.Highlighted);
    }

    [TestMethod, TestCategory("Unit")]
    public void Dismiss_ClosesUntilThePrefixChanges()
    {
        var suggestions = new TagSuggestionsViewModel();
        suggestions.Update(Names, "w");
        suggestions.MoveHighlight(+1);

        suggestions.Dismiss();
        Assert.IsFalse(suggestions.IsOpen);

        suggestions.Update(Names, "w");
        Assert.IsFalse(suggestions.IsOpen, "the same prefix keeps it dismissed (caret moves and refreshes do not reopen it)");

        suggestions.Update(Names, "we");
        Assert.IsTrue(suggestions.IsOpen, "a changed prefix reopens it");
        Assert.AreEqual(-1, suggestions.HighlightIndex, "a changed prefix starts without a highlight");
    }

    [TestMethod, TestCategory("Unit")]
    public void Dismiss_ThenLeavingTheTokenAndComingBack_ReopensIt()
    {
        var suggestions = new TagSuggestionsViewModel();
        suggestions.Update(Names, "w");
        suggestions.Dismiss();

        suggestions.Update(Names, null);
        suggestions.Update(Names, "w");

        Assert.IsTrue(suggestions.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void AcceptCommand_RaisesAcceptedWithTheName()
    {
        var suggestions = new TagSuggestionsViewModel();
        suggestions.Update(Names, "w");
        var accepted = new List<string>();
        suggestions.Accepted += (_, name) => accepted.Add(name);

        suggestions.AcceptCommand.Execute("work");

        CollectionAssert.AreEqual(OnlyWork, accepted);
    }

    [TestMethod, TestCategory("Unit")]
    public void AcceptHighlighted_RaisesAcceptedWithTheHighlightedName_OrDoesNothingWithoutOne()
    {
        var suggestions = new TagSuggestionsViewModel();
        suggestions.Update(Names, "w");
        var accepted = new List<string>();
        suggestions.Accepted += (_, name) => accepted.Add(name);

        Assert.IsFalse(suggestions.AcceptHighlighted(), "nothing is highlighted");
        Assert.AreEqual(0, accepted.Count);

        suggestions.MoveHighlight(+1);
        Assert.IsTrue(suggestions.AcceptHighlighted());
        CollectionAssert.AreEqual(OnlyWeb, accepted);
    }

    [TestMethod, TestCategory("Unit")]
    public void Changes_RaisePropertyChanged_ForTheOpenStateAndTheItems()
    {
        var suggestions = new TagSuggestionsViewModel();
        var changed = new List<string?>();
        suggestions.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        suggestions.Update(Names, "w");

        CollectionAssert.Contains(changed, nameof(TagSuggestionsViewModel.IsOpen));
        CollectionAssert.Contains(changed, nameof(TagSuggestionsViewModel.Items));

        changed.Clear();
        suggestions.MoveHighlight(+1);
        CollectionAssert.Contains(changed, nameof(TagSuggestionsViewModel.Items));
        CollectionAssert.Contains(changed, nameof(TagSuggestionsViewModel.HighlightIndex));
    }
}
