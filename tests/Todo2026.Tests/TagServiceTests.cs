using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Tags;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class TagServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] SortedNames = ["alpha", "Beta", "zeta"];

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
}
