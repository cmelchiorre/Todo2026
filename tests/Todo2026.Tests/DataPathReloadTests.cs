using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Services;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;
using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Change Data Path 3b, 7a and the D-28 reload: the switch writes settings.yaml, then the same MainWindow shows a freshly built
// composition root on the new Data Path, with the SETTINGS PAGE active. Every folder is a temp folder; the USER's settings.yaml
// and Data Path are never touched.
[TestClass]
public sealed class DataPathReloadTests
{
    // SETT-04 tracer (D-24, D-28): unavailable Data Path, a folder typed in the field, Enter.
    [TestMethod, TestCategory("Wpf")]
    public void Tracer_UnavailableDataPath_TypeAFolderWithData_Enter_ReplacesSettings_AndReloadsInTheSameWindow()
    {
        using var root = new TempFolder();
        var missing = root.Combine("gone", "Data");
        var target = root.Combine("restored");
        SeedStoreWithTag(target, "Kept", "#3F4FA0");

        RunReloader(root, missing, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            var firstServices = reloader.Services!;
            Assert.IsInstanceOfType<SettingsPageViewModel>(firstDashboard.ActivePage, "an unavailable Data Path starts on SETTINGS");
            Assert.IsFalse(Entry(firstDashboard, ActionRegistry.DashboardShowBacklog).IsEnabled);
            var bounds = (window.Left, window.Top, window.Width, window.Height, window.WindowState);

            var field = WpfTestHost.Find<TextBox>(window, "Settings.DataPath");
            field.Text = target;
            WpfTestHost.PressKey(field, Key.Enter);

            Assert.AreSame(window, reloader.Window, "the same window object is kept");
            Assert.AreEqual(bounds, (window.Left, window.Top, window.Width, window.Height, window.WindowState));
            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.AreNotSame(firstDashboard, dashboard, "the window shows the new composition root");
            Assert.IsInstanceOfType<SettingsPageViewModel>(dashboard.ActivePage, "SETTINGS stays the active page (7a)");
            Assert.IsTrue(Entry(dashboard, ActionRegistry.DashboardShowBacklog).IsEnabled, "BACKLOG is usable again");
            Assert.IsTrue(Entry(dashboard, ActionRegistry.DashboardShowArchive).IsEnabled, "ARCHIVE is usable again");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Settings"));

            var settings = SettingsFile.Load(locator.SettingsFilePath);
            Assert.AreEqual(SettingsLoadStatus.Valid, settings.Status);
            Assert.AreEqual(target, settings.StoredDataPath, "a folder outside the executable folder is stored absolute");
            Assert.AreEqual(target, reloader.Startup!.DataPath);

            Assert.ThrowsExactly<ObjectDisposedException>(() => firstServices.GetService(typeof(NotificationCenter)), "the old root is disposed");
            var tags = reloader.Services!.GetRequiredService<TagRepository>().GetAll();
            Assert.AreEqual(1, tags.Count, "the data of the new folder is loaded");
            Assert.AreEqual("Kept", tags[0].Name);
            Assert.AreEqual("#3F4FA0", tags[0].Color);
            Assert.IsFalse(Directory.Exists(missing), "nothing is created at the old location");

            // The window keys now run the commands of the new DASHBOARD.
            var commands = dashboard.CommandsByActionId.Values.ToHashSet();
            Assert.IsTrue(window.InputBindings.Count > 0);
            Assert.IsTrue(window.InputBindings.OfType<KeyBinding>().All(binding => commands.Contains(binding.Command)));
        });
    }

    // Change Data Path 3b: a new folder without data becomes an empty data store; a missing folder is created (Pitfall 21).
    [TestMethod, TestCategory("Wpf")]
    public void Switch_ToAFolderThatDoesNotExist_CreatesIt_AndAnEmptyStore()
    {
        using var root = new TempFolder();
        var missing = root.Combine("gone", "Data");
        var target = root.Combine("new", "Todo");

        RunReloader(root, missing, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var field = WpfTestHost.Find<TextBox>(window, "Settings.DataPath");
            field.Text = target;
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.ChangeDataPath"));

            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.IsTrue(Entry(dashboard, ActionRegistry.DashboardShowBacklog).IsEnabled);
            Assert.IsInstanceOfType<SettingsPageViewModel>(dashboard.ActivePage);
            Assert.IsTrue(File.Exists(Path.Combine(target, StoreFile.FileName)), "an empty store is created in the new folder");
            Assert.AreEqual(0, reloader.Services!.GetRequiredService<TagRepository>().GetAll().Count);
            Assert.AreEqual(target, SettingsFile.Load(locator.SettingsFilePath).StoredDataPath);
            Assert.AreEqual(0, Directory.GetFiles(target, "*.tmp").Length, "the write probe is gone");
            Assert.IsFalse(Directory.Exists(missing));
        });
    }

    // Change Data Path 7a: the new Data Path is kept, BACKLOG and ARCHIVE stay disabled and the cause is shown.
    [TestMethod, TestCategory("Wpf")]
    public void Switch_ToAFolderWhoseDataCannotBeRead_KeepsTheNewPath_AndStaysUnavailable_WithTheCause()
    {
        using var root = new TempFolder();
        var missing = root.Combine("gone", "Data");
        var target = root.Combine("damaged");
        Directory.CreateDirectory(target);
        var garbage = new byte[8192];
        new Random(20261130).NextBytes(garbage);
        File.WriteAllBytes(Path.Combine(target, StoreFile.FileName), garbage);

        RunReloader(root, missing, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var field = WpfTestHost.Find<TextBox>(window, "Settings.DataPath");
            field.Text = target;
            WpfTestHost.PressKey(field, Key.Enter);

            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.AreEqual(target, SettingsFile.Load(locator.SettingsFilePath).StoredDataPath, "the new Data Path is kept");
            Assert.IsFalse(Entry(dashboard, ActionRegistry.DashboardShowBacklog).IsEnabled);
            Assert.IsFalse(Entry(dashboard, ActionRegistry.DashboardShowArchive).IsEnabled);
            var page = (SettingsPageViewModel)dashboard.ActivePage!;
            Assert.IsTrue(page.IsDataPathUnavailable);
            Assert.AreEqual(StoreFailure.Damaged, page.UnavailableCause);
            Assert.AreEqual(target, page.DataPath);
            Assert.IsTrue(
                dashboard.Notifications.Any(notice => notice.Title == "Data Path unavailable" && notice.Detail.Contains(target, StringComparison.Ordinal)),
                "the unavailable notice names the new path");
            CollectionAssert.AreEqual(garbage, File.ReadAllBytes(Path.Combine(target, StoreFile.FileName)), "the foreign file is not touched");
        });
    }

    // D-25 2a: a refused target shows the three-part notice; settings.yaml and the session are untouched.
    [TestMethod, TestCategory("Wpf")]
    public void Change_WithABlankField_ShowsTheThreePartNotice_AndChangesNothing()
    {
        using var root = new TempFolder();
        var missing = root.Combine("gone", "Data");

        RunReloader(root, missing, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            var before = File.ReadAllBytes(locator.SettingsFilePath);
            var field = WpfTestHost.Find<TextBox>(window, "Settings.DataPath");
            field.Text = "   ";
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.ChangeDataPath"));

            Assert.AreSame(firstDashboard, window.DataContext, "no reload");
            var notice = firstDashboard.Notifications.Last();
            Assert.AreEqual("The Data Path was not changed", notice.Title);
            Assert.AreEqual("The Data Path is blank. Your data is unchanged.", notice.Detail);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(locator.SettingsFilePath));
        });
    }

    // D-28: the reload starts a new, empty session history and posts its notices to the NEW NotificationCenter (Pitfall 23).
    [TestMethod, TestCategory("Wpf")]
    public void Reload_StartsAnEmptySessionHistory_AndPostsItsNoticesToTheNewNotificationCenter()
    {
        using var root = new TempFolder();
        var dataFolder = root.Combine("data");
        Directory.CreateDirectory(dataFolder);

        RunReloader(root, dataFolder, (reloader, _) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            Assert.IsInstanceOfType<BacklogPageViewModel>(firstDashboard.ActivePage, "a ready store starts on the BACKLOG");
            reloader.Services!.GetRequiredService<TagService>().CreateOrRecolor("Work", "#3F4FA0");
            Assert.IsTrue(reloader.Services!.GetRequiredService<ChangeHistory>().CanUndo);

            reloader.Reload(ActionRegistry.DashboardShowSetting.Id, [new StartupNotice("Reloaded", "A notice of the reload.")]);

            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.IsInstanceOfType<SettingsPageViewModel>(dashboard.ActivePage, "the requested initial page is shown");
            var history = reloader.Services!.GetRequiredService<ChangeHistory>();
            Assert.IsFalse(history.CanUndo, "a reload starts an empty session history");
            Assert.IsFalse(history.CanRedo);
            Assert.IsTrue(dashboard.Notifications.Any(notice => notice.Title == "Reloaded" && notice.Detail == "A notice of the reload."));
            Assert.IsFalse(firstDashboard.Notifications.Any(notice => notice.Title == "Reloaded"), "nothing is posted to the old root");
            Assert.AreEqual("Work", reloader.Services!.GetRequiredService<TagRepository>().GetAll().Single().Name, "the committed data is kept");
        });
    }

    // D-24: Browse opens the folder picker at the text of the field; the chosen folder fills the field, a cancel changes nothing.
    [TestMethod, TestCategory("Unit")]
    public void Browse_StartsAtTheFieldText_AndFillsTheFieldWithTheChosenFolder()
    {
        using var fixture = BacklogFixture.Create(new DateOnly(2026, 11, 30));
        var dialogs = new FakeFileDialogs { FolderAnswer = @"E:\Chosen" };
        using var page = new SettingsPageViewModel(
            UnavailableStartup(@"D:\Gone"), fixture.SessionHistory, fixture.Dialogs, fixture.Notifications, fileDialogs: dialogs);
        page.DataPathText = @"D:\Typed";

        Assert.IsTrue(page.BrowseCommand.CanExecute(null));
        page.BrowseCommand.Execute(null);

        Assert.AreEqual(1, dialogs.FolderPicks.Count);
        Assert.AreEqual(@"D:\Typed", dialogs.FolderPicks[0].InitialFolder);
        Assert.AreEqual(@"E:\Chosen", page.DataPathText);
    }

    [TestMethod, TestCategory("Unit")]
    public void Browse_Cancelled_LeavesTheFieldUnchanged()
    {
        using var fixture = BacklogFixture.Create(new DateOnly(2026, 11, 30));
        var dialogs = new FakeFileDialogs { FolderAnswer = null };
        using var page = new SettingsPageViewModel(
            UnavailableStartup(@"D:\Gone"), fixture.SessionHistory, fixture.Dialogs, fixture.Notifications, fileDialogs: dialogs);

        page.BrowseCommand.Execute(null);

        Assert.AreEqual(1, dialogs.FolderPicks.Count);
        Assert.AreEqual(@"D:\Gone", page.DataPathText, "the field still shows the full current Data Path");
    }

    [TestMethod, TestCategory("Unit")]
    public void Browse_WithoutAFileDialogSeam_IsDisabled()
    {
        using var fixture = BacklogFixture.Create(new DateOnly(2026, 11, 30));
        using var page = new SettingsPageViewModel(UnavailableStartup(@"D:\Gone"), fixture.SessionHistory, fixture.Dialogs, fixture.Notifications);

        Assert.IsFalse(page.BrowseCommand.CanExecute(null));
    }

    // ui-ux-specs 2.6 / D-24: the row is field, Browse (folder-open icon, tooltip "Browse"), Change.
    [TestMethod, TestCategory("Wpf")]
    public void DataPathRow_IsTheField_ThenBrowse_ThenChange()
    {
        using var root = new TempFolder();

        RunReloader(root, root.Combine("gone"), (reloader, _) =>
        {
            var window = reloader.Window!;
            var field = WpfTestHost.Find<TextBox>(window, "Settings.DataPath");
            var browse = WpfTestHost.Find<Button>(window, "Settings.Browse");
            var change = WpfTestHost.Find<Button>(window, "Settings.ChangeDataPath");

            Assert.AreEqual("Data Path", field.Tag, "the placeholder");
            Assert.IsFalse(field.IsReadOnly);
            Assert.AreEqual("Browse", browse.ToolTip);
            Assert.AreEqual("Browse", System.Windows.Automation.AutomationProperties.GetName(browse));
            Assert.IsTrue(browse.IsEnabled);
            Assert.AreEqual("Change", change.Content);
            var fieldRight = field.TranslatePoint(new Point(field.ActualWidth, 0), window).X;
            var browseLeft = browse.TranslatePoint(new Point(0, 0), window).X;
            var browseRight = browse.TranslatePoint(new Point(browse.ActualWidth, 0), window).X;
            var changeLeft = change.TranslatePoint(new Point(0, 0), window).X;
            Assert.IsTrue(fieldRight <= browseLeft && browseRight <= changeLeft, "field, Browse, Change from left to right");
        });
    }

    // Assumption delta (one Data Path per root, D-28): after a switch the new root resolves managed files under the new Data
    // Path, and the old root cannot be used any more.
    [TestMethod, TestCategory("Wpf")]
    public void AfterASwitch_TheNewRootResolvesUnderTheNewDataPath_AndTheOldRootIsDisposed()
    {
        using var root = new TempFolder();
        var first = root.Combine("first");
        var second = root.Combine("second");
        Directory.CreateDirectory(first);
        Directory.CreateDirectory(second);
        const string Managed = @"Files\2026\11\a.txt";

        RunReloader(root, first, (reloader, _) =>
        {
            var oldServices = reloader.Services!;
            Assert.AreEqual(Path.Combine(first, Managed), oldServices.GetRequiredService<ManagedFileStore>().Resolve(Managed));

            var written = reloader.SwitchDataPath(second);

            Assert.AreEqual(SettingsWriteOutcome.Replaced, written.Outcome);
            Assert.AreNotSame(oldServices, reloader.Services);
            Assert.AreEqual(Path.Combine(second, Managed), reloader.Services!.GetRequiredService<ManagedFileStore>().Resolve(Managed));
            Assert.AreEqual(second, reloader.Services!.GetRequiredService<StartupResult>().DataPath);
            Assert.ThrowsExactly<ObjectDisposedException>(() => oldServices.GetRequiredService<ManagedFileStore>());
        });
    }

    // Start APPLICATION 3b, kept by the reloader: the store opens but the first page cannot be read (a malformed record). The
    // root and the database are disposed and the start degrades to the unavailable flow, SETTINGS active, exactly as before.
    [TestMethod, TestCategory("Wpf")]
    public void Start_OnAStoreWhoseFirstPageCannotBeRead_DegradesToTheUnavailableFlow()
    {
        using var root = new TempFolder();
        var dataFolder = root.Combine("data");
        SeedMalformedItem(dataFolder);

        RunReloader(root, dataFolder, (reloader, _) =>
        {
            AssertDegraded(reloader, dataFolder);
        });
    }

    // The same degrade when the first page of a RELOAD throws: the reloader never leaves the window on a broken root.
    [TestMethod, TestCategory("Wpf")]
    public void Reload_OntoAStoreWhoseFirstPageCannotBeRead_DegradesToTheUnavailableFlow()
    {
        using var root = new TempFolder();
        var good = root.Combine("good");
        Directory.CreateDirectory(good);
        var broken = root.Combine("broken");
        SeedMalformedItem(broken);

        RunReloader(root, good, (reloader, locator) =>
        {
            Assert.AreEqual(StoreStatus.Ready, reloader.Startup!.Status);
            Assert.AreEqual(
                SettingsWriteOutcome.Replaced,
                SettingsFile.Replace(locator.SettingsFilePath, DataPathResolver.ToStored(broken, reloader.BaseDirectory)).Outcome);

            reloader.Reload(ActionRegistry.DashboardShowBacklog.Id, []);

            AssertDegraded(reloader, broken);
        });
    }

    private static void AssertDegraded(AppReloader reloader, string dataFolder)
    {
        var dashboard = (DashboardViewModel)reloader.Window!.DataContext;
        Assert.AreEqual(StoreStatus.Unavailable, reloader.Startup!.Status);
        Assert.IsNull(reloader.Startup.Database, "the degraded start holds no database");
        Assert.AreEqual(StoreFailure.Damaged, reloader.Startup.UnavailableCause);
        Assert.IsInstanceOfType<SettingsPageViewModel>(dashboard.ActivePage, "SETTINGS is active");
        Assert.IsFalse(Entry(dashboard, ActionRegistry.DashboardShowBacklog).IsEnabled);
        Assert.IsFalse(Entry(dashboard, ActionRegistry.DashboardShowArchive).IsEnabled);
        Assert.IsTrue(dashboard.Notifications.Any(notice => notice.Title == "Data Path unavailable" && notice.Detail.Contains(dataFolder, StringComparison.Ordinal)));

        // The data file was released: it can be opened exclusively again.
        using var reopened = new FileStream(Path.Combine(dataFolder, StoreFile.FileName), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    }

    private static void SeedMalformedItem(string folder)
    {
        using var store = StoreFile.OpenOrCreate(folder, mayCreateFolder: true);
        store.Database!.GetCollection(StoreCollections.Items).Insert(
            new LiteDB.BsonDocument { ["_id"] = Guid.NewGuid(), ["Status"] = "Open", ["CreatedDate"] = "not-a-date" });
    }

    private static StartupResult UnavailableStartup(string dataPath) => new()
    {
        SettingsFilePath = "settings.yaml",
        StoredDataPath = dataPath,
        DataPath = dataPath,
        IsFirstRun = false,
        Status = StoreStatus.Unavailable,
        UnavailableCause = StoreFailure.FolderMissing,
        Notices = [],
    };

    private static NavigationEntry Entry(DashboardViewModel dashboard, ActionDefinition action) =>
        dashboard.Entries.Single(entry => entry.ActionId == action.Id);

    private static void SeedStoreWithTag(string folder, string name, string color)
    {
        using var seed = StoreFile.OpenOrCreate(folder, mayCreateFolder: true);
        new TagRepository(seed.Database!).Insert(Tag.Create(name, color));
    }

    // A started reloader on the WPF thread: settings.yaml under a temp APPDATA root points at storedDataPath, the base directory is
    // a temp folder. The window is closed and the reloader disposed afterwards, so the temp folders can be deleted.
    internal static void RunReloader(TempFolder root, string storedDataPath, Action<AppReloader, SettingsLocator> body)
    {
        var locator = new SettingsLocator(root.Combine("appdata"));
        var baseDirectory = root.Combine("base");
        Directory.CreateDirectory(baseDirectory);
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locator.SettingsFilePath, storedDataPath).Outcome);

        WpfTestHost.Run(() =>
        {
            using var reloader = new AppReloader(locator, baseDirectory);
            reloader.Start();
            try
            {
                WpfTestHost.DoEvents();
                body(reloader, locator);
            }
            finally
            {
                if (reloader.Window is { } window && PresentationSource.FromVisual(window) is not null)
                {
                    window.Close();
                }
            }
        });
    }
}
