using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The BACKLOG filter state of the page view model (Filter BACKLOG, BKLG-11, BKLG-13, BKLG-14): not live, ranked, cleared, nothing written.
[TestClass]
public sealed class BacklogFilterViewModelTests
{
    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] PayRentThenGroceries = ["Pay rent", "Groceries"];
    private static readonly string[] AllThree = ["Pay rent", "Weekly report", "Groceries"];
    private static readonly string[] WorkItems = ["Pay rent", "Plan sprint", "Rent the car"];
    private static readonly string[] RentInWork = ["Pay rent", "Rent the car"];
    private static readonly string[] OnlyPayRent = ["Pay rent"];
    private static readonly string[] WorkWithoutTheMiddleOne = ["Pay rent", "Rent the car"];
    private static readonly string[] HomeItems = ["Pay rent", "Walk dog"];
    private static readonly string[] HomeItemsWithRead = ["Pay rent", "Walk dog", "Read"];
    private static readonly string[] TaggedOrder = ["Pay rent", "Plan sprint", "Rent the car", "Walk dog", "Read"];
    private static readonly string[] AstralTitle = ["\U0001D400\U0001D401\U0001D402 report"];
    private const string Lavender = "#C9D6F5";
    private const string Indigo = "#2E3A6E";

    // "pay the rent online" is the plain text; "rent portal" is the caption of an embedded link and is not searched.
    private static string GroceriesContents() =>
        $"<FlowDocument xmlns=\"{P}\"><Paragraph>pay the rent online <Hyperlink NavigateUri=\"C:\\x\\y.docx\">rent portal</Hyperlink></Paragraph></FlowDocument>";

    private static Item NewItem(string title, string description = "", string contents = "")
    {
        var item = Item.Create(title, description, Today);
        item.Contents = contents;
        return item;
    }

    private static BacklogFixture SeededFixture()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.Seed(NewItem("Pay rent"), NewItem("Weekly report", "pay attention"), NewItem("Groceries", "", GroceriesContents()));
        return fixture;
    }

    private static string[] Titles(BacklogPageViewModel page) => [.. page.Items.Select(card => card.Title)];

    [TestMethod, TestCategory("Unit")]
    public void ApplyFilter_ShowsTheRankedMatches_AndMarksTheFilterActive()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        page.FilterText = "pay rent";
        page.ApplyFilterCommand.Execute(null);

        CollectionAssert.AreEqual(PayRentThenGroceries, Titles(page));
        Assert.IsTrue(page.IsFiltered);
        Assert.IsFalse(page.HasNoMatches);
        Assert.AreEqual(3, page.TotalCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void ApplyFilter_DoesNotSearchTheCaptionOfAnEmbeddedLink()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        page.FilterText = "portal";
        page.ApplyFilterCommand.Execute(null);

        Assert.AreEqual(0, page.Items.Count);
        Assert.IsTrue(page.HasNoMatches);
        Assert.IsFalse(page.IsEmpty, "the BACKLOG has ITEMs: this is the no-match message, not the empty-BACKLOG one");
        Assert.IsTrue(page.IsFiltered, "the filter stays active");
    }

    [TestMethod, TestCategory("Unit")]
    public void TypingWithoutApplying_ChangesNothing()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();

        page.FilterText = "groceries";

        CollectionAssert.AreEqual(AllThree, Titles(page));
        Assert.IsFalse(page.IsFiltered);
    }

    [TestMethod, TestCategory("Unit")]
    public void ClearFilter_EmptiesTheField_AndRestoresThePersistedOrdering()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();
        page.FilterText = "pay rent";
        page.ApplyFilterCommand.Execute(null);

        page.ClearFilterCommand.Execute(null);

        Assert.AreEqual("", page.FilterText);
        Assert.IsFalse(page.IsFiltered);
        CollectionAssert.AreEqual(AllThree, Titles(page));
    }

    // D-30, Phase 4 review WR-03: a refresh failure while clearing keeps the shown text, the filter and the list consistent, and
    // says so once (the ARCHIVE does the same, plan 06-08).
    [TestMethod, TestCategory("Unit")]
    public void ClearFilter_WhenTheReadFails_KeepsTheTextAndTheFilter()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var other = SeededFixture();
        using var page = new BacklogPageViewModel(
            fixture.Service, other.Backlog, fixture.Dialogs, fixture.Navigator, fixture.SessionHistory, fixture.Notifications, fixture.TagService, fixture.FileStore);
        page.FilterText = "pay rent";
        page.ApplyFilterCommand.Execute(null);
        CollectionAssert.AreEqual(PayRentThenGroceries, Titles(page));
        other.Database.Dispose();

        page.ClearFilterCommand.Execute(null);

        Assert.AreEqual("pay rent", page.FilterText, "the field still shows the query of the list on screen");
        Assert.IsTrue(page.IsFiltered);
        CollectionAssert.AreEqual(PayRentThenGroceries, Titles(page));
        Assert.AreEqual("The list could not be refreshed", fixture.Notifications.Items.Single().Title);
    }

    // D-30, Phase 4 review IN-05: the BACKLOG finds a Title whose first word is made of letters outside the Basic Multilingual Plane.
    [TestMethod, TestCategory("Unit")]
    public void ApplyFilter_FindsATitleWithLettersOutsideTheBasicMultilingualPlane()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed(NewItem("\U0001D400\U0001D401\U0001D402 report"), NewItem("Groceries"));
        using var page = fixture.NewPage();

        page.FilterText = "\U0001D400\U0001D401\U0001D402";
        page.ApplyFilterCommand.Execute(null);

        CollectionAssert.AreEqual(AstralTitle, Titles(page));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("   ")]
    public void ApplyFilter_OnAnEmptyOrBlankField_ShowsTheWholeBacklog_AndLeavesTheFieldAsItIs(string text)
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();
        page.FilterText = "pay rent";
        page.ApplyFilterCommand.Execute(null);

        page.FilterText = text;
        page.ApplyFilterCommand.Execute(null);

        Assert.AreEqual(text, page.FilterText);
        Assert.IsFalse(page.IsFiltered);
        CollectionAssert.AreEqual(AllThree, Titles(page));
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyBacklog_WithAFilterApplied_ShowsTheEmptyBacklogMessage_NotTheNoMatchOne()
    {
        using var fixture = BacklogFixture.Create(Today);
        var page = fixture.NewPage();

        page.FilterText = "anything";
        page.ApplyFilterCommand.Execute(null);

        Assert.IsTrue(page.IsEmpty);
        Assert.IsFalse(page.HasNoMatches);
    }

    [TestMethod, TestCategory("Unit")]
    public void Filtering_AndClearing_WriteNothing()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        page.FilterText = "pay rent";
        page.ApplyFilterCommand.Execute(null);
        page.ClearFilterCommand.Execute(null);

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    // ----- TAGs on the BACKLOG (UI-05, BKLG-11) -----

    private static Item Tagged(string title, params string[] tags)
    {
        var item = Item.Create(title, "", Today);
        item.Tags = [.. tags];
        return item;
    }

    private static BacklogFixture TaggedFixture()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", Lavender);
        fixture.SeedTag("Home", Indigo);
        fixture.Seed(
            Tagged("Pay rent", "work", "home"),
            Tagged("Plan sprint", "Work"),
            Tagged("Rent the car", "work"),
            Tagged("Walk dog", "home"),
            Tagged("Read"));
        return fixture;
    }

    private static void Apply(BacklogPageViewModel page, string text)
    {
        page.FilterText = text;
        page.ApplyFilterCommand.Execute(null);
    }

    [TestMethod, TestCategory("Unit")]
    public void CardBadges_CarryTheTagColors_MatchedIgnoringCase_AndNeutralWhenThereIsNoTag()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", Lavender);
        fixture.SeedTag("Home", Indigo);
        fixture.Seed(Tagged("Tagged", "work", "home", "ghost"));

        var card = fixture.NewPage().Items.Single();

        Assert.IsTrue(card.HasTags);
        CollectionAssert.AreEqual(
            new[] { new TagBadgeViewModel("work", Lavender), new TagBadgeViewModel("home", Indigo), new TagBadgeViewModel("ghost", null) },
            card.Badges.ToArray());
        Assert.AreEqual("neutral", card.Badges[2].AutomationStatus);
    }

    [TestMethod, TestCategory("Unit")]
    public void CardBadges_FollowATagRecolor_AfterARefresh()
    {
        using var fixture = BacklogFixture.Create(Today);
        var tag = fixture.SeedTag("work", Lavender);
        fixture.Seed(Tagged("Tagged", "work"));
        var page = fixture.NewPage();

        fixture.TagService.Edit(tag.Id, "work", Indigo);
        page.Refresh();

        Assert.AreEqual(Indigo, page.Items.Single().Badges.Single().Color);
    }

    [TestMethod, TestCategory("Unit")]
    public void TagToken_FiltersByTag_IgnoringCase()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();

        Apply(page, "#WORK");

        CollectionAssert.AreEqual(WorkItems, Titles(page), "only TAG tokens keep the persisted ordering");
    }

    [TestMethod, TestCategory("Unit")]
    public void TwoTagTokens_NeedBothTags()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();

        Apply(page, "#work #home");

        CollectionAssert.AreEqual(OnlyPayRent, Titles(page));
    }

    [TestMethod, TestCategory("Unit")]
    public void TagToken_WithFreeText_NarrowsThenRanks()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();

        Apply(page, "#work rent");

        CollectionAssert.AreEquivalent(RentInWork, Titles(page));
    }

    [TestMethod, TestCategory("Unit")]
    public void UnknownTagToken_MatchesNothing_AndCreatesNothing()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();
        var before = fixture.StoreSnapshot();

        Apply(page, "#nosuch");

        Assert.AreEqual(0, page.Items.Count);
        Assert.IsTrue(page.HasNoMatches);
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(2, fixture.TagService.GetAllSorted().Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void WhileFiltered_OrderingActionsAreDisabled_AndTheGripIsHidden_AndClearRestoresThem()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();
        var request = new MoveRequest(page.Items[0].Id, 1);
        Assert.IsTrue(page.ApplyDefaultOrderCommand.CanExecute(null));
        Assert.IsTrue(page.MoveItemCommand.CanExecute(request));
        Assert.IsTrue(page.Items.All(card => card.IsGripVisible));

        Apply(page, "#work");

        Assert.IsFalse(page.ApplyDefaultOrderCommand.CanExecute(null));
        Assert.IsFalse(page.MoveItemCommand.CanExecute(request));
        Assert.IsTrue(page.Items.All(card => !card.IsGripVisible));

        page.ClearFilterCommand.Execute(null);

        Assert.IsTrue(page.ApplyDefaultOrderCommand.CanExecute(null));
        Assert.IsTrue(page.MoveItemCommand.CanExecute(request));
        Assert.IsTrue(page.Items.All(card => card.IsGripVisible));
    }

    [TestMethod, TestCategory("Unit")]
    public void WhileFiltered_AMoveOrDefaultOrderThatIsExecutedAnyway_WritesNothing()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();
        Apply(page, "#work");
        var before = fixture.StoreSnapshot();

        page.MoveItemCommand.Execute(new MoveRequest(page.Items[0].Id, 2));
        page.ApplyDefaultOrderCommand.Execute(null);

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.AreEqual(0, fixture.History.UndoCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void ToggleStatus_OfAFilteredCard_KeepsItInTheResults_AtTheSameIndex()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();
        Apply(page, "#work");
        var second = page.Items[1];

        second.ToggleStatusCommand.Execute(null);

        Assert.IsTrue(page.IsFiltered);
        CollectionAssert.AreEqual(WorkItems, Titles(page));
        Assert.AreSame(second, page.Items[1]);
        Assert.IsTrue(second.IsScheduled);
    }

    [TestMethod, TestCategory("Unit")]
    public void Archive_OfAFilteredCard_RemovesItFromTheResults_AndTheFilterStaysActive()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();
        Apply(page, "#work");

        page.Items[1].ArchiveOrDeleteCommand.Execute(null);
        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).ArchiveCommand.Execute(null);

        CollectionAssert.AreEqual(WorkWithoutTheMiddleOne, Titles(page));
        Assert.IsTrue(page.IsFiltered);
        Assert.AreEqual(4, page.TotalCount);
    }

    [TestMethod, TestCategory("Unit")]
    public void EveryRefresh_ReAppliesTheStoredQuery_SoTheResultsFollowTheData()
    {
        using var fixture = TaggedFixture();
        var page = fixture.NewPage();
        Apply(page, "#home");
        CollectionAssert.AreEqual(HomeItems, Titles(page));

        var read = fixture.Items.GetAll().Single(item => item.Title == "Read");
        read.Tags = ["home"];
        fixture.Items.Update(read);
        page.Refresh();

        CollectionAssert.AreEqual(HomeItemsWithRead, Titles(page));
        CollectionAssert.AreEqual(TaggedOrder, fixture.Backlog.GetOrderedBacklog().Select(item => item.Title).ToArray());
    }

    // ----- "#" suggestions (Filter BACKLOG 1a, BKLG-12, research Pitfall 11) -----

    private static readonly string[] WorkAndWalk = ["Walk", "work"];
    private static readonly int[] CaretAtTheEnd = [10];
    private static readonly string[] WalkDogOnly = ["Walk dog"];
    private static readonly string[] WorkOnlyName = ["work"];
    private static readonly string[] WoodAndWork = ["wood", "work"];

    private static BacklogFixture SuggestionFixture()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.SeedTag("work", Lavender);
        fixture.SeedTag("Walk", Indigo);
        fixture.SeedTag("home", Lavender);
        fixture.Seed(Tagged("Pay rent", "work"), Tagged("Walk dog", "Walk"), Tagged("Read"));
        return fixture;
    }

    [TestMethod, TestCategory("Unit")]
    public void UpdateSuggestions_ListsTheTagsOfTheTokenAtTheCaret()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();

        page.FilterText = "pay #w";
        page.UpdateSuggestions(6);

        Assert.IsTrue(page.Suggestions.IsOpen);
        CollectionAssert.AreEqual(WorkAndWalk, page.Suggestions.Items.Select(item => item.Name).ToArray());

        page.UpdateSuggestions(3);
        Assert.IsFalse(page.Suggestions.IsOpen, "the caret is not in the token");
    }

    [TestMethod, TestCategory("Unit")]
    public void FilterOrComplete_WithAHighlightedSuggestion_CompletesTheToken_AndDoesNotFilter()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();
        var carets = new List<int>();
        page.CaretRequested += (_, caret) => carets.Add(caret);
        var before = fixture.StoreSnapshot();
        page.FilterText = "pay #w";
        page.UpdateSuggestions(6);
        page.Suggestions.MoveHighlight(+1);

        page.FilterOrCompleteCommand.Execute(null);

        Assert.AreEqual("pay #Walk ", page.FilterText);
        CollectionAssert.AreEqual(CaretAtTheEnd, carets);
        Assert.IsFalse(page.IsFiltered, "completing is not filtering");
        CollectionAssert.AreEqual(AllThreeSuggestionItems, Titles(page));
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    private static readonly string[] AllThreeSuggestionItems = ["Pay rent", "Walk dog", "Read"];

    [TestMethod, TestCategory("Unit")]
    public void FilterOrComplete_WithAnOpenListButNoHighlight_Filters()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();
        page.FilterText = "#work";
        page.UpdateSuggestions(5);
        Assert.IsTrue(page.Suggestions.IsOpen);

        page.FilterOrCompleteCommand.Execute(null);

        Assert.IsTrue(page.IsFiltered);
        CollectionAssert.AreEqual(OnlyPayRent, Titles(page));
        Assert.IsFalse(page.Suggestions.IsOpen, "applying the filter closes the list");
    }

    [TestMethod, TestCategory("Unit")]
    public void FilterOrComplete_WithAClosedList_Filters()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();
        page.FilterText = "dog";

        page.FilterOrCompleteCommand.Execute(null);

        CollectionAssert.AreEqual(WalkDogOnly, Titles(page));
    }

    [TestMethod, TestCategory("Unit")]
    public void Suggestions_UseTheTagNamesReadAtTheLastRefresh_NotOneStoreReadPerKeystroke()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();
        fixture.SeedTag("wood", Lavender);

        page.FilterText = "#wo";
        page.UpdateSuggestions(3);
        CollectionAssert.AreEqual(WorkOnlyName, page.Suggestions.Items.Select(item => item.Name).ToArray(), "the new TAG is not read per keystroke");

        page.Refresh();
        page.UpdateSuggestions(3);
        CollectionAssert.AreEqual(WoodAndWork, page.Suggestions.Items.Select(item => item.Name).ToArray());
    }

    // ----- Esc order, Undo/Redo, leaving the page (BKLG-13, BKLG-15, P4-02) -----

    private static readonly string[] GroceriesOnlyTitle = ["Groceries"];

    [TestMethod, TestCategory("Unit")]
    public void CloseSuggestionsOrClear_WithTheListOpen_ClosesOnlyTheList_ThenClearsTheFilter()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();
        Apply(page, "pay");
        CollectionAssert.AreEqual(OnlyPayRent, Titles(page));
        page.FilterText = "pay #w";
        page.UpdateSuggestions(6);
        Assert.IsTrue(page.Suggestions.IsOpen);

        page.CloseSuggestionsOrClearCommand.Execute(null);

        Assert.IsFalse(page.Suggestions.IsOpen, "the first Esc closes the list");
        Assert.AreEqual("pay #w", page.FilterText, "the text is kept");
        Assert.IsTrue(page.IsFiltered, "the filter state is kept");
        CollectionAssert.AreEqual(OnlyPayRent, Titles(page));

        page.CloseSuggestionsOrClearCommand.Execute(null);

        Assert.AreEqual("", page.FilterText, "the next Esc clears the filter");
        Assert.IsFalse(page.IsFiltered);
        CollectionAssert.AreEqual(AllThreeSuggestionItems, Titles(page), "every card in the persisted order");
    }

    [TestMethod, TestCategory("Unit")]
    public void CloseSuggestionsOrClear_WithoutAnOpenList_ClearsTheFilterAtOnce()
    {
        using var fixture = SuggestionFixture();
        var page = fixture.NewPage();
        Apply(page, "pay");

        page.CloseSuggestionsOrClearCommand.Execute(null);

        Assert.AreEqual("", page.FilterText);
        Assert.IsFalse(page.IsFiltered);
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoAndRedo_WhileFiltered_RecomputeTheResultsOnTheRestoredData()
    {
        using var fixture = SeededFixture();
        var page = fixture.NewPage();
        Apply(page, "pay rent");
        CollectionAssert.AreEqual(PayRentThenGroceries, Titles(page));

        page.Items[0].ArchiveOrDeleteCommand.Execute(null);
        ((ArchiveDeleteDialogViewModel)fixture.Dialogs.Current!).ArchiveCommand.Execute(null);
        CollectionAssert.AreEqual(GroceriesOnlyTitle, Titles(page));

        fixture.SessionHistory.UndoCommand.Execute(null);
        if (fixture.ConfirmationDialog is not null)
        {
            // Only a step that destroys data asks first; the restore of an Archive may not.
            fixture.AnswerConfirmation(true);
        }

        Assert.IsTrue(page.IsFiltered, "the filter survives the Undo");
        CollectionAssert.AreEqual(PayRentThenGroceries, Titles(page), "the restored ITEM matches again and is back in the results");

        fixture.SessionHistory.RedoCommand.Execute(null);
        Assert.IsTrue(page.IsFiltered);
        CollectionAssert.AreEqual(GroceriesOnlyTitle, Titles(page), "Redo removes it again");
    }

    [TestMethod, TestCategory("Unit")]
    public void LeavingTheBacklogPage_ForTheItemPageAndBack_ShowsTheFullBacklogWithAnEmptyField()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);
            var service = provider.GetRequiredService<BacklogService>();
            var rent = service.Create("Pay rent", "");
            service.Create("Walk dog", "");
            var dashboard = provider.GetRequiredService<DashboardViewModel>();
            var filtered = (BacklogPageViewModel)dashboard.ActivePage!;
            Apply(filtered, "pay");
            Assert.AreEqual(1, filtered.Items.Count);

            filtered.OpenItem(rent.Id);
            Assert.IsTrue(dashboard.IsItemPageOpen);
            dashboard.CloseItemPage();

            var back = (BacklogPageViewModel)dashboard.ActivePage!;
            Assert.AreNotSame(filtered, back, "the BACKLOG PAGE is a new instance");
            Assert.AreEqual("", back.FilterText);
            Assert.IsFalse(back.IsFiltered);
            Assert.AreEqual(2, back.Items.Count);
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void LeavingTheBacklogPage_ForSettingsAndBack_ShowsTheFullBacklogWithAnEmptyField()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);
            var service = provider.GetRequiredService<BacklogService>();
            service.Create("Pay rent", "");
            service.Create("Walk dog", "");
            var dashboard = provider.GetRequiredService<DashboardViewModel>();
            var filtered = (BacklogPageViewModel)dashboard.ActivePage!;
            Apply(filtered, "pay");
            Assert.AreEqual(1, filtered.Items.Count);

            dashboard.CommandsByActionId[ActionRegistry.DashboardShowSetting.Id].Execute(null);
            Assert.IsNotInstanceOfType<BacklogPageViewModel>(dashboard.ActivePage);
            dashboard.CommandsByActionId[ActionRegistry.DashboardShowBacklog.Id].Execute(null);

            var back = (BacklogPageViewModel)dashboard.ActivePage!;
            Assert.AreNotSame(filtered, back);
            Assert.AreEqual("", back.FilterText);
            Assert.IsFalse(back.IsFiltered);
            Assert.AreEqual(2, back.Items.Count);
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }
}
