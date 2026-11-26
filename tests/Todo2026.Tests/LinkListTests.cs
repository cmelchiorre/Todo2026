using Todo2026.Core.Links;

namespace Todo2026.Tests;

// The ordered LINKs of an ITEM PAGE draft (ITEM-11, ITEM-15, D-14): an immutable value with ordinal sequence equality. Duplicates
// are allowed (Add LINK Additional Information), so every operation works by position.
[TestClass]
public sealed class LinkListTests
{
    private static readonly LinkDraft Docs = new("Docs", @"C:\docs");
    private static readonly LinkDraft Web = new("Web", "https://example.com");

    [TestMethod, TestCategory("Unit")]
    public void Empty_HasNoItems_AndFromAnEmptySequenceIsEmpty()
    {
        Assert.AreEqual(0, LinkList.Empty.Count);
        Assert.AreEqual(0, LinkList.Empty.Items.Count);
        Assert.AreSame(LinkList.Empty, LinkList.From([]));
    }

    [TestMethod, TestCategory("Unit")]
    public void Add_AppendsAtTheEnd_AndKeepsTheInsertionOrder()
    {
        var list = LinkList.Empty.Add(Docs).Add(Web);

        CollectionAssert.AreEqual(new[] { Docs, Web }, list.Items.ToArray());
        Assert.AreEqual(2, list.Count);
    }

    // ITEM-11 adjacency edge: the same Caption and Target again is a second entry; both are kept.
    [TestMethod, TestCategory("Unit")]
    public void Add_OfAnIdenticalLink_AppendsASecondEntry()
    {
        var list = LinkList.Empty.Add(Docs).Add(new LinkDraft("Docs", @"C:\docs"));

        Assert.AreEqual(2, list.Count);
        Assert.AreEqual(list.Items[0], list.Items[1]);
    }

    // ITEM-15: Edit LINK keeps the position; an equal value is no change (the very same list).
    [TestMethod, TestCategory("Unit")]
    public void Replace_KeepsThePosition_AndAnEqualValueReturnsTheSameList()
    {
        var list = LinkList.From([Docs, Web, Docs]);
        var mail = new LinkDraft("Mail", "mailto:someone@example.com");

        var replaced = list.Replace(1, mail);

        CollectionAssert.AreEqual(new[] { Docs, mail, Docs }, replaced.Items.ToArray());
        Assert.AreSame(list, list.Replace(1, new LinkDraft("Web", "https://example.com")));
        CollectionAssert.AreEqual(new[] { Docs, Web, Docs }, list.Items.ToArray(), "the list itself is unchanged");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(-1)]
    [DataRow(3)]
    public void Replace_AtAnIndexOutsideTheList_Throws(int index)
    {
        var list = LinkList.From([Docs, Web, Docs]);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => list.Replace(index, Web));
    }

    // ----- Order LINKS (ITEM-17, D-07): Move works by position; the target is the index in the RESULTING list -----

    private static readonly LinkDraft Mail = new("Mail", "mailto:someone@example.com");

    [TestMethod, TestCategory("Unit")]
    public void Move_TheFirstToTheEnd_PutsItLast()
    {
        var list = LinkList.From([Docs, Web, Mail]);

        var moved = list.Move(0, 2);

        CollectionAssert.AreEqual(new[] { Web, Mail, Docs }, moved.Items.ToArray());
        CollectionAssert.AreEqual(new[] { Docs, Web, Mail }, list.Items.ToArray(), "the list itself is unchanged");
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_TheLastToTheTop_PutsItFirst()
    {
        var moved = LinkList.From([Docs, Web, Mail]).Move(2, 0);

        CollectionAssert.AreEqual(new[] { Mail, Docs, Web }, moved.Items.ToArray());
    }

    // Order LINKS 1a: a drop at the current position, or a target that clamps back to it, is no change (the very same list).
    [TestMethod, TestCategory("Unit")]
    [DataRow(1, 1)]
    [DataRow(2, 99)]
    [DataRow(0, -5)]
    public void Move_ToTheSamePlace_ReturnsTheSameList(int from, int target)
    {
        var list = LinkList.From([Docs, Web, Mail]);

        Assert.AreSame(list, list.Move(from, target));
    }

    [TestMethod, TestCategory("Unit")]
    public void Move_ATargetBeyondTheEnd_IsClampedToTheLastPlace()
    {
        var moved = LinkList.From([Docs, Web, Mail]).Move(0, 99);

        CollectionAssert.AreEqual(new[] { Web, Mail, Docs }, moved.Items.ToArray());
    }

    // Duplicates are allowed: the entry is chosen by index, so only that entry changes place; a move that gives an equal
    // sequence (two identical LINKs swapping) is no change.
    [TestMethod, TestCategory("Unit")]
    public void Move_WithDuplicates_MovesByIndex()
    {
        var list = LinkList.From([Docs, Web, Docs]);

        CollectionAssert.AreEqual(new[] { Docs, Docs, Web }, list.Move(2, 1).Items.ToArray());
        CollectionAssert.AreEqual(new[] { Web, Docs, Docs }, list.Move(0, 2).Items.ToArray());

        var twins = LinkList.From([Docs, Docs, Web]);
        Assert.AreSame(twins, twins.Move(0, 1), "swapping two identical LINKs changes nothing");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(-1)]
    [DataRow(3)]
    public void Move_FromAnIndexOutsideTheList_Throws(int from)
    {
        var list = LinkList.From([Docs, Web, Mail]);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => list.Move(from, 0));
    }

    // ----- Remove LINK from ITEM (ITEM-16): RemoveAt works by position; the gap closes and the rest keeps its order -----

    [TestMethod, TestCategory("Unit")]
    public void RemoveAt_TheMiddleEntry_LeavesTheOthersInOrder()
    {
        var list = LinkList.From([Docs, Web, Mail]);

        var removed = list.RemoveAt(1);

        CollectionAssert.AreEqual(new[] { Docs, Mail }, removed.Items.ToArray());
        CollectionAssert.AreEqual(new[] { Docs, Web, Mail }, list.Items.ToArray(), "the list itself is unchanged");
    }

    // ITEM-16 adjacency edge: duplicates are allowed, so removing one of two identical LINKs leaves exactly the other one.
    [TestMethod, TestCategory("Unit")]
    public void RemoveAt_OneOfTwoIdenticalLinks_LeavesExactlyOne()
    {
        var twins = LinkList.From([Docs, new LinkDraft("Docs", @"C:\docs")]);

        var removed = twins.RemoveAt(0);

        Assert.AreEqual(1, removed.Count);
        Assert.AreEqual(Docs, removed.Items[0]);
    }

    // ITEM-16 empty edge: removing the last LINK gives the empty list, which is valid for saving.
    [TestMethod, TestCategory("Unit")]
    public void RemoveAt_TheOnlyEntry_GivesEmpty()
    {
        Assert.AreSame(LinkList.Empty, LinkList.From([Web]).RemoveAt(0));
    }

    [TestMethod, TestCategory("Unit")]
    public void RemoveAt_OnTheEmptyList_Throws()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LinkList.Empty.RemoveAt(0));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(-1)]
    [DataRow(3)]
    public void RemoveAt_AnIndexOutsideTheList_Throws(int index)
    {
        var list = LinkList.From([Docs, Web, Mail]);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => list.RemoveAt(index));
    }

    [TestMethod, TestCategory("Unit")]
    public void Equality_IsOrdinal_AndBySequence()
    {
        Assert.AreEqual(LinkList.From([Docs, Web]), LinkList.Empty.Add(Docs).Add(Web));
        Assert.AreEqual(LinkList.From([Docs, Web]).GetHashCode(), LinkList.Empty.Add(Docs).Add(Web).GetHashCode());
        Assert.AreNotEqual(LinkList.From([Docs, Web]), LinkList.From([Web, Docs]), "the order matters");
        Assert.AreNotEqual(LinkList.From([Docs]), LinkList.From([new LinkDraft("docs", @"C:\docs")]), "the caption is ordinal");
        Assert.AreNotEqual(LinkList.From([Docs]), LinkList.From([new LinkDraft("Docs", @"C:\Docs")]), "the target is ordinal");
        Assert.AreNotEqual(LinkList.From([Docs]), LinkList.From([Docs, Docs]));
    }
}
