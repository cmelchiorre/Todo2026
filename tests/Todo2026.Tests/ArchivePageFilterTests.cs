using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Archive;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The filtering area of the ARCHIVE PAGE (Filter ARCHIVE, ARCH-04, D-01, D-05, D-07): the field, its Enter/Esc actions, the "x",
// the search button and the no-match message, over a real store.
[TestClass]
public sealed class ArchivePageFilterTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);
    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly string[] AllFour = ["Groceries", "Weekly report", "Rent deposit", "Pay rent"];
    private static readonly string[] RentMatches = ["Groceries", "Rent deposit", "Pay rent"];
    private static readonly string[] WorkCarriers = ["Weekly report", "Pay rent"];
    private static readonly string[] OnlyPayRent = ["Pay rent"];
    private static readonly string[] RentByRelevance = ["Rent deposit", "Pay rent", "Groceries"];
    private static readonly string[] DepositThenPayRent = ["Rent deposit", "Pay rent"];
    private static readonly string[] SuggestedNames = ["old-tag", "work"];
    private static readonly string[] NoMatchTexts = ["No matching items.", "Change the filter or clear it to see the whole ARCHIVE."];

    private static Item Archived(string title, DateOnly archivedDate, DateOnly createdDate, params string[] tags)
    {
        var item = Item.Create(title, "", createdDate);
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = archivedDate;
        item.Tags = [.. tags];
        return item;
    }

    // Groceries matches "rent" only in its Contents; Weekly report does not match it. "Work" and "work" are carried, no TAG exists.
    private static BacklogFixture SeededFixture()
    {
        var fixture = BacklogFixture.Create(Today);
        var groceries = Archived("Groceries", new(2026, 11, 28), new(2026, 11, 1));
        groceries.Contents = $"<FlowDocument xmlns=\"{P}\"><Paragraph>pay the rent online</Paragraph></FlowDocument>";
        fixture.Items.Insert(Archived("Pay rent", new(2026, 11, 20), new(2026, 11, 1), "Work"));
        fixture.Items.Insert(Archived("Weekly report", new(2026, 11, 26), new(2026, 11, 1), "work"));
        fixture.Items.Insert(groceries);
        fixture.Items.Insert(Archived("Rent deposit", new(2026, 11, 25), new(2026, 11, 2)));
        return fixture;
    }

    private static string[] Titles(ArchivePageViewModel page) => [.. page.Items.Select(card => card.Title)];

    [TestMethod, TestCategory("Unit")]
    public void ApplyFilter_ShowsTheMatches_ByArchiveDate_AndMarksTheFilterActive()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();
        CollectionAssert.AreEqual(AllFour, Titles(page));

        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);

        CollectionAssert.AreEqual(RentMatches, Titles(page));
        Assert.IsTrue(page.IsFiltered);
        Assert.IsFalse(page.HasNoMatches);
        Assert.AreEqual(4, page.TotalCount, "TotalCount is the whole ARCHIVE");
    }

    [TestMethod, TestCategory("Unit")]
    public void TypingWithoutApplying_ChangesNothing()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        page.FilterText = "rent";

        CollectionAssert.AreEqual(AllFour, Titles(page));
        Assert.IsFalse(page.IsFiltered);
        Assert.IsTrue(page.HasFilterText);
    }

    // 5a: Clear empties the field and shows the whole ARCHIVE in the ARCHIVE order.
    [TestMethod, TestCategory("Unit")]
    public void ClearFilter_EmptiesTheField_AndShowsTheWholeArchive()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();
        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);
        CollectionAssert.AreEqual(RentMatches, Titles(page));

        page.ClearFilterCommand.Execute(null);

        Assert.AreEqual("", page.FilterText);
        Assert.IsFalse(page.HasFilterText);
        Assert.IsFalse(page.IsFiltered);
        CollectionAssert.AreEqual(AllFour, Titles(page));
    }

    // Empty edge, 2a: an empty or blank field behaves as Clear for the list; the field is unchanged.
    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("   ")]
    public void ApplyFilter_OnAnEmptyOrBlankField_ShowsTheWholeArchive_AndLeavesTheFieldAsItIs(string text)
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();
        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);
        CollectionAssert.AreEqual(RentMatches, Titles(page));

        page.FilterText = text;
        page.ApplyFilterCommand.Execute(null);

        Assert.AreEqual(text, page.FilterText);
        Assert.IsFalse(page.IsFiltered);
        CollectionAssert.AreEqual(AllFour, Titles(page));
    }

    // 3a, adjacency edge: "#work" matches the carried "Work" and "work" although no TAG exists, and creates none.
    [TestMethod, TestCategory("Unit")]
    public void TagToken_MatchesCarriedNames_WithoutCreatingATag()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        page.FilterText = "#work";
        page.ApplyFilterCommand.Execute(null);

        CollectionAssert.AreEqual(WorkCarriers, Titles(page));
        Assert.AreEqual(0, fixture.TagService.GetAllSorted().Count, "filtering creates no TAG");
    }

    // 4a: no match shows the no-match state, distinct from the empty ARCHIVE; the filter stays active.
    [TestMethod, TestCategory("Unit")]
    public void NoMatch_ShowsTheNoMatchState_AndTheFilterStaysActive()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        page.FilterText = "#wor";
        page.ApplyFilterCommand.Execute(null);

        Assert.AreEqual(0, page.Items.Count);
        Assert.IsTrue(page.HasNoMatches);
        Assert.IsFalse(page.IsEmpty);
        Assert.IsTrue(page.IsFiltered);
    }

    // Empty edge: on an empty ARCHIVE a filter shows the empty-ARCHIVE state, never the no-match one.
    [TestMethod, TestCategory("Unit")]
    public void EmptyArchive_WithAFilterApplied_ShowsTheEmptyState_NotTheNoMatchOne()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("open, never archived");
        using var page = fixture.NewArchivePage();

        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);

        Assert.IsTrue(page.IsEmpty);
        Assert.IsFalse(page.HasNoMatches);
    }

    // Prohibition (3a, postcondition): filtering and clearing never write.
    [TestMethod, TestCategory("Unit")]
    public void Filtering_AndClearing_WriteNothing()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();
        var before = fixture.StoreSnapshot();

        page.FilterText = "#work #nope rent";
        page.ApplyFilterCommand.Execute(null);
        page.FilterText = "#work";
        page.FilterOrCompleteCommand.Execute(null);
        page.CloseSuggestionsOrClearCommand.Execute(null);

        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.IsFalse(fixture.History.CanUndo);
    }

    // Enter without an open suggestion list filters; Esc without an open list clears at once.
    [TestMethod, TestCategory("Unit")]
    public void FilterOrComplete_Filters_AndCloseSuggestionsOrClear_Clears()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        page.FilterText = "#work";
        page.FilterOrCompleteCommand.Execute(null);
        CollectionAssert.AreEqual(WorkCarriers, Titles(page));

        page.CloseSuggestionsOrClearCommand.Execute(null);
        Assert.AreEqual("", page.FilterText);
        CollectionAssert.AreEqual(AllFour, Titles(page));
    }

    // The WR-03 lesson: a refresh failure while clearing keeps the shown text, the filter and the list consistent, and says so once.
    [TestMethod, TestCategory("Unit")]
    public void ClearFilter_WhenTheReadFails_KeepsTheTextAndTheFilter()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var store = SeededFixture();
        using var page = new ArchivePageViewModel(
            store.ArchiveService, store.TagService, fixture.SessionHistory, fixture.Notifications, fixture.Dialogs, fixture.Navigator);
        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);
        CollectionAssert.AreEqual(RentMatches, Titles(page));
        store.Database.Dispose();

        page.ClearFilterCommand.Execute(null);

        Assert.AreEqual("rent", page.FilterText, "the field still shows the query of the list on screen");
        Assert.IsTrue(page.IsFiltered);
        CollectionAssert.AreEqual(RentMatches, Titles(page));
        Assert.AreEqual("The list could not be refreshed", fixture.Notifications.Items.Single().Title);
    }

    // After a Reopen the ITEM leaves the results; the filter stays active.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_OfAFilteredCard_RemovesItFromTheResults()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();
        page.FilterText = "#work";
        page.ApplyFilterCommand.Execute(null);

        page.Items[0].ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);

        CollectionAssert.AreEqual(OnlyPayRent, Titles(page));
        Assert.IsTrue(page.IsFiltered);
        Assert.AreEqual(3, page.TotalCount);
    }

    // D-02, Pitfall 12: the sort starts at Archive date; Relevance is selectable only while the applied criteria carry free text.
    [TestMethod, TestCategory("Unit")]
    public void SortChoice_StartsAtArchiveDate_AndRelevanceNeedsAppliedFreeText()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();
        Assert.AreEqual(ArchiveSort.ArchiveDate, page.SortChoice);
        Assert.IsFalse(page.IsRelevanceAvailable);

        page.FilterText = "rent";
        Assert.IsFalse(page.IsRelevanceAvailable, "typed but not applied");

        page.FilterText = "#work";
        page.ApplyFilterCommand.Execute(null);
        Assert.IsFalse(page.IsRelevanceAvailable, "TAG tokens only");

        page.FilterText = "?!";
        page.ApplyFilterCommand.Execute(null);
        Assert.IsFalse(page.IsRelevanceAvailable, "only punctuation is no free text");

        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);
        Assert.IsTrue(page.IsRelevanceAvailable);
    }

    // 4b: choosing Relevance re-orders the shown cards by score without re-evaluating the criteria: the store is not read again.
    [TestMethod, TestCategory("Unit")]
    public void Relevance_ReordersTheShownCards_WithoutReadingTheStore()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var store = SeededFixture();
        using var page = new ArchivePageViewModel(
            store.ArchiveService, store.TagService, fixture.SessionHistory, fixture.Notifications, fixture.Dialogs, fixture.Navigator);
        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);
        CollectionAssert.AreEqual(RentMatches, Titles(page));
        store.Database.Dispose();

        page.SortChoice = ArchiveSort.Relevance;
        CollectionAssert.AreEqual(RentByRelevance, Titles(page));

        page.SortChoice = ArchiveSort.ArchiveDate;
        CollectionAssert.AreEqual(RentMatches, Titles(page));
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no read was attempted");
    }

    // 4b: without free text Relevance cannot be chosen; the sort stays Archive date.
    [TestMethod, TestCategory("Unit")]
    public void ChoosingRelevance_WithoutFreeText_KeepsArchiveDate()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        page.SortChoice = ArchiveSort.Relevance;
        Assert.AreEqual(ArchiveSort.ArchiveDate, page.SortChoice);

        page.FilterText = "#work";
        page.ApplyFilterCommand.Execute(null);
        page.SortChoice = ArchiveSort.Relevance;
        Assert.AreEqual(ArchiveSort.ArchiveDate, page.SortChoice);
        CollectionAssert.AreEqual(WorkCarriers, Titles(page));
    }

    // 5b: re-applying with free text keeps Relevance; re-applying without free text while Relevance is selected reverts to Archive date.
    [TestMethod, TestCategory("Unit")]
    public void ReApplying_WithoutFreeText_RevertsTheSortToArchiveDate()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();
        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);
        page.SortChoice = ArchiveSort.Relevance;

        page.FilterText = "rent deposit";
        page.ApplyFilterCommand.Execute(null);
        Assert.AreEqual(ArchiveSort.Relevance, page.SortChoice, "the new criteria still carry free text");

        page.FilterText = "#work";
        page.ApplyFilterCommand.Execute(null);
        Assert.AreEqual(ArchiveSort.ArchiveDate, page.SortChoice);
        Assert.IsFalse(page.IsRelevanceAvailable);
        CollectionAssert.AreEqual(WorkCarriers, Titles(page));
    }

    // 5a and 2a: Clear, and Apply on a blank field, set the sort back to Archive date.
    [TestMethod, TestCategory("Unit")]
    public void Clear_AndApplyingABlankField_SetTheSortBackToArchiveDate()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();
        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);
        page.SortChoice = ArchiveSort.Relevance;

        page.ClearFilterCommand.Execute(null);
        Assert.AreEqual(ArchiveSort.ArchiveDate, page.SortChoice);
        CollectionAssert.AreEqual(AllFour, Titles(page));

        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);
        page.SortChoice = ArchiveSort.Relevance;
        page.FilterText = "  ";
        page.ApplyFilterCommand.Execute(null);
        Assert.AreEqual(ArchiveSort.ArchiveDate, page.SortChoice);
        CollectionAssert.AreEqual(AllFour, Titles(page));
    }

    // After a Reopen the ITEM leaves the results for good: a later re-sort does not bring it back.
    [TestMethod, TestCategory("Unit")]
    public void Reopen_ThenAReSort_DoesNotBringTheCardBack()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();
        page.FilterText = "rent";
        page.ApplyFilterCommand.Execute(null);

        page.Items[0].ReopenCommand.Execute(null);
        fixture.AnswerConfirmation(true);
        page.SortChoice = ArchiveSort.Relevance;

        CollectionAssert.AreEqual(DepositThenPayRent, Titles(page), "Groceries was reopened");
    }

    // 1a: "#" lists the existing TAG "work" and the carried name "old-tag" of an ITEM whose TAG was deleted; "Work" is not listed twice.
    [TestMethod, TestCategory("Unit")]
    public void HashSuggestions_ListTheTags_AndTheNamesCarriedByArchivedItems_OnceEach()
    {
        using var fixture = SeededFixture();
        fixture.SeedTag("work", "#C9D6F5");
        fixture.Items.Insert(Archived("Old", new(2026, 11, 1), new(2026, 10, 1), "old-tag"));
        using var page = fixture.NewArchivePage();

        page.FilterText = "#";
        page.UpdateSuggestions(1);

        Assert.IsTrue(page.Suggestions.IsOpen);
        CollectionAssert.AreEqual(SuggestedNames, page.Suggestions.Items.Select(item => item.Name).ToArray());
    }

    // Filter ARCHIVE, Additional Information: entering the page again (a new transient view model) starts clean.
    [TestMethod, TestCategory("Unit")]
    public void EnteringThePageAgain_StartsWithAnEmptyField_NoFilter_AndArchiveDate()
    {
        using var fixture = SeededFixture();
        using (var first = fixture.NewArchivePage())
        {
            first.FilterText = "rent";
            first.ApplyFilterCommand.Execute(null);
            first.SortChoice = ArchiveSort.Relevance;
            Assert.AreEqual(ArchiveSort.Relevance, first.SortChoice);
        }

        using var again = fixture.NewArchivePage();

        Assert.AreEqual("", again.FilterText);
        Assert.IsFalse(again.IsFiltered);
        Assert.AreEqual(ArchiveSort.ArchiveDate, again.SortChoice);
        CollectionAssert.AreEqual(AllFour, Titles(again));
    }

    // D-02: the sort control is one Tab stop named "Sort by"; Relevance is disabled without free text; Right and Left switch the
    // segment and keep the keyboard focus on the chosen one.
    [TestMethod, TestCategory("Wpf")]
    public void SortBy_IsOneTabStop_AndLeftRightSwitchTheSegment()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 900);
            window.Activate();
            try
            {
                var sortBy = WpfTestHost.Find<FrameworkElement>(view, "Archive.SortBy");
                var date = WpfTestHost.Find<RadioButton>(view, "Archive.SortBy.ArchiveDate");
                var relevance = WpfTestHost.Find<RadioButton>(view, "Archive.SortBy.Relevance");
                Assert.AreEqual("Sort by", System.Windows.Automation.AutomationProperties.GetName(sortBy));
                Assert.AreEqual("Sort by", sortBy.ToolTip);
                Assert.AreEqual("Archive date", date.Content);
                Assert.AreEqual("Relevance", relevance.Content);
                Assert.IsTrue(date.IsChecked);
                Assert.IsFalse(relevance.IsEnabled, "no free text applied");

                page.FilterText = "rent";
                page.ApplyFilterCommand.Execute(null);
                WpfTestHost.DoEvents();
                Assert.IsTrue(relevance.IsEnabled);

                var search = WpfTestHost.Find<Button>(view, "Archive.FilterSearch");
                search.Focus();
                search.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                WpfTestHost.DoEvents();
                Assert.AreSame(date, FocusManager.GetFocusedElement(window), "Tab enters the control on the chosen segment");
                date.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                WpfTestHost.DoEvents();
                Assert.IsFalse(
                    FocusManager.GetFocusedElement(window) is DependencyObject next && sortBy.IsAncestorOf(next),
                    "the next Tab leaves the control: one Tab stop");

                date.Focus();
                WpfTestHost.PressKey(date, Key.Right);
                Assert.AreEqual(ArchiveSort.Relevance, page.SortChoice);
                Assert.IsTrue(relevance.IsChecked);
                Assert.AreSame(relevance, FocusManager.GetFocusedElement(window));
                CollectionAssert.AreEqual(RentByRelevance, Titles(page));

                WpfTestHost.PressKey(relevance, Key.Left);
                Assert.AreEqual(ArchiveSort.ArchiveDate, page.SortChoice);
                Assert.IsTrue(date.IsChecked);
                Assert.AreSame(date, FocusManager.GetFocusedElement(window));
                CollectionAssert.AreEqual(RentMatches, Titles(page));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-02: a click on a segment (IsChecked) chooses it; with no free text the arrows leave Archive date as it is.
    [TestMethod, TestCategory("Wpf")]
    public void ClickingASegment_ChoosesIt_AndArrowsDoNothingWhileRelevanceIsDisabled()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 900);
            try
            {
                var date = WpfTestHost.Find<RadioButton>(view, "Archive.SortBy.ArchiveDate");
                var relevance = WpfTestHost.Find<RadioButton>(view, "Archive.SortBy.Relevance");

                WpfTestHost.PressKey(date, Key.Right);
                Assert.AreEqual(ArchiveSort.ArchiveDate, page.SortChoice);

                page.FilterText = "rent";
                page.ApplyFilterCommand.Execute(null);
                WpfTestHost.DoEvents();
                relevance.IsChecked = true;
                WpfTestHost.DoEvents();
                Assert.AreEqual(ArchiveSort.Relevance, page.SortChoice);
                Assert.IsFalse(date.IsChecked);

                page.ClearFilterCommand.Execute(null);
                WpfTestHost.DoEvents();
                Assert.IsTrue(date.IsChecked, "Clear resets the control to Archive date");
                Assert.IsFalse(relevance.IsChecked);
                Assert.IsFalse(relevance.IsEnabled);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-01: the field with its prompt, the search button, and the "x" only while there is text.
    [TestMethod, TestCategory("Wpf")]
    public void TheField_ShowsItsPrompt_AndTheXOnlyWhileItHasText()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 900);
            try
            {
                var box = WpfTestHost.Find<TextBox>(view, "Archive.FilterField");
                Assert.AreEqual("Filter by text or #tag", box.Tag);
                Assert.AreEqual("Filter by text or #tag", System.Windows.Automation.AutomationProperties.GetName(box));
                Assert.IsTrue(WpfTestHost.Exists(view, "Archive.FilterSearch"));
                Assert.IsFalse(WpfTestHost.Exists(view, "Archive.FilterClear"));

                box.Text = "rent";
                WpfTestHost.DoEvents();
                Assert.IsTrue(WpfTestHost.Exists(view, "Archive.FilterClear"));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Enter in the field filters (registry binding Archive.Filter); Esc clears (Archive.Filter:Clear).
    [TestMethod, TestCategory("Wpf")]
    public void Enter_Filters_AndEsc_Clears()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 900);
            try
            {
                var box = WpfTestHost.Find<TextBox>(view, "Archive.FilterField");
                box.Text = "rent";
                WpfTestHost.DoEvents();
                CollectionAssert.AreEqual(AllFour, Titles(page), "typing is not live");

                WpfTestHost.PressKey(box, Key.Enter);
                CollectionAssert.AreEqual(RentMatches, Titles(page));

                WpfTestHost.PressKey(box, Key.Escape);
                Assert.AreEqual("", box.Text);
                CollectionAssert.AreEqual(AllFour, Titles(page));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // The circular search button filters; the "x" clears.
    [TestMethod, TestCategory("Wpf")]
    public void TheSearchButton_Filters_AndTheX_Clears()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 900);
            try
            {
                WpfTestHost.Find<TextBox>(view, "Archive.FilterField").Text = "#work";
                WpfTestHost.DoEvents();

                WpfTestHost.Click(WpfTestHost.Find<Button>(view, "Archive.FilterSearch"));
                CollectionAssert.AreEqual(WorkCarriers, Titles(page));

                WpfTestHost.Click(WpfTestHost.Find<Button>(view, "Archive.FilterClear"));
                CollectionAssert.AreEqual(AllFour, Titles(page));
                Assert.AreEqual("", page.FilterText);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // D-05, 4a: the two-line no-match message in place of the list, distinct from the empty ARCHIVE.
    [TestMethod, TestCategory("Wpf")]
    public void NoMatch_ShowsTheTwoLineMessage_InPlaceOfTheList()
    {
        using var fixture = SeededFixture();
        using var page = fixture.NewArchivePage();

        WpfTestHost.Run(() =>
        {
            var view = new ArchivePageView { DataContext = page };
            var window = WpfTestHost.Show(view, 1000, 900);
            try
            {
                Assert.IsFalse(WpfTestHost.Exists(view, "Archive.NoMatch"));

                page.FilterText = "#nope";
                page.ApplyFilterCommand.Execute(null);
                WpfTestHost.DoEvents();

                var block = WpfTestHost.Find<FrameworkElement>(view, "Archive.NoMatch");
                CollectionAssert.AreEqual(NoMatchTexts, TextsOf(block));
                Assert.IsFalse(WpfTestHost.Exists(view, "Archive.Empty"));
                Assert.IsFalse(WpfTestHost.Exists(view, "Archive.Cards"), "no card list in place of the message");
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static string[] TextsOf(DependencyObject root)
    {
        List<string> texts = [];
        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is TextBlock text)
            {
                texts.Add(text.Text);
            }

            texts.AddRange(TextsOf(child));
        }

        return [.. texts];
    }
}
