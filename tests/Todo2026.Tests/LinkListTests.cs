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
