using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Startup;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The TAG section of the SETTINGS PAGE: Show SETTINGS PAGE steps 4 and 4a, SETT-01. The view-model cases run over a real
// LiteDB store through BacklogFixture; one Wpf case hosts the view for the automation ids and the badge colors.
[TestClass]
public sealed class SettingsTagListTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);
    private static readonly string[] OnlyErrands = ["errands"];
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
