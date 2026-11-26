using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;

namespace Todo2026.Tests;

[TestClass]
public sealed class ItemDraftTests
{
    private static readonly DateOnly Created = new(2026, 11, 1);
    private static readonly DateOnly Modified = new(2026, 11, 2);
    private static readonly DateOnly Archived = new(2026, 11, 3);
    private static readonly string[] SomeTags = ["home", "money"];

    private static ItemDraft Baseline() => new(
        "Pay rent",
        "Monthly",
        Priority.Medium,
        new DateOnly(2026, 12, 1),
        new ReminderDraft(new DateOnly(2026, 11, 25), 7));

    [TestMethod, TestCategory("Unit")]
    public void SameValues_AreEqual_AndADifferentFieldIsNot()
    {
        Assert.AreEqual(Baseline(), Baseline());
        Assert.AreEqual(Baseline().GetHashCode(), Baseline().GetHashCode());
        Assert.AreNotEqual(Baseline(), Baseline() with { Title = "Pay the rent" });
        Assert.AreNotEqual(Baseline(), Baseline() with { Description = "Yearly" });
        Assert.AreNotEqual(Baseline(), Baseline() with { Priority = Priority.High });
        Assert.AreNotEqual(Baseline(), Baseline() with { Deadline = null });
        Assert.AreNotEqual(Baseline(), Baseline() with { Deadline = new DateOnly(2026, 12, 2) });
        Assert.AreNotEqual(Baseline(), Baseline() with { Reminder = null });
        Assert.AreNotEqual(Baseline(), Baseline() with { Reminder = new ReminderDraft(new DateOnly(2026, 11, 25), null) });
        Assert.AreNotEqual(Baseline(), Baseline() with { Reminder = new ReminderDraft(new DateOnly(2026, 11, 26), 7) });
    }

    // ITEM-06: the Contents are part of the draft, so a Contents edit is an unsaved change and is written by ApplyTo.
    [TestMethod, TestCategory("Unit")]
    public void Contents_AreWhatSeparatesTwoDrafts_AndApplyToWritesThem()
    {
        const string Stored = "<FlowDocument xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><Paragraph>x</Paragraph></FlowDocument>";
        var withContents = Baseline() with { Contents = Stored };

        Assert.AreNotEqual(Baseline(), withContents);
        Assert.AreEqual(Baseline() with { Contents = Stored }, withContents);
        var same = Baseline() with { Contents = Stored };
        Assert.AreEqual(same.GetHashCode(), withContents.GetHashCode());
        Assert.AreNotEqual(withContents, Baseline() with { Contents = Stored + " " }, "Contents are compared ordinally");

        var item = Item.Create("Pay rent", "Monthly", Created);
        withContents.ApplyTo(item);

        Assert.AreEqual(Stored, item.Contents);
    }

    // D-14: the Links are part of the draft (ITEM-11), compared by sequence, carried by From in order and written by ApplyTo.
    [TestMethod, TestCategory("Unit")]
    public void Links_AreWhatSeparatesTwoDrafts_FromCarriesThemInOrder_AndApplyToWritesThem()
    {
        var docs = new LinkDraft("Docs", @"C:\docs");
        var web = new LinkDraft("Web", "https://example.com");
        var withLinks = Baseline() with { Links = LinkList.From([docs, web]) };

        Assert.AreNotEqual(Baseline(), withLinks);
        Assert.AreEqual(Baseline() with { Links = LinkList.Empty.Add(docs).Add(web) }, withLinks);
        Assert.AreEqual((Baseline() with { Links = LinkList.From([docs, web]) }).GetHashCode(), withLinks.GetHashCode());
        Assert.AreNotEqual(withLinks, Baseline() with { Links = LinkList.From([web, docs]) }, "the order matters");

        var item = Item.Create("Pay rent", "Monthly", Created);
        item.Links = [new Link { Caption = "Old", Target = "https://old.example" }];
        withLinks.ApplyTo(item);

        Assert.AreEqual(2, item.Links.Count);
        Assert.AreEqual("Docs", item.Links[0].Caption);
        Assert.AreEqual(@"C:\docs", item.Links[0].Target);
        Assert.AreEqual("Web", item.Links[1].Caption);
        Assert.AreEqual("https://example.com", item.Links[1].Target);

        var back = ItemDraft.From(item);
        Assert.AreEqual(LinkList.From([docs, web]), back.Links, "From carries the LINKs in their order");
    }

    // ----- staged deletions (D-24): the managed files a draft will delete at Save, part of the draft value -----

    private const string MailFile = @"Files\2026\11\a.eml";
    private const string NoteFile = @"Files\2026\11\note-1.docx";
    private static readonly string[] JustMailFile = [MailFile];
    private static readonly string[] MailAndNoteFiles = [MailFile, NoteFile];

    [TestMethod, TestCategory("Unit")]
    public void StagedDeletions_Empty_HoldsNoKey()
    {
        Assert.AreEqual(0, StagedDeletions.Empty.Keys.Count);
        Assert.IsFalse(StagedDeletions.Empty.Contains(MailFile));
    }

    // Idempotency edge: the set is keyed by ManagedPath.Normalize, so the same file spelled another way is staged once.
    [TestMethod, TestCategory("Unit")]
    public void StagedDeletions_Add_NormalisesTheKey_AndIgnoresAFileAlreadyStaged()
    {
        var staged = StagedDeletions.Empty.Add("Files/2026/11/a.eml");

        CollectionAssert.AreEqual(JustMailFile, staged.Keys.ToArray());
        Assert.IsTrue(staged.Contains(@"FILES\2026\11\.\A.EML"), "Contains compares keys ignoring case");
        Assert.AreSame(staged, staged.Add(@"files\2026\11\A.eml"), "the same file again is no change");
        Assert.AreSame(staged, staged.Add(MailFile));

        var two = staged.Add(NoteFile);
        CollectionAssert.AreEqual(MailAndNoteFiles, two.Keys.ToArray());
        Assert.AreEqual(1, staged.Keys.Count, "the set is immutable");
    }

    // T-5-22: only a managed file can be staged; anything else is no change.
    [TestMethod, TestCategory("Unit")]
    [DataRow(@"..\settings.yaml")]
    [DataRow(@"Files\..\settings.yaml")]
    [DataRow(@"C:\Windows\notepad.exe")]
    [DataRow("https://example.com")]
    [DataRow("")]
    public void StagedDeletions_Add_OfATextThatIsNotAManagedFile_ChangesNothing(string target)
    {
        Assert.AreSame(StagedDeletions.Empty, StagedDeletions.Empty.Add(target));
    }

    [TestMethod, TestCategory("Unit")]
    public void StagedDeletions_AreEqual_ForTheSameKeysIgnoringCase()
    {
        var a = StagedDeletions.Empty.Add(MailFile).Add(NoteFile);
        var b = StagedDeletions.Empty.Add(@"FILES/2026/11/A.EML").Add(NoteFile);

        Assert.AreEqual(a, b);
        Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        Assert.AreNotEqual(a, StagedDeletions.Empty.Add(MailFile));
        Assert.AreNotEqual(StagedDeletions.Empty, StagedDeletions.Empty.Add(MailFile));
    }

    // D-24: the staging is part of the draft value (so it is an unsaved change and travels with the Undo snapshots), From starts
    // with none, and ApplyTo never writes it (the record holds no such field; the files are deleted after the commit, plan 05-09).
    [TestMethod, TestCategory("Unit")]
    public void StagedDeletions_SeparateTwoDrafts_StartEmptyInFrom_AndAreNotWrittenByApplyTo()
    {
        var item = Item.Create("Pay rent", "Monthly", Created);
        item.Links = [new Link { Caption = "Mail", Target = MailFile }];
        var draft = ItemDraft.From(item);
        Assert.AreSame(StagedDeletions.Empty, draft.StagedDeletions);

        var staged = draft with { StagedDeletions = draft.StagedDeletions.Add(MailFile) };
        Assert.AreNotEqual(draft, staged, "two drafts that differ only in the staging are not equal");
        Assert.AreEqual(staged, draft with { StagedDeletions = StagedDeletions.Empty.Add(MailFile) });

        staged.ApplyTo(item);
        Assert.AreEqual(1, item.Links.Count, "the record keeps exactly the draft's LINKs");
        Assert.AreEqual(draft, ItemDraft.From(item), "nothing of the staging reaches the record");
    }

    [TestMethod, TestCategory("Unit")]
    public void Equality_IsOrdinal()
    {
        Assert.AreNotEqual(Baseline(), Baseline() with { Title = "Pay rent " });
        Assert.AreNotEqual(Baseline() with { Title = "café" }, Baseline() with { Title = "café" });
    }

    [TestMethod, TestCategory("Unit")]
    public void From_ThenApplyTo_ChangesOnlyTheDraftFields()
    {
        var item = Item.Create("Pay rent", "Monthly", Created);
        item.Status = ItemStatus.Scheduled;
        item.Contents = "<FlowDocument/>";
        item.Tags = [.. SomeTags];
        item.Links = [new Link { Caption = "Bank", Target = "https://example.org" }];
        item.ArchivedDate = Archived;
        item.LastModifiedDate = Modified;
        var before = item.Clone();

        var draft = ItemDraft.From(item) with
        {
            Title = "Pay the rent",
            Description = "",
            Priority = Priority.Highest,
            Deadline = new DateOnly(2026, 12, 1),
            Reminder = new ReminderDraft(new DateOnly(2026, 11, 25), 3),
        };
        draft.ApplyTo(item);

        Assert.AreEqual("Pay the rent", item.Title);
        Assert.AreEqual("", item.Description);
        Assert.AreEqual(Priority.Highest, item.Priority);
        Assert.AreEqual(new DateOnly(2026, 12, 1), item.Deadline);
        Assert.AreEqual(new DateOnly(2026, 11, 25), item.Reminder!.Date);
        Assert.AreEqual(3, item.Reminder.IntervalDays);
        Assert.AreEqual(before.Id, item.Id);
        Assert.AreEqual(ItemStatus.Scheduled, item.Status);
        Assert.AreEqual(before.Contents, item.Contents);
        CollectionAssert.AreEqual(before.Tags, item.Tags);
        Assert.AreEqual(1, item.Links.Count);
        Assert.AreEqual("Bank", item.Links[0].Caption);
        Assert.AreEqual(Created, item.CreatedDate);
        Assert.AreEqual(Modified, item.LastModifiedDate);
        Assert.AreEqual(Archived, item.ArchivedDate);
    }

    [TestMethod, TestCategory("Unit")]
    public void From_MapsAReminderAndItsAbsence()
    {
        var item = Item.Create("Pay rent", "", Created);
        Assert.IsNull(ItemDraft.From(item).Reminder);

        item.Reminder = new Reminder { Date = Created, IntervalDays = null };
        Assert.AreEqual(new ReminderDraft(Created, null), ItemDraft.From(item).Reminder);
    }

    [TestMethod, TestCategory("Unit")]
    public void SingleLine_TurnsEachRunOfLineBreaksIntoOneSpace()
    {
        Assert.AreEqual("a b c", ItemDraft.SingleLine("a\r\nb\n\nc"));
        Assert.AreEqual("untouched  text", ItemDraft.SingleLine("untouched  text"));
        Assert.AreEqual("", ItemDraft.SingleLine(""));
    }

    [TestMethod, TestCategory("Unit")]
    public void Normalized_AppliesTheSingleLineRuleToTitleAndDescription()
    {
        var normalized = (Baseline() with { Title = "one\ntwo", Description = "x\r\ny" }).Normalized();

        Assert.AreEqual("one two", normalized.Title);
        Assert.AreEqual("x y", normalized.Description);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("", false)]
    [DataRow("   ", false)]
    [DataRow("\t\r\n", false)]
    [DataRow("x", true)]
    [DataRow("  x  ", true)]
    public void IsTitleValid_IsFalseForBlankAndWhitespace(string title, bool expected) =>
        Assert.AreEqual(expected, (Baseline() with { Title = title }).IsTitleValid);

    [TestMethod, TestCategory("Unit")]
    public void TitleRequiredMessage_IsTheSpecSentence() =>
        Assert.AreEqual("A title is required to save.", ItemDraft.TitleRequiredMessage);
}
