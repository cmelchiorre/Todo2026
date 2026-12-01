using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class TagServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] SortedNames = ["alpha", "Beta", "zeta"];
    private static readonly string[] HomeJobUrgent = ["home", "job", "urgent"];
    private static readonly string[] HomeWorkUrgent = ["home", "work", "urgent"];
    private static readonly string[] HomeCapWorkUrgent = ["home", "Work", "urgent"];
    private static readonly string[] JobOnly = ["job"];
    private static readonly string[] WorkOnly = ["work"];
    private static readonly string[] CapWorkOnly = ["Work"];
    private static readonly string[] HomeUrgent = ["home", "urgent"];

    // ---- Create or recolor (SETT-05) ----

    [TestMethod, TestCategory("Unit")]
    public void CreateOrRecolor_NewName_StoresTheTagWithANormalizedColor()
    {
        using var fixture = BacklogFixture.Create(Today);

        var result = fixture.TagService.CreateOrRecolor("work", "#e3ebfb");

        Assert.AreEqual(TagWriteResult.Created, result);
        var stored = fixture.Tags.GetAll().Single();
        Assert.AreEqual("work", stored.Name);
        Assert.AreEqual("work", stored.NameKey);
        Assert.AreEqual("#E3EBFB", stored.Color);
    }

    [TestMethod, TestCategory("Unit")]
    public void CreateOrRecolor_NewName_PushesOneStepWithTheConfirmationMetadata()
    {
        using var fixture = BacklogFixture.Create(Today);

        fixture.TagService.CreateOrRecolor("work", "#E3EBFB");

        Assert.AreEqual(1, fixture.History.UndoCount);
        var step = fixture.History.NextUndo!;
        Assert.AreEqual("Create TAG 'work'", step.Description);
        Assert.AreEqual(SessionPage.Settings, step.OriginPage);
        Assert.AreEqual(new RemovedEntity(RemovedEntityKind.Tag, "work"), step.UndoRemoves);
        Assert.IsNull(step.RedoRemoves);
    }

    [TestMethod, TestCategory("Unit")]
    public void CreateOrRecolor_UndoRemovesTheTag_RedoInsertsItAgainWithTheSameId()
    {
        using var fixture = BacklogFixture.Create(Today);
        var before = fixture.StoreSnapshot();
        fixture.TagService.CreateOrRecolor("work", "#E3EBFB");
        var created = fixture.Tags.GetAll().Single();
        var after = fixture.StoreSnapshot();

        Assert.IsTrue(fixture.History.Undo());

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.Tags.GetAll().Count);

        Assert.IsTrue(fixture.History.Redo());

        Assert.AreEqual(after, fixture.StoreSnapshot());
        Assert.AreEqual(created.Id, fixture.Tags.GetAll().Single().Id);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(" Work")]
    [DataRow("a b")]
    [DataRow("")]
    public void CreateOrRecolor_InvalidName_IsRejectedBeforeAnyWrite(string name)
    {
        using var fixture = BacklogFixture.Create(Today);
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<ArgumentException>(() => fixture.TagService.CreateOrRecolor(name, "#E3EBFB"));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("E3EBFB")]
    [DataRow("#GGGGGG")]
    [DataRow("")]
    public void CreateOrRecolor_InvalidColor_IsRejectedBeforeAnyWrite(string color)
    {
        using var fixture = BacklogFixture.Create(Today);
        var before = fixture.StoreSnapshot();

        var error = Assert.ThrowsExactly<ArgumentException>(() => fixture.TagService.CreateOrRecolor("work", color));

        StringAssert.Contains(error.Message, TagRules.ColorFormat);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void CreateOrRecolor_ExistingNameSameColor_WritesNothingAndPushesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        var before = fixture.StoreSnapshot();

        var result = fixture.TagService.CreateOrRecolor("WORK", "#E3EBFB");

        Assert.AreEqual(TagWriteResult.Unchanged, result);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void CreateOrRecolor_ExistingNameOtherColor_RecolorsKeepingTheName()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.SeedTag("work", "#E3EBFB");

        var result = fixture.TagService.CreateOrRecolor("WORK", "#FDE8DC");

        Assert.AreEqual(TagWriteResult.Recolored, result);
        var stored = fixture.Tags.GetAll().Single();
        Assert.AreEqual(seeded.Id, stored.Id);
        Assert.AreEqual("work", stored.Name);
        Assert.AreEqual("#FDE8DC", stored.Color);
        var step = fixture.History.NextUndo!;
        Assert.AreEqual("Edit TAG 'work'", step.Description);
        Assert.AreEqual(SessionPage.Settings, step.OriginPage);
        Assert.IsNull(step.UndoRemoves);
        Assert.IsNull(step.RedoRemoves);

        fixture.History.Undo();

        Assert.AreEqual("#E3EBFB", fixture.Tags.GetAll().Single().Color);
    }

    [TestMethod, TestCategory("Unit")]
    public void StepName_CutsALongTagNameLikeEveryOtherStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var name = new string('x', 60);

        fixture.TagService.CreateOrRecolor(name, "#E3EBFB");

        var step = fixture.History.NextUndo!;
        Assert.AreEqual("Create TAG '" + new string('x', 39) + "…'", step.Description);
        Assert.AreEqual(new string('x', 39) + "…", step.UndoRemoves!.Name);
        Assert.AreEqual(name, fixture.Tags.GetAll().Single().Name);
    }

    // ---- Queries ----

    [TestMethod, TestCategory("Unit")]
    public void GetAllSorted_OrdersIgnoringCase()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("zeta", "#E3EBFB");
        fixture.SeedTag("Beta", "#E3EBFB");
        fixture.SeedTag("alpha", "#E3EBFB");

        CollectionAssert.AreEqual(
            SortedNames,
            fixture.TagService.GetAllSorted().Select(tag => tag.Name).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void FindAndIsNameTaken_IgnoreCase_AndCanExcludeOneTag()
    {
        using var fixture = BacklogFixture.Create(Today);
        var work = fixture.SeedTag("work", "#E3EBFB");

        Assert.AreEqual(work.Id, fixture.TagService.Find("WORK")!.Id);
        Assert.IsNull(fixture.TagService.Find("home"));
        Assert.IsTrue(fixture.TagService.IsNameTaken("Work", null));
        Assert.IsFalse(fixture.TagService.IsNameTaken("Work", work.Id));
        Assert.IsFalse(fixture.TagService.IsNameTaken("home", null));
    }

    // ---- Ensure a TAG for an ITEM (Add TAG to ITEM, ITEM-03) ----

    [TestMethod, TestCategory("Unit")]
    public void EnsureForItem_OfAnExistingName_ReturnsThatTag_IgnoringCase_AndInsertsNothing()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(3));
        var work = fixture.SeedTag("Work", "#E3EBFB");
        var before = fixture.StoreSnapshot();

        var found = fixture.TagService.EnsureForItem("work");

        Assert.AreEqual(work.Id, found.Id);
        Assert.AreEqual("Work", found.Name, "the TAG keeps its own spelling");
        Assert.AreEqual("#E3EBFB", found.Color);
        Assert.AreEqual(1, fixture.Tags.GetAll().Count);
        Assert.AreEqual(before, fixture.StoreSnapshot(), "nothing is written");
        Assert.AreEqual(0, fixture.History.UndoCount, "no session step");
    }

    [TestMethod, TestCategory("Unit")]
    public void EnsureForItem_OfANewName_InsertsOneTagWithAnUnusedPaletteColor()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(3));
        var used = TagColors.Palette.Take(3).ToList();
        for (var i = 0; i < used.Count; i++)
        {
            fixture.SeedTag("seed" + i, used[i]);
        }

        var created = fixture.TagService.EnsureForItem("errands");

        Assert.AreEqual("errands", created.Name);
        CollectionAssert.Contains(TagColors.Palette.ToList(), created.Color, "a palette color");
        CollectionAssert.DoesNotContain(used, created.Color, "no other TAG uses it");
        Assert.AreEqual(4, fixture.Tags.GetAll().Count);
        var stored = fixture.Tags.FindByName("errands") ?? throw new AssertFailedException("The TAG was not stored.");
        Assert.AreEqual(created.Id, stored.Id);
        Assert.AreEqual(created.Color, stored.Color);
    }

    [TestMethod, TestCategory("Unit")]
    public void EnsureForItem_PushesNoSessionStep_EvenWhenItCreatesTheTag()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(3));
        fixture.Service.ToggleStatus(fixture.Seed("one")[0].Id);
        var steps = fixture.History.UndoCount;

        fixture.TagService.EnsureForItem("errands");
        fixture.TagService.EnsureForItem("errands");

        Assert.AreEqual(steps, fixture.History.UndoCount);
        Assert.IsFalse(fixture.History.CanRedo);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("two words")]
    [DataRow("ab\u0001c")]
    public void EnsureForItem_OfAnInvalidName_Throws_AndWritesNothing(string name)
    {
        using var fixture = BacklogFixture.Create(Today, new Random(3));
        fixture.SeedTag("Work", "#E3EBFB");
        var before = fixture.StoreSnapshot();

        var failure = Assert.ThrowsExactly<ArgumentException>(() => fixture.TagService.EnsureForItem(name));

        StringAssert.Contains(failure.Message, TagRules.NameError(name)!);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void EnsureForItem_OfANameOverTheLimit_Throws()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(3));

        Assert.ThrowsExactly<ArgumentException>(() => fixture.TagService.EnsureForItem(new string('a', TagRules.MaxNameLength + 1)));

        Assert.AreEqual(0, fixture.Tags.GetAll().Count);
    }

    // ---- Invisible characters in a new name (D-30, IN-02) and stored names (RESEARCH Pitfall 11) ----

    private const string Invisible = "a\u200Bb";
    private static readonly string[] InvisibleOnly = [Invisible];

    [TestMethod, TestCategory("Unit")]
    public void CreateOrRecolor_ANameWithAnInvisibleCharacter_IsRejectedBeforeAnyWrite()
    {
        using var fixture = BacklogFixture.Create(Today);
        var before = fixture.StoreSnapshot();

        var error = Assert.ThrowsExactly<ArgumentException>(() => fixture.TagService.CreateOrRecolor(Invisible, "#E3EBFB"));

        StringAssert.Contains(error.Message, TagRules.NoInvisibleCharacters);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void EnsureForItem_OfANameWithAnInvisibleCharacter_Throws_AndCreatesNoTag()
    {
        using var fixture = BacklogFixture.Create(Today, new Random(3));
        var before = fixture.StoreSnapshot();

        var error = Assert.ThrowsExactly<ArgumentException>(() => fixture.TagService.EnsureForItem("ab\u202E"));

        StringAssert.Contains(error.Message, TagRules.NoInvisibleCharacters);
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_AStoredNameWithAnInvisibleCharacter_CanBeRecoloredUnderTheSameName()
    {
        using var fixture = BacklogFixture.Create(Today);
        var stored = fixture.SeedTag(Invisible, "#E3EBFB");

        Assert.IsTrue(fixture.TagService.Edit(stored.Id, Invisible, "#E1F3E6"));

        var edited = fixture.Tags.FindById(stored.Id)!;
        Assert.AreEqual(Invisible, edited.Name);
        Assert.AreEqual("#E1F3E6", edited.Color);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_RenamingToANameWithAnInvisibleCharacter_IsRejected_ARenameWithoutOneIsAllowed()
    {
        using var fixture = BacklogFixture.Create(Today);
        var stored = fixture.SeedTag(Invisible, "#E3EBFB");
        var before = fixture.StoreSnapshot();

        var error = Assert.ThrowsExactly<ArgumentException>(() => fixture.TagService.Edit(stored.Id, "c\u200Bd", "#E3EBFB"));

        StringAssert.Contains(error.Message, TagRules.NoInvisibleCharacters);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);

        Assert.IsTrue(fixture.TagService.Edit(stored.Id, "ab", "#E3EBFB"), "the USER can rename it to a visible name");
        Assert.AreEqual("ab", fixture.Tags.FindById(stored.Id)!.Name);
    }

    // ARCH-03 compatibility: an ARCHIVED ITEM may carry a name stored before the rule; Reopen re-creates its TAG as stored.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_OfAnItemCarryingAStoredNameWithAnInvisibleCharacter_RecreatesThatTag()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today);
        item.Tags = [Invisible];
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = Today;
        fixture.Items.Insert(item);

        fixture.ArchiveService.Reopen(item.Id);

        Assert.AreEqual(Invisible, fixture.Tags.FindByName(Invisible)?.Name);
        CollectionAssert.AreEqual(InvisibleOnly, fixture.Items.FindById(item.Id)!.Tags);
    }

    // ---- Edit TAG (SETT-06) ----

    [TestMethod, TestCategory("Unit")]
    public void Edit_RenameAndRecolor_ReachesOpenAndScheduledItemsAtTheSamePosition_NothingElseChanges()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);

        var changed = fixture.TagService.Edit(scenario.Work.Id, "job", "#E1F3E6");

        Assert.IsTrue(changed);
        var tag = fixture.Tags.GetAll().Single(candidate => candidate.Id == scenario.Work.Id);
        Assert.AreEqual("job", tag.Name);
        Assert.AreEqual("job", tag.NameKey);
        Assert.AreEqual("#E1F3E6", tag.Color);
        CollectionAssert.AreEqual(HomeJobUrgent, fixture.Items.FindById(scenario.P.Id)!.Tags.ToArray());
        CollectionAssert.AreEqual(JobOnly, fixture.Items.FindById(scenario.Q.Id)!.Tags.ToArray());
        CollectionAssert.AreEqual(WorkOnly, fixture.Items.FindById(scenario.R.Id)!.Tags.ToArray());
        Assert.AreEqual(0, fixture.Items.FindById(scenario.S.Id)!.Tags.Count);
        scenario.AssertDatesAndOrderingUnchanged(fixture);

        var step = fixture.History.NextUndo!;
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual("Edit TAG 'job'", step.Description);
        Assert.AreEqual(SessionPage.Settings, step.OriginPage);
        Assert.IsNull(step.UndoRemoves);
        Assert.IsNull(step.RedoRemoves);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_UndoAndRedo_RestoreAndReapplyExactly_AndNeverTouchArchivedItems()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);
        var before = fixture.StoreSnapshot();
        fixture.TagService.Edit(scenario.Work.Id, "job", "#E1F3E6");
        var after = fixture.StoreSnapshot();

        Assert.IsTrue(fixture.History.Undo());

        Assert.AreEqual(before, fixture.StoreSnapshot());
        CollectionAssert.AreEqual(HomeWorkUrgent, fixture.Items.FindById(scenario.P.Id)!.Tags.ToArray());
        CollectionAssert.AreEqual(CapWorkOnly, fixture.Items.FindById(scenario.Q.Id)!.Tags.ToArray());
        scenario.AssertDatesAndOrderingUnchanged(fixture);

        Assert.IsTrue(fixture.History.Redo());

        Assert.AreEqual(after, fixture.StoreSnapshot());
        CollectionAssert.AreEqual(WorkOnly, fixture.Items.FindById(scenario.R.Id)!.Tags.ToArray());
        scenario.AssertDatesAndOrderingUnchanged(fixture);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_RecolorOnly_LeavesEveryItemAlone()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);
        var itemsBefore = StoreHelpers.Snapshot(fixture.Database, StoreCollections.Items);

        Assert.IsTrue(fixture.TagService.Edit(scenario.Work.Id, "work", "#E1F3E6"));

        Assert.AreEqual("#E1F3E6", fixture.Tags.FindById(scenario.Work.Id)!.Color);
        Assert.AreEqual(itemsBefore, StoreHelpers.Snapshot(fixture.Database, StoreCollections.Items));
        Assert.AreEqual("Edit TAG 'work'", fixture.History.NextUndo!.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_CaseOnlyRename_IsAllowedAndPropagates()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);

        Assert.IsTrue(fixture.TagService.Edit(scenario.Work.Id, "Work", scenario.Work.Color));

        Assert.AreEqual("Work", fixture.Tags.FindById(scenario.Work.Id)!.Name);
        CollectionAssert.AreEqual(HomeCapWorkUrgent, fixture.Items.FindById(scenario.P.Id)!.Tags.ToArray());
        CollectionAssert.AreEqual(CapWorkOnly, fixture.Items.FindById(scenario.Q.Id)!.Tags.ToArray());
        CollectionAssert.AreEqual(WorkOnly, fixture.Items.FindById(scenario.R.Id)!.Tags.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_NameUsedByAnotherTag_IsRejectedAndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);
        var before = fixture.StoreSnapshot();

        var error = Assert.ThrowsExactly<ArgumentException>(() => fixture.TagService.Edit(scenario.Work.Id, "HOME", "#E1F3E6"));

        StringAssert.Contains(error.Message, TagRules.NameTaken);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_SameNameAndColor_WritesNothingAndPushesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);
        var before = fixture.StoreSnapshot();

        Assert.IsFalse(fixture.TagService.Edit(scenario.Work.Id, "work", " #e3ebfb "));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("a b", "#E1F3E6")]
    [DataRow("", "#E1F3E6")]
    [DataRow("job", "E1F3E6")]
    public void Edit_InvalidInput_IsRejectedBeforeAnyWrite(string name, string color)
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<ArgumentException>(() => fixture.TagService.Edit(scenario.Work.Id, name, color));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_MissingTag_Throws_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.TagService.Edit(Guid.CreateVersion7(), "job", "#E1F3E6"));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_UndoAfterAnItemWasChangedOutsideTheHistory_FailsAndRollsBack()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);
        fixture.TagService.Edit(scenario.Work.Id, "job", "#E1F3E6");
        var stored = fixture.Items.FindById(scenario.P.Id)!;
        stored.Tags.Add("extra");
        fixture.Items.Update(stored);
        var beforeUndo = fixture.StoreSnapshot();
        var step = fixture.History.NextUndo;

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.History.Undo());

        Assert.AreEqual(beforeUndo, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreSame(step, fixture.History.NextUndo);
    }

    // ---- Delete TAG (SETT-07) ----

    [TestMethod, TestCategory("Unit")]
    public void CountActiveCarriers_CountsOpenAndScheduledItemsIgnoringCase_NotArchived()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);

        Assert.AreEqual(2, fixture.TagService.CountActiveCarriers(scenario.Work.Id));
        Assert.AreEqual(1, fixture.TagService.CountActiveCarriers(fixture.TagService.Find("home")!.Id));
        Assert.AreEqual(0, fixture.TagService.CountActiveCarriers(Guid.CreateVersion7()));
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_RemovesTheTagFromTheSetAndFromActiveItems_ArchivedAndDatesStay()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);

        fixture.TagService.Delete(scenario.Work.Id);

        Assert.IsNull(fixture.Tags.FindById(scenario.Work.Id));
        Assert.AreEqual(2, fixture.Tags.GetAll().Count);
        CollectionAssert.AreEqual(HomeUrgent, fixture.Items.FindById(scenario.P.Id)!.Tags.ToArray());
        Assert.AreEqual(0, fixture.Items.FindById(scenario.Q.Id)!.Tags.Count);
        CollectionAssert.AreEqual(WorkOnly, fixture.Items.FindById(scenario.R.Id)!.Tags.ToArray());
        scenario.AssertDatesAndOrderingUnchanged(fixture);

        var step = fixture.History.NextUndo!;
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual("Delete TAG 'work'", step.Description);
        Assert.AreEqual(SessionPage.Settings, step.OriginPage);
        Assert.AreEqual(new RemovedEntity(RemovedEntityKind.Tag, "work"), step.RedoRemoves);
        Assert.IsNull(step.UndoRemoves);
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_UndoRestoresTheTagAndEachItemsTagsExactly_RedoDeletesAgain()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);
        var before = fixture.StoreSnapshot();
        fixture.TagService.Delete(scenario.Work.Id);
        var after = fixture.StoreSnapshot();

        Assert.IsTrue(fixture.History.Undo());

        Assert.AreEqual(before, fixture.StoreSnapshot());
        var restored = fixture.Tags.FindById(scenario.Work.Id)!;
        Assert.AreEqual("work", restored.Name);
        Assert.AreEqual("#E3EBFB", restored.Color);
        CollectionAssert.AreEqual(HomeWorkUrgent, fixture.Items.FindById(scenario.P.Id)!.Tags.ToArray());
        CollectionAssert.AreEqual(CapWorkOnly, fixture.Items.FindById(scenario.Q.Id)!.Tags.ToArray());
        scenario.AssertDatesAndOrderingUnchanged(fixture);

        Assert.IsTrue(fixture.History.Redo());

        Assert.AreEqual(after, fixture.StoreSnapshot());
        Assert.IsNull(fixture.Tags.FindById(scenario.Work.Id));
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_UndoAfterTheNameWasCreatedAgain_FailsGracefully_AndKeepsDataAndHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        var scenario = Scenario.Seed(fixture);
        fixture.TagService.Delete(scenario.Work.Id);
        fixture.SeedTag("WORK", "#FDE8DC");
        var beforeUndo = fixture.StoreSnapshot();
        var step = fixture.History.NextUndo;

        var error = Assert.ThrowsExactly<InvalidOperationException>(() => fixture.History.Undo());

        Assert.AreEqual("A TAG named 'work' exists again.", error.Message);
        Assert.AreEqual(beforeUndo, fixture.StoreSnapshot());
        Assert.AreEqual(1, fixture.History.UndoCount);
        Assert.AreEqual(0, fixture.History.RedoCount);
        Assert.AreSame(step, fixture.History.NextUndo);
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_OfATagNobodyCarries_WorksWithAnEmptyItemList()
    {
        using var fixture = BacklogFixture.Create(Today);
        var lonely = fixture.SeedTag("lonely", "#E3EBFB");
        var before = fixture.StoreSnapshot();

        fixture.TagService.Delete(lonely.Id);

        Assert.AreEqual(0, fixture.Tags.GetAll().Count);
        Assert.AreEqual("Delete TAG 'lonely'", fixture.History.NextUndo!.Description);

        fixture.History.Undo();

        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_MissingTag_Throws_AndPushesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var before = fixture.StoreSnapshot();

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.TagService.Delete(Guid.CreateVersion7()));

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    // P (OPEN) and Q (SCHEDULED) carry "work", R (ARCHIVED) too, S (OPEN) carries nothing; home and urgent exist too.
    private sealed class Scenario
    {
        private readonly Dictionary<Guid, DateOnly> _modified = [];
        private Guid[] _ordering = [];

        public Tag Work { get; private init; } = null!;

        public Item P { get; private init; } = null!;

        public Item Q { get; private init; } = null!;

        public Item R { get; private init; } = null!;

        public Item S { get; private init; } = null!;

        public static Scenario Seed(BacklogFixture fixture)
        {
            var work = fixture.SeedTag("work", "#E3EBFB");
            fixture.SeedTag("home", "#FDE8DC");
            fixture.SeedTag("urgent", "#FBE3E3");

            var p = Item.Create("P", "", Today.AddDays(-9));
            p.Tags = ["home", "work", "urgent"];
            p.LastModifiedDate = Today.AddDays(-5);
            var q = Item.Create("Q", "", Today.AddDays(-8));
            q.Tags = ["Work"];
            q.Status = ItemStatus.Scheduled;
            q.LastModifiedDate = Today.AddDays(-4);
            var r = Item.Create("R", "", Today.AddDays(-7));
            r.Tags = ["work"];
            r.Status = ItemStatus.Archived;
            r.ArchivedDate = Today.AddDays(-1);
            r.LastModifiedDate = Today.AddDays(-3);
            var s = Item.Create("S", "", Today.AddDays(-6));
            s.LastModifiedDate = Today.AddDays(-2);

            fixture.Seed(s, p, q);
            fixture.Items.Insert(r);

            var scenario = new Scenario { Work = work, P = p, Q = q, R = r, S = s };
            foreach (var item in new[] { p, q, r, s })
            {
                scenario._modified[item.Id] = item.LastModifiedDate;
            }

            scenario._ordering = [.. fixture.Backlog.GetCurrentOrdering()];
            return scenario;
        }

        public void AssertDatesAndOrderingUnchanged(BacklogFixture fixture)
        {
            foreach (var (id, date) in _modified)
            {
                Assert.AreEqual(date, fixture.Items.FindById(id)!.LastModifiedDate);
            }

            CollectionAssert.AreEqual(_ordering, fixture.Backlog.GetCurrentOrdering().ToArray());
        }
    }
}
