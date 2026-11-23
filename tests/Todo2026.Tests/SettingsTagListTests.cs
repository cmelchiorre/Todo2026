using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using LiteDB;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The TAG section of the SETTINGS PAGE: Show SETTINGS PAGE steps 4 and 4a, SETT-01. The view-model cases run over a real
// LiteDB store through BacklogFixture; one Wpf case hosts the view for the automation ids and the badge colors.
[TestClass]
public sealed class SettingsTagListTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);
    private static readonly string[] OnlyErrands = ["errands"];
    private static readonly string[] OnlyWork = ["work"];
    private static readonly string[] OnlyHome = ["home"];
    private static readonly string[] HomeThenWork = ["home", "work"];
    private static readonly string[] ErrandsBetween = ["admin", "errands", "work"];
    private static readonly string[] HomeThenJob = ["home", "job"];
    private static readonly string[] AlphabeticalNames = ["admin", "Home", "work"];
    private static readonly string[] AlphabeticalColors = ["#C9D6F5", "#2E3A6E", "#E3EBFB"];

    internal static StartupResult ReadyStartup() => new()
    {
        SettingsFilePath = "settings.json",
        StoredDataPath = "data",
        DataPath = "data",
        IsFirstRun = false,
        Status = StoreStatus.Ready,
        Notices = [],
    };

    // The page as the composition builds it when the store is ready.
    internal static SettingsPageViewModel NewPage(BacklogFixture fixture) =>
        new(ReadyStartup(), fixture.SessionHistory, fixture.Dialogs, fixture.Notifications, fixture.TagService);

    [TestMethod, TestCategory("Unit")]
    public void Tags_AreAlphabeticalIgnoringCase_EachWithIdNameAndColor()
    {
        using var fixture = BacklogFixture.Create(Today);
        var work = fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("Home", "#2E3A6E");
        fixture.SeedTag("admin", "#C9D6F5");

        using var page = NewPage(fixture);

        CollectionAssert.AreEqual(AlphabeticalNames, page.Tags.Select(tag => tag.Name).ToArray());
        var listed = page.Tags.Single(tag => tag.Name == "work");
        Assert.AreEqual(work.Id, listed.Id);
        Assert.AreEqual("#E3EBFB", listed.Color);
        Assert.IsTrue(page.HasTagList);
        Assert.IsTrue(page.HasTags);
        Assert.IsFalse(page.IsTagListEmpty);
    }

    [TestMethod, TestCategory("Unit")]
    public void WithoutAnyTag_TheListIsEmpty_ButTheSectionStaysAvailable()
    {
        using var fixture = BacklogFixture.Create(Today);

        using var page = NewPage(fixture);

        Assert.AreEqual(0, page.Tags.Count);
        Assert.IsTrue(page.IsTagListEmpty);
        Assert.IsFalse(page.HasTags);
        Assert.IsTrue(page.HasTagList);
    }

    [TestMethod, TestCategory("Unit")]
    public void WithoutATagService_TheStoreIsUnavailable_AndThereIsNoTagList()
    {
        using var fixture = BacklogFixture.Create(Today);
        var startup = new StartupResult
        {
            SettingsFilePath = "settings.json",
            StoredDataPath = "gone",
            DataPath = "gone",
            IsFirstRun = false,
            Status = StoreStatus.Unavailable,
            UnavailableCause = "The folder is not reachable.",
            Notices = [],
        };

        using var page = new SettingsPageViewModel(startup, fixture.SessionHistory, fixture.Dialogs, fixture.Notifications);

        Assert.IsFalse(page.HasTagList);
        Assert.AreEqual(0, page.Tags.Count);
        Assert.AreEqual("gone", page.DataPath);
        Assert.IsTrue(page.IsDataPathUnavailable);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoAndRedo_RefreshTheList_UntilThePageIsDisposed()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.TagService.CreateOrRecolor("errands", "#C9D6F5");
        var page = NewPage(fixture);
        CollectionAssert.AreEqual(OnlyErrands, page.Tags.Select(tag => tag.Name).ToArray());

        Assert.IsTrue(fixture.History.Undo());
        Assert.AreEqual(0, page.Tags.Count, "the undone TAG is gone without a new page");
        Assert.IsTrue(page.IsTagListEmpty);

        Assert.IsTrue(fixture.History.Redo());
        CollectionAssert.AreEqual(OnlyErrands, page.Tags.Select(tag => tag.Name).ToArray());

        page.Dispose();
        Assert.IsTrue(fixture.History.Undo());
        Assert.AreEqual(1, page.Tags.Count, "a disposed page no longer reacts to Undo");
    }

    [TestMethod, TestCategory("Wpf")]
    public void View_ShowsOneColoredBadgePerTag_InOrder()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("Home", "#2E3A6E");
        fixture.SeedTag("admin", "#C9D6F5");
        using var page = NewPage(fixture);

        WpfTestHost.Run(() =>
        {
            var window = WpfTestHost.Show(new SettingsPageView { DataContext = page });
            try
            {
                var names = AllWithId(window, "Settings.TagName").OfType<TextBlock>().ToList();

                CollectionAssert.AreEqual(AlphabeticalNames, names.Select(name => name.Text).ToArray());
                CollectionAssert.AreEqual(AlphabeticalNames, names.Select(AutomationProperties.GetName).ToArray());
                CollectionAssert.AreEqual(AlphabeticalColors, names.Select(AutomationProperties.GetItemStatus).ToArray());
                foreach (var name in names)
                {
                    var badge = FindAncestor<Border>(name);
                    var fill = (SolidColorBrush)badge.Background;
                    Assert.AreEqual((Color)ColorConverter.ConvertFromString(AutomationProperties.GetItemStatus(name)), fill.Color, "the badge carries the TAG color");
                }

                Assert.IsFalse(WpfTestHost.Exists(window, "Settings.TagsEmpty"), "the empty state is hidden while TAGs exist");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // UAT 04 (check 3): the pencil and the x take the badge text color, never the Button's own theme foreground (black) or a light disc.
    [TestMethod, TestCategory("Wpf")]
    public void View_BadgeButtons_TakeTheBadgeTextColor()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("Home", "#2E3A6E");
        using var page = NewPage(fixture);

        WpfTestHost.Run(() =>
        {
            var window = WpfTestHost.Show(new SettingsPageView { DataContext = page });
            try
            {
                var buttons = AllWithId(window, "Settings.EditTag").Concat(AllWithId(window, "Settings.DeleteTag")).OfType<Button>().ToList();

                Assert.AreEqual(4, buttons.Count, "an edit and a delete button per badge");
                foreach (var button in buttons)
                {
                    var badge = FindAncestor<Border>(button);
                    var badgeText = (SolidColorBrush)System.Windows.Documents.TextElement.GetForeground(badge);
                    var buttonText = (SolidColorBrush)button.Foreground;
                    Assert.AreEqual(badgeText.Color, buttonText.Color, $"{AutomationProperties.GetAutomationId(button)} takes the badge text color");
                }
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void View_WithNoTag_ShowsTheEmptyState()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        WpfTestHost.Run(() =>
        {
            var window = WpfTestHost.Show(new SettingsPageView { DataContext = page });
            try
            {
                Assert.IsTrue(WpfTestHost.Exists(window, "Settings.TagsEmpty"));
                Assert.AreEqual("No TAGs yet.", WpfTestHost.Find<TextBlock>(window, "Settings.TagsEmpty").Text);
                Assert.AreEqual(0, AllWithId(window, "Settings.TagName").Count);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void View_WhileTheDataPathIsUnavailable_HidesTheTagSection()
    {
        using var fixture = BacklogFixture.Create(Today);
        var startup = new StartupResult
        {
            SettingsFilePath = "settings.json",
            StoredDataPath = "gone",
            DataPath = "gone",
            IsFirstRun = false,
            Status = StoreStatus.Unavailable,
            UnavailableCause = "The folder is not reachable.",
            Notices = [],
        };
        using var page = new SettingsPageViewModel(startup, fixture.SessionHistory, fixture.Dialogs, fixture.Notifications);

        WpfTestHost.Run(() =>
        {
            var window = WpfTestHost.Show(new SettingsPageView { DataContext = page });
            try
            {
                Assert.IsTrue(WpfTestHost.Exists(window, "Settings.DataPathStatus"), "the Data Path part is unchanged");
                Assert.IsFalse(WpfTestHost.Exists(window, "Settings.TagsEmpty"), "no TAG section without a store");
            }
            finally
            {
                window.Close();
            }
        });
    }

    // ---- New TAG and Edit TAG (SETT-05, SETT-06) ----

    [TestMethod, TestCategory("Unit")]
    public void NewTag_OpensTheCreateDialog_WithAnUnusedPaletteColorPreselected()
    {
        using var fixture = BacklogFixture.Create(Today);
        for (var i = 0; i < TagColors.Palette.Count - 1; i++)
        {
            fixture.SeedTag("t" + i, TagColors.Palette[i]);
        }

        using var page = NewPage(fixture);

        var run = page.NewTagCommand.ExecuteAsync(null);

        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        Assert.AreEqual("New TAG", dialog.Heading);
        Assert.AreEqual(TagColors.Palette[^1], dialog.Hex, "the one palette color no TAG uses");
        Assert.IsFalse(page.NewTagCommand.CanExecute(null), "not while a dialog is open");

        dialog.CancelCommand.Execute(null);
        Assert.IsTrue(run.IsCompletedSuccessfully);
    }

    [TestMethod, TestCategory("Unit")]
    public void NewTag_Confirmed_AddsTheBadgeInItsPlace_AndTheNextUndoIsNamed()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("admin", "#C9D6F5");
        using var page = NewPage(fixture);

        var run = page.NewTagCommand.ExecuteAsync(null);
        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        dialog.Name = "errands";
        dialog.ConfirmCommand.Execute(null);

        Assert.IsTrue(run.IsCompletedSuccessfully);
        CollectionAssert.AreEqual(ErrandsBetween, page.Tags.Select(tag => tag.Name).ToArray());
        Assert.AreEqual("Create TAG 'errands'", fixture.History.NextUndo!.Description);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void NewTag_WithAnExistingName_OnlyRecolorsIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        using var page = NewPage(fixture);

        var run = page.NewTagCommand.ExecuteAsync(null);
        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        dialog.Name = "WORK";
        dialog.SelectSwatchCommand.Execute("#2E3A6E");
        dialog.ConfirmCommand.Execute(null);

        Assert.IsTrue(run.IsCompletedSuccessfully);
        var only = page.Tags.Single();
        Assert.AreEqual("work", only.Name, "no second TAG, the spelling of the stored TAG stays");
        Assert.AreEqual("#2E3A6E", only.Color);
        Assert.AreEqual("Edit TAG 'work'", fixture.History.NextUndo!.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void NewTag_Cancelled_WritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        using var page = NewPage(fixture);
        var before = fixture.StoreSnapshot();

        var run = page.NewTagCommand.ExecuteAsync(null);
        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        dialog.Name = "errands";
        dialog.CancelCommand.Execute(null);

        Assert.IsTrue(run.IsCompletedSuccessfully);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
        Assert.AreEqual(1, page.Tags.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void NewTag_WithoutAStore_IsNotAvailable()
    {
        using var fixture = BacklogFixture.Create(Today);
        var startup = new StartupResult
        {
            SettingsFilePath = "settings.json",
            StoredDataPath = "gone",
            DataPath = "gone",
            IsFirstRun = false,
            Status = StoreStatus.Unavailable,
            Notices = [],
        };
        using var page = new SettingsPageViewModel(startup, fixture.SessionHistory, fixture.Dialogs, fixture.Notifications);

        Assert.IsFalse(page.NewTagCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void NewTag_WhenTheStoreRefusesTheWrite_ShowsOneCalmNotice_AndTheListStaysAsStored()
    {
        WithReadOnlyStore(
            seeding => seeding.SeedTag("work", "#E3EBFB"),
            fixture =>
            {
                using var page = NewPage(fixture);
                var before = fixture.StoreSnapshot();

                var run = page.NewTagCommand.ExecuteAsync(null);
                var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
                dialog.Name = "errands";
                dialog.ConfirmCommand.Execute(null);

                Assert.IsTrue(run.IsCompletedSuccessfully);
                var notice = fixture.Notifications.Items.Single();
                Assert.AreEqual("The TAG could not be saved", notice.Title);
                Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
                Assert.IsFalse(notice.Detail.Contains("Exception", StringComparison.Ordinal), notice.Detail);
                Assert.AreEqual(before, fixture.StoreSnapshot());
                CollectionAssert.AreEqual(OnlyWork, page.Tags.Select(tag => tag.Name).ToArray());
            });
    }

    [TestMethod, TestCategory("Unit")]
    public void EditTag_RenamedAndRecolored_UpdatesTheBadgeAndEveryActiveCarrier()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("home", "#FDE8DC");
        var carrier = Item.Create("P", "", Today);
        carrier.Tags = ["home", "work"];
        fixture.Seed(carrier);
        using var page = NewPage(fixture);
        var work = page.Tags.Single(tag => tag.Name == "work");

        var run = page.EditTagCommand.ExecuteAsync(work);
        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        Assert.AreEqual("Edit TAG", dialog.Heading);
        Assert.AreEqual("work", dialog.Name);
        Assert.AreEqual("#E3EBFB", dialog.Hex);
        dialog.Name = "job";
        dialog.SelectSwatchCommand.Execute("#2E3A6E");
        dialog.ConfirmCommand.Execute(null);

        Assert.IsTrue(run.IsCompletedSuccessfully);
        CollectionAssert.AreEqual(HomeThenJob, page.Tags.Select(tag => tag.Name).ToArray());
        Assert.AreEqual("#2E3A6E", page.Tags.Single(tag => tag.Name == "job").Color);
        CollectionAssert.AreEqual(HomeThenJob, fixture.Items.FindById(carrier.Id)!.Tags.ToArray());
        Assert.AreEqual("Edit TAG 'job'", fixture.History.NextUndo!.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void EditTag_TheNameOfAnotherTag_CannotBeConfirmed()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("home", "#FDE8DC");
        using var page = NewPage(fixture);

        _ = page.EditTagCommand.ExecuteAsync(page.Tags.Single(tag => tag.Name == "work"));
        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        dialog.Name = "HOME";

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("A TAG with this name already exists.", dialog.Message);

        dialog.Name = "WORK";
        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null), "a case-only rename of the TAG itself is allowed");
        dialog.CancelCommand.Execute(null);
    }

    [TestMethod, TestCategory("Unit")]
    public void EditTag_Cancelled_WritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", "#E3EBFB");
        using var page = NewPage(fixture);
        var before = fixture.StoreSnapshot();

        var run = page.EditTagCommand.ExecuteAsync(page.Tags.Single());
        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        dialog.Name = "job";
        dialog.CancelCommand.Execute(null);

        Assert.IsTrue(run.IsCompletedSuccessfully);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void EditTag_WhenTheStoreRefusesTheWrite_ShowsOneCalmNotice()
    {
        WithReadOnlyStore(
            seeding => seeding.SeedTag("work", "#E3EBFB"),
            fixture =>
            {
                using var page = NewPage(fixture);
                var before = fixture.StoreSnapshot();

                var run = page.EditTagCommand.ExecuteAsync(page.Tags.Single());
                var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
                dialog.Name = "job";
                dialog.ConfirmCommand.Execute(null);

                Assert.IsTrue(run.IsCompletedSuccessfully);
                var notice = fixture.Notifications.Items.Single();
                Assert.AreEqual("The TAG could not be saved", notice.Title);
                Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
                Assert.AreEqual(before, fixture.StoreSnapshot());
                CollectionAssert.AreEqual(OnlyWork, page.Tags.Select(tag => tag.Name).ToArray());
            });
    }

    // ---- Delete TAG and Undo/Redo of TAG steps (SETT-07) ----

    // A TAG "work" carried by `open` OPEN ITEMs and one ARCHIVED ITEM, plus an unrelated TAG.
    private static SettingsTagItem SeedWorkCarriedBy(BacklogFixture fixture, int open)
    {
        var work = fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("home", "#FDE8DC");
        var items = new List<Item>();
        for (var i = 0; i < open; i++)
        {
            var carrier = Item.Create("Open " + i, "", Today);
            carrier.Tags = ["home", "work"];
            items.Add(carrier);
        }

        fixture.Seed(items.ToArray());
        var archived = Item.Create("Done", "", Today);
        archived.Tags = ["work"];
        archived.Status = ItemStatus.Archived;
        archived.ArchivedDate = Today;
        fixture.Items.Insert(archived);
        return new SettingsTagItem(work.Id, work.Name, work.Color);
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteTag_NoActiveItemCarriesIt_RemovesItAtOnce_AndTheNextUndoIsNamed()
    {
        using var fixture = BacklogFixture.Create(Today);
        var work = fixture.SeedTag("work", "#E3EBFB");
        fixture.SeedTag("home", "#FDE8DC");
        using var page = NewPage(fixture);

        var run = page.DeleteTagCommand.ExecuteAsync(page.Tags.Single(tag => tag.Id == work.Id));

        Assert.IsTrue(run.IsCompletedSuccessfully);
        Assert.IsFalse(fixture.Dialogs.IsOpen, "nothing to ask when no active ITEM carries it");
        CollectionAssert.AreEqual(OnlyHome, page.Tags.Select(tag => tag.Name).ToArray());
        Assert.AreEqual("Delete TAG 'work'", fixture.History.NextUndo!.Description);
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteTag_CarriedByActiveItems_AsksFirst_NamingHowManyItems()
    {
        using var fixture = BacklogFixture.Create(Today);
        var work = SeedWorkCarriedBy(fixture, open: 2);
        using var page = NewPage(fixture);
        var before = fixture.StoreSnapshot();

        var run = page.DeleteTagCommand.ExecuteAsync(work);

        var dialog = fixture.ConfirmationDialog!;
        Assert.AreEqual("Delete TAG?", dialog.Heading);
        Assert.AreEqual("The TAG 'work' will be removed from 2 ITEMs on the BACKLOG. Undo can bring it back until your next change.", dialog.Message);
        Assert.AreEqual("Delete", dialog.ConfirmLabel);
        Assert.AreEqual(before, fixture.StoreSnapshot(), "nothing changes while the question is open");

        fixture.AnswerConfirmation(confirm: false);
        Assert.IsTrue(run.IsCompletedSuccessfully);
        Assert.AreEqual(before, fixture.StoreSnapshot(), "Cancel changes nothing");
        Assert.AreEqual(2, page.Tags.Count);
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteTag_Confirmed_RemovesTheTagAndItsBadge_ButNotFromArchivedItems()
    {
        using var fixture = BacklogFixture.Create(Today);
        var work = SeedWorkCarriedBy(fixture, open: 2);
        using var page = NewPage(fixture);

        var run = page.DeleteTagCommand.ExecuteAsync(work);
        fixture.AnswerConfirmation(confirm: true);

        Assert.IsTrue(run.IsCompletedSuccessfully);
        CollectionAssert.AreEqual(OnlyHome, page.Tags.Select(tag => tag.Name).ToArray());
        Assert.IsTrue(fixture.Items.GetAll().Where(item => item.Status != ItemStatus.Archived).All(item => !item.Tags.Contains("work")));
        Assert.IsTrue(fixture.Items.GetAll().Single(item => item.Status == ItemStatus.Archived).Tags.Contains("work"), "ARCHIVED ITEMs keep their TAGs");
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteTag_CarriedByOneItem_SaysItemInTheSingular()
    {
        using var fixture = BacklogFixture.Create(Today);
        var work = SeedWorkCarriedBy(fixture, open: 1);
        using var page = NewPage(fixture);

        _ = page.DeleteTagCommand.ExecuteAsync(work);

        Assert.AreEqual("The TAG 'work' will be removed from 1 ITEM on the BACKLOG. Undo can bring it back until your next change.", fixture.ConfirmationDialog!.Message);
        fixture.AnswerConfirmation(confirm: false);
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteTag_WhenTheStoreRefusesTheWrite_ShowsOneCalmNotice()
    {
        WithReadOnlyStore(
            seeding => seeding.SeedTag("work", "#E3EBFB"),
            fixture =>
            {
                using var page = NewPage(fixture);
                var before = fixture.StoreSnapshot();

                var run = page.DeleteTagCommand.ExecuteAsync(page.Tags.Single());

                Assert.IsTrue(run.IsCompletedSuccessfully);
                var notice = fixture.Notifications.Items.Single();
                Assert.AreEqual("The TAG could not be deleted", notice.Title);
                Assert.IsTrue(notice.Detail.EndsWith("Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
                Assert.AreEqual(before, fixture.StoreSnapshot());
                CollectionAssert.AreEqual(OnlyWork, page.Tags.Select(tag => tag.Name).ToArray());
            });
    }

    [TestMethod, TestCategory("Unit")]
    public void Undo_OfACreatedTag_AsksFirst_CancelKeepsIt_ConfirmRemovesItsBadge()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SessionHistory.ActivePage = SessionPage.Settings;
        using var page = NewPage(fixture);
        _ = page.NewTagCommand.ExecuteAsync(null);
        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        dialog.Name = "errands";
        dialog.ConfirmCommand.Execute(null);
        Assert.AreEqual(1, page.Tags.Count);

        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.AreEqual("Undo \"Create TAG 'errands'\"? The TAG 'errands' will be removed. Redo can bring it back until your next change.", fixture.ConfirmationDialog!.Message);
        fixture.AnswerConfirmation(confirm: false);
        Assert.AreEqual(1, page.Tags.Count, "Cancel keeps the TAG");

        fixture.SessionHistory.UndoCommand.Execute(null);
        fixture.AnswerConfirmation(confirm: true);
        Assert.AreEqual(0, page.Tags.Count, "the badge disappears after the Undo");
    }

    [TestMethod, TestCategory("Unit")]
    public void Redo_OfADeletedTag_AsksFirst_AndTheListFollowsEveryUndoAndRedo()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SessionHistory.ActivePage = SessionPage.Settings;
        var work = SeedWorkCarriedBy(fixture, open: 1);
        using var page = NewPage(fixture);
        _ = page.DeleteTagCommand.ExecuteAsync(work);
        fixture.AnswerConfirmation(confirm: true);
        CollectionAssert.AreEqual(OnlyHome, page.Tags.Select(tag => tag.Name).ToArray());

        fixture.SessionHistory.UndoCommand.Execute(null);
        Assert.IsNull(fixture.ConfirmationDialog, "Undo of a deletion restores a TAG: nothing to ask");
        CollectionAssert.AreEqual(HomeThenWork, page.Tags.Select(tag => tag.Name).ToArray());

        fixture.SessionHistory.RedoCommand.Execute(null);
        Assert.AreEqual("Redo \"Delete TAG 'work'\"? The TAG 'work' will be removed. Undo can bring it back until your next change.", fixture.ConfirmationDialog!.Message);
        fixture.AnswerConfirmation(confirm: true);
        CollectionAssert.AreEqual(OnlyHome, page.Tags.Select(tag => tag.Name).ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Undo_OfAnEdit_AsksNothing_AndTheBadgeShowsTheOldNameAndColor()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SessionHistory.ActivePage = SessionPage.Settings;
        fixture.SeedTag("work", "#E3EBFB");
        using var page = NewPage(fixture);
        _ = page.EditTagCommand.ExecuteAsync(page.Tags.Single());
        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        dialog.Name = "job";
        dialog.SelectSwatchCommand.Execute("#2E3A6E");
        dialog.ConfirmCommand.Execute(null);
        Assert.AreEqual("job", page.Tags.Single().Name);

        fixture.SessionHistory.UndoCommand.Execute(null);

        Assert.IsNull(fixture.ConfirmationDialog, "an Edit TAG step removes nothing");
        var restored = page.Tags.Single();
        Assert.AreEqual("work", restored.Name);
        Assert.AreEqual("#E3EBFB", restored.Color);
    }

    [TestMethod, TestCategory("Unit")]
    public void AStepMadeOnTheSettingsPage_UndoneOnTheBacklog_NamesItsOriginPage()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SessionHistory.ActivePage = SessionPage.Settings;
        using var page = NewPage(fixture);
        _ = page.NewTagCommand.ExecuteAsync(null);
        var dialog = (TagEditorDialogViewModel)fixture.Dialogs.Current!;
        dialog.Name = "errands";
        dialog.ConfirmCommand.Execute(null);

        fixture.SessionHistory.ActivePage = SessionPage.Backlog;
        fixture.SessionHistory.UndoCommand.Execute(null);

        var message = fixture.ConfirmationDialog!.Message;
        Assert.IsTrue(message.Contains("This change was made on the SETTINGS page.", StringComparison.Ordinal), message);
        fixture.AnswerConfirmation(confirm: false);
    }

    // Opens the store of a seeding fixture again read-only, so every write of the page fails like a locked drive would.
    private static void WithReadOnlyStore(Action<BacklogFixture> seed, Action<BacklogFixture> body)
    {
        using var folder = new TempFolder();
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            using var seeding = BacklogFixture.Over(store.Database!, Today);
            seed(seeding);
        }

        var readOnly = new ConnectionString
        {
            Filename = Path.Combine(folder.Path, StoreFile.FileName),
            Connection = ConnectionType.Direct,
            ReadOnly = true,
        };
        using var database = new LiteDatabase(readOnly, StoreMapper.Create());
        using var fixture = BacklogFixture.Over(database, Today);
        body(fixture);
    }

    internal static List<DependencyObject> AllWithId(DependencyObject root, string automationId)
    {
        var found = new List<DependencyObject>();
        Collect(root, automationId, found);
        return found;
    }

    private static void Collect(DependencyObject node, string automationId, List<DependencyObject> found)
    {
        if (AutomationProperties.GetAutomationId(node) == automationId)
        {
            found.Add(node);
        }

        if (node is not Visual and not System.Windows.Media.Media3D.Visual3D)
        {
            return;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            Collect(VisualTreeHelper.GetChild(node, i), automationId, found);
        }
    }

    private static T FindAncestor<T>(DependencyObject node) where T : DependencyObject
    {
        for (var current = VisualTreeHelper.GetParent(node); current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is T match)
            {
                return match;
            }
        }

        throw new InvalidOperationException($"No {typeof(T).Name} above the element.");
    }
}
