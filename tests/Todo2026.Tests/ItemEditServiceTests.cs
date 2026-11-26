using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class ItemEditServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] WorkHomeUrgent = ["work", "Home", "urgent"];
    private static readonly string[] DocsWebDocs = ["Docs", "Web", "Docs"];

    private static string Ordering(BacklogFixture fixture) =>
        StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder);

    [TestMethod, TestCategory("Unit")]
    public void Save_WritesTheDraftFields_SetsLastModifiedDate_AndKeepsTheRest()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var target = seeded[1];
        var orderingBefore = Ordering(fixture);
        var saveDay = Today.AddDays(3);
        fixture.Time.SetDate(saveDay);
        var draft = new ItemDraft(
            "second",
            "about the second",
            Priority.High,
            new DateOnly(2026, 12, 24),
            new ReminderDraft(new DateOnly(2026, 11, 20), 7));

        var saved = fixture.EditService.Save(target.Id, draft);

        var stored = fixture.Items.FindById(target.Id)!;
        Assert.AreEqual("second", stored.Title);
        Assert.AreEqual("about the second", stored.Description);
        Assert.AreEqual(Priority.High, stored.Priority);
        Assert.AreEqual(new DateOnly(2026, 12, 24), stored.Deadline);
        Assert.AreEqual(new DateOnly(2026, 11, 20), stored.Reminder!.Date);
        Assert.AreEqual(7, stored.Reminder.IntervalDays);
        Assert.AreEqual(saveDay, stored.LastModifiedDate);
        Assert.AreEqual(ItemStatus.Open, stored.Status);
        Assert.AreEqual(Today, stored.CreatedDate);
        Assert.IsNull(stored.ArchivedDate);
        Assert.AreEqual(saveDay, saved.LastModifiedDate);
        Assert.AreEqual(orderingBefore, Ordering(fixture), "Saving never reorders the BACKLOG");
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_EmptiesTheSessionHistory_AfterTheCommit()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        fixture.Service.ToggleStatus(seeded[0].Id);
        fixture.Service.ToggleStatus(seeded[1].Id);
        fixture.History.Undo();
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(1, fixture.History.RedoCount);

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Title = "renamed" });

        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void SavingAnEqualDraft_WritesNothing_AndKeepsTheHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        fixture.Service.ToggleStatus(seeded[0].Id);
        var before = fixture.StoreSnapshot();
        fixture.Time.SetDate(Today.AddDays(5));

        var saved = fixture.EditService.Save(seeded[1].Id, ItemDraft.From(fixture.Items.FindById(seeded[1].Id)!));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(Today, saved.LastModifiedDate);
        Assert.AreEqual(Today, fixture.Items.FindById(seeded[1].Id)!.LastModifiedDate);
        Assert.AreEqual(1, fixture.History.UndoCount);
    }

    // Pitfall 10, D-24: the staged deletions are part of the draft but not of the record, so a draft that differs from the stored
    // ITEM only by them writes nothing (LastModifiedDate kept, the session history kept). The files are plan 05-09's business, and
    // this service never deletes one (D-26).
    [TestMethod, TestCategory("Unit")]
    public void SavingADraftThatDiffersOnlyByStagedDeletions_WritesNothing_AndKeepsTheHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var item = fixture.Items.FindById(seeded[1].Id)!;
        item.Links = [new Link { Caption = "Mail", Target = @"Files\2026\11\a.eml" }];
        fixture.Items.Update(item);
        fixture.Service.ToggleStatus(seeded[0].Id);
        var before = fixture.StoreSnapshot();
        fixture.Time.SetDate(Today.AddDays(5));
        var stored = ItemDraft.From(fixture.Items.FindById(seeded[1].Id)!);
        var staged = stored with { StagedDeletions = StagedDeletions.Empty.Add(@"Files\2026\11\a.eml") };
        Assert.AreNotEqual(stored, staged);

        var saved = fixture.EditService.Save(seeded[1].Id, staged);

        Assert.AreEqual(before, fixture.StoreSnapshot(), "no record is written");
        Assert.AreEqual(Today, saved.LastModifiedDate);
        Assert.AreEqual(Today, fixture.Items.FindById(seeded[1].Id)!.LastModifiedDate);
        Assert.AreEqual(1, fixture.History.UndoCount, "the session history is kept");
    }

    [TestMethod, TestCategory("Unit")]
    public void SavingTwice_WritesOnce()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        var draft = ItemDraft.From(seeded[0]) with { Priority = Priority.Low };
        fixture.Time.SetDate(Today.AddDays(1));
        fixture.EditService.Save(seeded[0].Id, draft);
        var afterFirst = fixture.StoreSnapshot();
        fixture.Time.SetDate(Today.AddDays(2));

        fixture.EditService.Save(seeded[0].Id, draft);

        Assert.AreEqual(afterFirst, fixture.StoreSnapshot());
        Assert.AreEqual(Today.AddDays(1), fixture.Items.FindById(seeded[0].Id)!.LastModifiedDate);
    }

    [TestMethod, TestCategory("Unit")]
    public void BlankTitle_IsRejected_AndNothingIsWritten()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.Service.ToggleStatus(seeded[0].Id);
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<ArgumentException>(() =>
            fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Title = "   " }));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void WhitespaceDescription_IsSavedAsGiven()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Description = "   " });
        Assert.AreEqual("   ", fixture.Items.FindById(seeded[0].Id)!.Description);

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Description = "" });
        Assert.AreEqual("", fixture.Items.FindById(seeded[0].Id)!.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedSave_RollsBack_AndKeepsTheSessionHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        fixture.Service.ToggleStatus(seeded[0].Id);
        Assert.IsTrue(fixture.Items.Delete(seeded[1].Id), "the ITEM is removed behind the service");
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            fixture.EditService.Save(seeded[1].Id, ItemDraft.From(seeded[1]) with { Title = "renamed" }));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void LineBreaks_BecomeSpacesAtSave()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Title = "first\r\nsecond", Description = "a\n\nb" });

        var stored = fixture.Items.FindById(seeded[0].Id)!;
        Assert.AreEqual("first second", stored.Title);
        Assert.AreEqual("a b", stored.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void DefaultOrder_AfterSave_AppliesTheSavedPriority()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two");
        var orderingBefore = Ordering(fixture);

        fixture.EditService.Save(seeded[1].Id, ItemDraft.From(seeded[1]) with { Priority = Priority.Highest });

        Assert.AreEqual(orderingBefore, Ordering(fixture), "Save does not reorder");
        CollectionAssert.AreEqual(
            new[] { seeded[0].Id, seeded[1].Id },
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());

        Assert.IsTrue(fixture.Service.ApplyDefaultOrder());

        CollectionAssert.AreEqual(
            new[] { seeded[1].Id, seeded[0].Id },
            fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(0)]
    [DataRow(-5)]
    public void ReminderWithIntervalZero_IsRejected_AndNothingIsWritten(int interval)
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.Service.ToggleStatus(seeded[0].Id);
        var before = fixture.StoreSnapshot();
        var draft = ItemDraft.From(seeded[0]) with { Reminder = new ReminderDraft(Today.AddDays(1), interval) };

        Assert.ThrowsExactly<ArgumentException>(() => fixture.EditService.Save(seeded[0].Id, draft));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
    }

    // entity-model 2.1 Tags "No duplicates" and TagRules (ASVS V5, T-4-31): checked in Core before the transaction, so a view bug
    // cannot persist them; nothing is written and the session history is kept.
    [TestMethod, TestCategory("Unit")]
    [DataRow("work", "WORK")]
    [DataRow("Work", "work")]
    public void TagsThatRepeatATagIgnoringCase_AreRejected_AndNothingIsWritten(string first, string second)
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.Service.ToggleStatus(seeded[0].Id);
        var before = fixture.StoreSnapshot();
        var draft = ItemDraft.From(seeded[0]) with { Tags = TagList.From([first, second]) };

        var failure = Assert.ThrowsExactly<ArgumentException>(() => fixture.EditService.Save(seeded[0].Id, draft));

        StringAssert.Contains(failure.Message, "An ITEM cannot carry the same TAG twice.");
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("has space")]
    [DataRow("")]
    [DataRow("ab\u0001c")]
    public void ATagNameThatFailsTagRules_IsRejected_AndNothingIsWritten(string name)
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        var before = fixture.StoreSnapshot();
        var draft = ItemDraft.From(seeded[0]) with { Tags = TagList.From(["fine", name]) };

        var failure = Assert.ThrowsExactly<ArgumentException>(() => fixture.EditService.Save(seeded[0].Id, draft));

        StringAssert.Contains(failure.Message, Todo2026.Core.Tags.TagRules.NameError(name)!);
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void ATagNameOverTheLimit_IsRejected_AndNothingIsWritten()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        var before = fixture.StoreSnapshot();
        var draft = ItemDraft.From(seeded[0]) with { Tags = TagList.From([new string('a', Todo2026.Core.Tags.TagRules.MaxNameLength + 1)]) };

        Assert.ThrowsExactly<ArgumentException>(() => fixture.EditService.Save(seeded[0].Id, draft));

        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    // D-14, T-5-09: every LINK needs a caption and a target with a visible character, checked in Core before the transaction, so
    // a view bug cannot persist one; nothing is written and the session history is kept.
    [TestMethod, TestCategory("Unit")]
    [DataRow("", "https://example.com", "Enter a caption.")]
    [DataRow("   ", "https://example.com", "Enter a caption.")]
    [DataRow("Docs", "", "Enter a target.")]
    [DataRow("Docs", " \t ", "Enter a target.")]
    public void ALinkWithABlankCaptionOrTarget_IsRejected_AndNothingIsWritten(string caption, string target, string message)
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.Service.ToggleStatus(seeded[0].Id);
        var before = fixture.StoreSnapshot();
        var draft = ItemDraft.From(seeded[0]) with
        {
            Links = LinkList.From([new LinkDraft("Fine", @"C:\fine.txt"), new LinkDraft(caption, target)]),
        };

        var failure = Assert.ThrowsExactly<ArgumentException>(() => fixture.EditService.Save(seeded[0].Id, draft));

        StringAssert.Contains(failure.Message, message);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
    }

    // ITEM-11, ITEM-19: duplicates are allowed and stored in order; an empty Links list is valid. Targets are stored verbatim.
    [TestMethod, TestCategory("Unit")]
    public void DuplicateLinks_AreStoredInOrder_AndAnEmptyListIsValid()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        var docs = new LinkDraft("Docs", @"  C:\My Docs\a b.docx");
        var web = new LinkDraft("Web", "https://example.com/a?b=1#c");

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Links = LinkList.From([docs, web, docs]) });
        var stored = fixture.Items.FindById(seeded[0].Id)!;
        CollectionAssert.AreEqual(DocsWebDocs, stored.Links.Select(link => link.Caption).ToArray());
        Assert.AreEqual(@"  C:\My Docs\a b.docx", stored.Links[0].Target, "the target is stored verbatim");
        Assert.AreEqual(LinkList.From([docs, web, docs]), ItemDraft.From(stored).Links);

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(stored) with { Links = LinkList.Empty });
        Assert.AreEqual(0, fixture.Items.FindById(seeded[0].Id)!.Links.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void DistinctValidTags_AreStoredInOrder_AndAnEmptyListIsValid()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Tags = TagList.From(["work", "Home", "urgent"]) });
        CollectionAssert.AreEqual(WorkHomeUrgent, fixture.Items.FindById(seeded[0].Id)!.Tags);

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Tags = TagList.Empty });
        Assert.AreEqual(0, fixture.Items.FindById(seeded[0].Id)!.Tags.Count);
    }

    // Contents (D-15, 04-SECURITY R-4): Save holds a CHANGED Contents to the same allowlist ContentsCodec runs before every parse,
    // so a second writer (an import) cannot persist a document the XAML parser should never see.
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly string HostileContents =
        $"<FlowDocument xmlns=\"{Presentation}\"><Paragraph><Run Foreground=\"ContextColor http://example.invalid/p.icc 1,0,0,0\">x</Run></Paragraph></FlowDocument>";

    private static readonly string AllowedContents =
        $"<FlowDocument xmlns=\"{Presentation}\"><Paragraph><Run FontWeight=\"Bold\">x</Run></Paragraph></FlowDocument>";

    [TestMethod, TestCategory("Unit")]
    public void Save_RejectsChangedContentsTheAllowlistRefuses_AndWritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.Service.ToggleStatus(seeded[0].Id);
        var before = fixture.StoreSnapshot();
        var draft = ItemDraft.From(seeded[0]) with { Contents = HostileContents };

        var failure = Assert.ThrowsExactly<ArgumentException>(() => fixture.EditService.Save(seeded[0].Id, draft));

        StringAssert.StartsWith(failure.Message, "The Contents cannot be saved: The value of 'Foreground' on 'Run' is not a colour.");
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount, "a refused Save keeps the session history");
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_AcceptsEmptyContents()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Contents = AllowedContents });
        Assert.AreEqual(AllowedContents, fixture.Items.FindById(seeded[0].Id)!.Contents, "an allowed document is stored as it is");

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(fixture.Items.FindById(seeded[0].Id)!) with { Contents = "" });

        Assert.AreEqual("", fixture.Items.FindById(seeded[0].Id)!.Contents);
    }

    // The T-4-04 fallback: an ITEM whose stored Contents cannot be shown keeps them untouched until the USER edits them, so a
    // Save that changes only the Title writes the stored string back as it is and is never refused for it.
    [TestMethod, TestCategory("Unit")]
    public void Save_WritesBackUnchangedStoredContents_EvenWhenTheyFailTheAllowlist()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        var stored = fixture.Items.FindById(seeded[0].Id)!;
        stored.Contents = HostileContents;
        Assert.IsTrue(fixture.Items.Update(stored), "the hostile string is seeded straight into the repository");

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(stored) with { Title = "renamed" });

        var after = fixture.Items.FindById(seeded[0].Id)!;
        Assert.AreEqual("renamed", after.Title);
        Assert.AreEqual(HostileContents, after.Contents);
    }

    [TestMethod, TestCategory("Unit")]
    public void ReminderAndDeadline_AreIndependent()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one");
        var deadline = new DateOnly(2026, 12, 24);
        var reminder = new ReminderDraft(new DateOnly(2026, 12, 1), 7);
        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(seeded[0]) with { Deadline = deadline });

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(fixture.Items.FindById(seeded[0].Id)!) with { Reminder = reminder });

        var stored = fixture.Items.FindById(seeded[0].Id)!;
        Assert.AreEqual(deadline, stored.Deadline, "a Reminder change leaves the Deadline as it was");
        Assert.AreEqual(reminder.Date, stored.Reminder!.Date);

        fixture.EditService.Save(seeded[0].Id, ItemDraft.From(stored) with { Deadline = null });

        stored = fixture.Items.FindById(seeded[0].Id)!;
        Assert.IsNull(stored.Deadline);
        Assert.AreEqual(reminder.Date, stored.Reminder!.Date, "a Deadline change leaves the Reminder as it was");
        Assert.AreEqual(7, stored.Reminder.IntervalDays);
    }
}
