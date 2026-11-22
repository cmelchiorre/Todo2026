using Todo2026.Core.Backlog;

namespace Todo2026.Tests;

// TagList (plan 04-07): the ordered TAG names of an ITEM PAGE draft, an immutable value. The draft compares equal to its baseline
// only when nothing changed, so every operation that changes nothing must hand back the very same list.
[TestClass]
public sealed class TagListTests
{
    private static readonly string[] AbcNames = ["a", "b", "c"];
    private static readonly string[] BcaNames = ["b", "c", "a"];
    private static readonly string[] AcNames = ["a", "c"];
    private static readonly string[] CabNames = ["c", "a", "b"];
    private static readonly string[] WorkHome = ["Work", "home"];

    private static TagList Abc() => TagList.From(AbcNames);

    [TestMethod, TestCategory("Unit")]
    public void Equality_IsOrderSensitive_AndOrdinal()
    {
        Assert.AreEqual(TagList.From(["a", "b"]), TagList.From(["a", "b"]));
        Assert.AreEqual(TagList.From(["a", "b"]).GetHashCode(), TagList.From(["a", "b"]).GetHashCode());
        Assert.AreNotEqual(TagList.From(["a", "b"]), TagList.From(["b", "a"]), "reordering is a change");
        Assert.AreNotEqual(TagList.From(["work"]), TagList.From(["Work"]), "typing the case back is the only way to no change");
        Assert.AreNotEqual(TagList.From(["a"]), TagList.From(["a", "b"]));
        Assert.IsFalse(TagList.From(["a"]).Equals((TagList?)null));
    }

    [TestMethod, TestCategory("Unit")]
    public void From_OfNoNames_IsTheEmptyInstance()
    {
        Assert.AreSame(TagList.Empty, TagList.From([]));
        Assert.AreEqual(0, TagList.Empty.Names.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void Contains_MatchesIgnoringCase()
    {
        var list = TagList.From(["Work"]);

        Assert.IsTrue(list.Contains("work"));
        Assert.IsTrue(list.Contains("WORK"));
        Assert.IsFalse(list.Contains("home"));
    }

    [TestMethod, TestCategory("Unit")]
    public void Add_PutsANewNameAtTheEnd_AndANameAlreadyThereInAnyCase_ReturnsTheSameInstance()
    {
        var list = TagList.From(["Work"]);

        CollectionAssert.AreEqual(WorkHome, list.Add("home").Names.ToArray());
        Assert.AreSame(list, list.Add("work"));
        Assert.AreSame(list, list.Add("WORK"));
    }

    [TestMethod, TestCategory("Unit")]
    public void Remove_MatchesIgnoringCase_KeepsTheOrderOfTheRest_AndAnAbsentNameReturnsTheSameInstance()
    {
        var list = Abc();

        CollectionAssert.AreEqual(AcNames, list.Remove("B").Names.ToArray());
        Assert.AreSame(list, list.Remove("missing"));
        Assert.AreSame(TagList.Empty, TagList.From(["a"]).Remove("a"), "the last TAG gives the empty list");
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_EndsTheNameAtTheTargetIndexOfTheResult()
    {
        var list = Abc();

        CollectionAssert.AreEqual(BcaNames, list.Move("a", 2).Names.ToArray());
        CollectionAssert.AreEqual(CabNames, list.Move("c", 0).Names.ToArray());
        CollectionAssert.AreEqual(BcaNames, list.Move("A", 2).Names.ToArray(), "the name is matched ignoring case");
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_ToTheCurrentIndex_OrOfAnAbsentName_ReturnsTheSameInstance()
    {
        var list = Abc();

        Assert.AreSame(list, list.Move("b", 1));
        Assert.AreSame(list, list.Move("a", 0));
        Assert.AreSame(list, list.Move("missing", 1));
    }

    // The target is clamped to the list (not an error): a drop past either end puts the name at that end.
    [TestMethod, TestCategory("Unit")]
    public void Move_ToAnIndexOutsideTheList_IsClampedToTheEnds()
    {
        var list = Abc();

        CollectionAssert.AreEqual(BcaNames, list.Move("a", 99).Names.ToArray());
        CollectionAssert.AreEqual(CabNames, list.Move("c", -5).Names.ToArray());
        Assert.AreSame(list, list.Move("c", 99), "already last: no change");
    }
}
