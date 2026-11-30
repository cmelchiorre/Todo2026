using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Services;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;
using Todo2026.Core.Archive;
using Todo2026.Core.Backlog;
using Todo2026.Core.History;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class CompositionRootTests
{
    [TestMethod, TestCategory("Unit")]
    public void Ready_RegistersTheStartupLiteDatabaseAsTheOnlyInstance()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);

            var first = provider.GetRequiredService<LiteDatabase>();
            var second = provider.GetRequiredService<LiteDatabase>();

            Assert.AreSame(startup.Database, first);
            Assert.AreSame(first, second);
            Assert.IsNotNull(provider.GetRequiredService<BacklogPageViewModel>());
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    // Open LINK (D-01, D-04, D-17): one opener for the run, over the shell launcher and the Windows association query. Resolving
    // them launches nothing.
    [TestMethod, TestCategory("Unit")]
    public void Ready_RegistersOneTargetOpener_OverTheShell()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);

            var opener = provider.GetRequiredService<TargetOpener>();

            Assert.AreSame(opener, provider.GetRequiredService<TargetOpener>());
            Assert.IsInstanceOfType<ShellTargetLauncher>(provider.GetRequiredService<ITargetLauncher>());
            Assert.IsInstanceOfType<ShellFileAssociation>(provider.GetRequiredService<IFileAssociation>());
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Ready_ResolvesDashboardStartingOnBacklog()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);

            var dashboard = provider.GetRequiredService<DashboardViewModel>();

            Assert.IsTrue(dashboard.Entries.All(entry => entry.IsEnabled));
            Assert.IsInstanceOfType<BacklogPageViewModel>(dashboard.ActivePage);
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Ready_DashboardCanShowAndCloseTheItemPage()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);
            var item = provider.GetRequiredService<BacklogService>().Create("Pay rent", "Monthly");
            var dashboard = provider.GetRequiredService<DashboardViewModel>();

            dashboard.ShowItemPage(item.Id);

            var page = dashboard.ActivePage as ItemPageViewModel;
            Assert.IsNotNull(page);
            Assert.AreEqual("Pay rent", page.Title);
            Assert.IsFalse(dashboard.IsMenuVisible);

            dashboard.CloseItemPage();

            var backlog = dashboard.ActivePage as BacklogPageViewModel;
            Assert.IsNotNull(backlog);
            Assert.AreEqual("Pay rent", backlog.Items[0].Title);
            Assert.IsTrue(dashboard.IsMenuVisible);
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    // Open ITEM for Viewing (ARCH-02, Pitfall 8): the ready root's view-page factory builds a read-only page, Close returns to a
    // fresh ARCHIVE PAGE, and the BACKLOG path still builds an editable one.
    [TestMethod, TestCategory("Unit")]
    public void Ready_DashboardCanShowAndCloseAViewedItem()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);
            var backlog = provider.GetRequiredService<BacklogService>();
            var item = backlog.Create("Pay rent", "Monthly");
            backlog.Archive(item.Id);
            var dashboard = provider.GetRequiredService<DashboardViewModel>();
            dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].Execute(null);
            var archiveBefore = dashboard.ActivePage as ArchivePageViewModel;
            Assert.IsNotNull(archiveBefore);

            dashboard.ShowItemPage(item.Id, ItemPageMode.Viewing);

            var page = dashboard.ActivePage as ItemPageViewModel;
            Assert.IsNotNull(page);
            Assert.IsTrue(page.IsReadOnly, "the view-page factory builds a read-only page");
            Assert.AreEqual("Pay rent", page.Title);
            Assert.IsFalse(dashboard.IsMenuVisible);

            dashboard.CloseItemPage();

            var archive = dashboard.ActivePage as ArchivePageViewModel;
            Assert.IsNotNull(archive);
            Assert.AreNotSame(archiveBefore, archive, "a fresh ARCHIVE PAGE");
            Assert.AreEqual(item.Id, archive.Items.Single().Id);
            Assert.IsTrue(dashboard.IsMenuVisible);

            var open = backlog.Create("Call the bank", "");
            dashboard.ShowItemPage(open.Id);
            Assert.IsFalse(((ItemPageViewModel)dashboard.ActivePage!).IsReadOnly, "the editable factory is unchanged");
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Ready_ResolvesBacklogServiceAndDialogHost()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);

            var service = provider.GetRequiredService<BacklogService>();
            var host = provider.GetRequiredService<DialogHost>();

            Assert.AreSame(service, provider.GetRequiredService<BacklogService>());
            Assert.AreSame(host, provider.GetRequiredService<DialogHost>());
            Assert.AreSame(host, provider.GetRequiredService<DashboardViewModel>().Dialogs);
            Assert.AreSame(TimeProvider.System, provider.GetRequiredService<TimeProvider>());
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Ready_ResolvesTagServiceAndTagRepository()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);

            var service = provider.GetRequiredService<TagService>();

            Assert.AreSame(service, provider.GetRequiredService<TagService>());
            Assert.IsNotNull(provider.GetRequiredService<TagRepository>());
            Assert.AreEqual(TagWriteResult.Created, service.CreateOrRecolor("work", "#E3EBFB"));
            Assert.AreEqual(1, provider.GetRequiredService<ChangeHistory>().UndoCount);
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Unavailable_HasNoTagService()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        var missing = baseDirectory.Combine("gone");
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locator.SettingsFilePath, missing).Outcome);
        var startup = new StartupCoordinator(locator, baseDirectory.Path).Run();

        using var provider = CompositionRoot.Build(startup);

        Assert.IsNull(provider.GetService<TagService>());
        Assert.IsNull(provider.GetService<TagRepository>());
    }

    [TestMethod, TestCategory("Unit")]
    public void Ready_ArchiveAndSettingsPagesShareTheDashboardSessionHistory()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);
            var dashboard = provider.GetRequiredService<DashboardViewModel>();
            var shared = provider.GetRequiredService<SessionHistoryCommands>();

            Assert.AreSame(shared, dashboard.SessionHistory);
            Assert.AreSame(shared, ((BacklogPageViewModel)dashboard.ActivePage!).History);
            using var archive = (ArchivePageViewModel)dashboard.Entries
                .Single(entry => entry.ActionId == ActionRegistry.DashboardShowArchive.Id).CreatePage!();
            Assert.AreSame(shared, archive.History);
            Assert.AreSame(shared, provider.GetRequiredService<SettingsPageViewModel>().History);
            // D-04/D-15: the Undo shortcut is a router, no longer the session command object; on the BACKLOG it follows it.
            var undoShortcut = dashboard.CommandsByActionId["Undo"];
            Assert.IsFalse(undoShortcut.CanExecute(null), "CommandsByActionId[\"Undo\"] cannot execute on a fresh BACKLOG");
            Assert.AreEqual(shared.UndoCommand.CanExecute(null), undoShortcut.CanExecute(null), "like SessionHistory.UndoCommand");
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void SessionHistory_IsEmptyAtStart()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);

            var history = provider.GetRequiredService<ChangeHistory>();

            Assert.AreEqual(0, history.UndoCount);
            Assert.AreEqual(0, history.RedoCount);
            Assert.AreEqual(ChangeHistory.DefaultCapacity, history.Capacity);
            Assert.AreSame(history, provider.GetRequiredService<ChangeHistory>());
            var commands = provider.GetRequiredService<SessionHistoryCommands>();
            Assert.IsFalse(commands.UndoCommand.CanExecute(null));
            Assert.IsFalse(commands.RedoCommand.CanExecute(null));
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Unavailable_SettingsPageStillGetsTheSessionHistory()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        var missing = baseDirectory.Combine("gone");
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locator.SettingsFilePath, missing).Outcome);
        var startup = new StartupCoordinator(locator, baseDirectory.Path).Run();

        using var provider = CompositionRoot.Build(startup);

        var dashboard = provider.GetRequiredService<DashboardViewModel>();
        var settings = (SettingsPageViewModel)dashboard.ActivePage!;
        Assert.AreSame(dashboard.SessionHistory, settings.History);
    }

    // Pitfall 7: the ARCHIVE page is disposable (it listens to the session history), so the root never resolves it (the root
    // would keep every page alive); each activation creates a fresh page through ActivatorUtilities, which the DASHBOARD disposes.
    [TestMethod, TestCategory("Unit")]
    public void Ready_ArchivePage_IsCreatedPerActivation_NeverResolvedFromTheRoot()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);
            var dashboard = provider.GetRequiredService<DashboardViewModel>();
            var factory = dashboard.Entries.Single(entry => entry.ActionId == ActionRegistry.DashboardShowArchive.Id).CreatePage!;

            using var first = (ArchivePageViewModel)factory();
            using var second = (ArchivePageViewModel)factory();

            Assert.AreNotSame(first, second);
            Assert.IsNull(provider.GetService<ArchivePageViewModel>(), "no root registration of the ARCHIVE page");
            Assert.AreSame(provider.GetRequiredService<ArchiveService>(), provider.GetRequiredService<ArchiveService>());
            Assert.IsTrue(first.IsEmpty, "a new store has no ARCHIVED ITEM");
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Unavailable_HasNoArchiveService_AndNoArchivePageFactory()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        var missing = baseDirectory.Combine("gone");
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locator.SettingsFilePath, missing).Outcome);
        var startup = new StartupCoordinator(locator, baseDirectory.Path).Run();

        using var provider = CompositionRoot.Build(startup);

        Assert.IsNull(provider.GetService<ArchiveService>());
        var archive = provider.GetRequiredService<DashboardViewModel>().Entries
            .Single(entry => entry.ActionId == ActionRegistry.DashboardShowArchive.Id);
        Assert.IsNull(archive.CreatePage);
    }

    [TestMethod, TestCategory("Unit")]
    public void Unavailable_HasNoBacklogService_ButHasDialogHost()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        var missing = baseDirectory.Combine("gone");
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locator.SettingsFilePath, missing).Outcome);
        var startup = new StartupCoordinator(locator, baseDirectory.Path).Run();

        using var provider = CompositionRoot.Build(startup);

        Assert.IsNull(provider.GetService<BacklogService>());
        Assert.IsNotNull(provider.GetService<DialogHost>());
        Assert.IsNotNull(provider.GetService<TimeProvider>());
    }

    [TestMethod, TestCategory("Unit")]
    public void Unavailable_ResolvesDashboardOnSettings_WithBacklogAndArchiveDisabled_AndNoLiteDatabase()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        var missing = baseDirectory.Combine("gone");
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locator.SettingsFilePath, missing).Outcome);
        var startup = new StartupCoordinator(locator, baseDirectory.Path).Run();
        Assert.AreEqual(StoreStatus.Unavailable, startup.Status);

        using var provider = CompositionRoot.Build(startup);

        var dashboard = provider.GetRequiredService<DashboardViewModel>();
        var byId = dashboard.Entries.ToDictionary(entry => entry.ActionId);
        Assert.IsFalse(byId[ActionRegistry.DashboardShowBacklog.Id].IsEnabled);
        Assert.IsFalse(byId[ActionRegistry.DashboardShowArchive.Id].IsEnabled);
        Assert.IsTrue(byId[ActionRegistry.DashboardShowSetting.Id].IsEnabled);
        Assert.IsInstanceOfType<SettingsPageViewModel>(dashboard.ActivePage);
        Assert.IsNull(provider.GetService<LiteDatabase>());
    }

    [TestMethod, TestCategory("Unit")]
    public void Unavailable_BacklogAndArchiveShortcutsCannotExecute_SettingsIsActive()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        var missing = baseDirectory.Combine("gone");
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locator.SettingsFilePath, missing).Outcome);
        var startup = new StartupCoordinator(locator, baseDirectory.Path).Run();

        using var provider = CompositionRoot.Build(startup);

        var dashboard = provider.GetRequiredService<DashboardViewModel>();
        Assert.IsFalse(dashboard.CommandsByActionId[ActionRegistry.DashboardShowBacklog.Id].CanExecute(null));
        Assert.IsFalse(dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].CanExecute(null));
        Assert.IsTrue(dashboard.CommandsByActionId[ActionRegistry.DashboardShowSetting.Id].CanExecute(null));
        var settings = dashboard.ActivePage as SettingsPageViewModel;
        Assert.IsNotNull(settings);
        Assert.IsFalse(settings.IsDataPathAvailable);
        Assert.IsTrue(settings.IsDataPathUnavailable);
    }
}
