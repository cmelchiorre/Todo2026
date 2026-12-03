using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Core.Backlog;
using Todo2026.Core.History;
using Todo2026.Core.Links;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Change Data Path on an available Data Path (SETT-02, SETT-03; D-25, D-27, D-28): the "Move data?" confirmation, the busy
// dialog, the move through the AppReloader and the reload in the same window. Temp folders only.
[TestClass]
public sealed class DataPathMoveFlowTests
{
    private const string ManagedFile = @"Files\2026\11\note-a.docx";

    // SETT-02 tracer: type an empty folder, Change, Move: the data is moved and the app reloads in the same window.
    [TestMethod, TestCategory("Wpf")]
    public void Tracer_AvailableDataPath_ChangeThenMove_MovesTheData_AndReloadsInTheSameWindow()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("moved");
        Directory.CreateDirectory(target);

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            var titlesBefore = SeedItemsTagAndFile(reloader, old);
            Assert.IsTrue(reloader.Services!.GetRequiredService<ChangeHistory>().CanUndo);
            var managedBytes = File.ReadAllBytes(Path.Combine(old, ManagedFile));

            var seen = new List<DialogViewModel>();
            firstDashboard.Dialogs.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(DialogHost.Current) && firstDashboard.Dialogs.Current is { } current)
                {
                    seen.Add(current);
                }
            };

            var change = OpenSettingsAndType(window, firstDashboard, target);
            Assert.IsTrue(change.IsEnabled, "Change is enabled for an available Data Path (D-24)");
            WpfTestHost.Click(change);

            var question = firstDashboard.Dialogs.Current as ConfirmationDialogViewModel;
            Assert.IsNotNull(question, "the Move confirmation is shown");
            Assert.AreEqual("Move data?", question.Heading);
            Assert.AreEqual($"Todo2026 will move all its data from {old} to {target}.", question.Message);
            Assert.AreEqual("Move", question.ConfirmLabel);
            Assert.IsFalse(question.FocusCancelFirst, "Move is the primary button with the initial focus");

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
            var busy = seen.OfType<BusyDialogViewModel>().SingleOrDefault();
            Assert.IsNotNull(busy, "the busy dialog is shown while the data moves");
            Assert.AreEqual("Move data", busy.Heading);
            Assert.AreEqual("Moving data…", busy.Message);
            Assert.IsTrue(PumpUntil(() => busy.IsCompleted), "the move completes");

            Assert.AreSame(window, reloader.Window, "the same window object is kept");
            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.AreNotSame(firstDashboard, dashboard, "the window shows the new composition root");
            Assert.IsInstanceOfType<SettingsPageViewModel>(dashboard.ActivePage, "SETTINGS stays the active page");
            Assert.AreEqual(target, SettingsFile.Load(locator.SettingsFilePath).StoredDataPath, "settings.yaml names the new folder");
            Assert.AreEqual(target, reloader.Startup!.DataPath);

            var services = reloader.Services!;
            CollectionAssert.AreEqual(titlesBefore, services.GetRequiredService<BacklogRepository>().GetOrderedBacklog().Select(item => item.Title).ToList(), "same BACKLOG order");
            Assert.AreEqual("Work", services.GetRequiredService<TagRepository>().GetAll().Single().Name);
            CollectionAssert.AreEqual(managedBytes, File.ReadAllBytes(Path.Combine(target, ManagedFile)), "the managed file moved");
            Assert.IsFalse(services.GetRequiredService<ChangeHistory>().CanUndo, "the session history is empty after the move");

            Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.FileName)), "the old store is gone");
            Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.LogFileName)));
            Assert.IsFalse(Directory.Exists(Path.Combine(old, "Files")), "the old Files tree is gone");
        });
    }

    // SETT-02 tracer of 3a (D-26, D-28): a store with no ITEM, no TAG and only empty folders under Files changes without a
    // question and without a copy. settings.yaml names the new folder, the app reloads on a new empty store there with SETTINGS
    // active and an empty session history, and the empty store at the old location is removed without a notice.
    [TestMethod, TestCategory("Wpf")]
    public void Tracer_NoData_Change_AsksNothing_ReloadsOnAnEmptyStoreInTheNewFolder_AndRemovesTheOldEmptyStore()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(Path.Combine(old, "Files", "2026", "11"));
        var unrelated = Path.Combine(old, "notes.txt");
        File.WriteAllText(unrelated, "the USER's own file");
        var target = root.Combine("new", "Data");

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            Assert.IsTrue(File.Exists(Path.Combine(old, StoreFile.FileName)), "the first run created an empty store");

            // A step that leaves no data behind: the session history has a step, the store holds nothing.
            var tags = reloader.Services!.GetRequiredService<TagService>();
            tags.CreateOrRecolor("Temp", "#3F4FA0");
            tags.Delete(tags.Find("Temp")!.Id);
            Assert.IsTrue(reloader.Services!.GetRequiredService<ChangeHistory>().CanUndo);

            var seen = RecordDialogs(firstDashboard);
            WpfTestHost.Click(OpenSettingsAndType(window, firstDashboard, target));
            WpfTestHost.DoEvents();
            Assert.AreEqual(0, seen.Count, "no confirmation and no busy dialog (3a)");
            Assert.IsTrue(PumpUntil(() => !ReferenceEquals(window.DataContext, firstDashboard)), "the app reloads");

            Assert.AreSame(window, reloader.Window, "the same window object is kept");
            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.IsInstanceOfType<SettingsPageViewModel>(dashboard.ActivePage, "SETTINGS stays the active page");
            Assert.IsTrue(dashboard.Entries.Single(entry => entry.ActionId == ActionRegistry.DashboardShowBacklog.Id).IsEnabled, "the BACKLOG is available");
            Assert.AreEqual(target, SettingsFile.Load(locator.SettingsFilePath).StoredDataPath, "settings.yaml names the new folder");
            Assert.AreEqual(target, reloader.Startup!.DataPath);
            Assert.AreEqual(StoreStatus.Ready, reloader.Startup.Status);

            var services = reloader.Services!;
            Assert.AreEqual(0, services.GetRequiredService<BacklogRepository>().GetOrderedBacklog().Count, "the BACKLOG is empty");
            Assert.IsFalse(services.GetRequiredService<ChangeHistory>().CanUndo, "the session history is empty (a new root)");
            Assert.IsTrue(File.Exists(Path.Combine(target, StoreFile.FileName)), "a new empty store is in the new folder");

            Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.FileName)), "the empty old store is removed");
            Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.LogFileName)));
            Assert.IsFalse(Directory.Exists(Path.Combine(old, "Files")), "the empty Files folders are removed");
            Assert.AreEqual("the USER's own file", File.ReadAllText(unrelated), "a file the application did not create stays");
            Assert.AreEqual(0, dashboard.Notifications.Count, "the removal of an empty store is silent");
        });
    }

    // D-26: one TAG that no ITEM carries is data, so the change goes through the Move confirmation.
    [TestMethod, TestCategory("Wpf")]
    public void Change_WithOneTagAndNoItem_AsksMoveData()
    {
        AssertAsksMoveData(services => services.GetRequiredService<TagService>().CreateOrRecolor("Work", "#3F4FA0"));
    }

    // D-26: one ARCHIVED ITEM is data too.
    [TestMethod, TestCategory("Wpf")]
    public void Change_WithOneArchivedItemOnly_AsksMoveData()
    {
        AssertAsksMoveData(services =>
        {
            var backlog = services.GetRequiredService<BacklogService>();
            backlog.Archive(backlog.Create("Done", "").Id);
        });
    }

    private static void AssertAsksMoveData(Action<IServiceProvider> seed)
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("new");

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var dashboard = (DashboardViewModel)window.DataContext;
            seed(reloader.Services!);
            var settingsBefore = File.ReadAllBytes(locator.SettingsFilePath);

            WpfTestHost.Click(OpenSettingsAndType(window, dashboard, target));

            var question = dashboard.Dialogs.Current as ConfirmationDialogViewModel;
            Assert.IsNotNull(question, "the Move confirmation is shown");
            Assert.AreEqual("Move data?", question.Heading);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Cancel"));
            Assert.AreSame(dashboard, window.DataContext, "no reload");
            CollectionAssert.AreEqual(settingsBefore, File.ReadAllBytes(locator.SettingsFilePath));
            Assert.IsTrue(File.Exists(Path.Combine(old, StoreFile.FileName)), "the store stays");
        });
    }

    private static List<DialogViewModel> RecordDialogs(DashboardViewModel dashboard)
    {
        var seen = new List<DialogViewModel>();
        dashboard.Dialogs.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(DialogHost.Current) && dashboard.Dialogs.Current is { } current)
            {
                seen.Add(current);
            }
        };
        return seen;
    }

    // D-25 2b: the current Data Path typed in another letter case with a trailing separator is the same folder.
    [TestMethod, TestCategory("Wpf")]
    public void Change_ToTheCurrentDataPath_IsRefused_AndChangesNothing()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            AssertRefused(reloader, locator, old.ToUpperInvariant() + "\\", "The new folder is the current Data Path. Your data is unchanged.");
        });
    }

    // D-25 2b: a folder inside the current Data Path is refused; the folder the 2a preparation created for it is taken back.
    [TestMethod, TestCategory("Wpf")]
    public void Change_ToAFolderInsideTheCurrentDataPath_IsRefused_AndTheCreatedFolderIsRemoved()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            AssertRefused(reloader, locator, Path.Combine(old, "Sub", "New"), "The new folder is inside the current Data Path. Your data is unchanged.");
            Assert.IsFalse(Directory.Exists(Path.Combine(old, "Sub")), "the folders the check created are gone");
        });
    }

    // D-25 2c, Pitfall 19: a target that holds data of Todo2026 is refused; its files are not touched.
    [TestMethod, TestCategory("Wpf")]
    public void Change_ToAFolderWithDataOfTodo2026_IsRefused_AndItsFilesAreUntouched()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("populated");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, StoreFile.LogFileName), "a stray log");
        var snapshot = DirectorySnapshot.Capture(target);

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            AssertRefused(reloader, locator, target, "The new folder already contains data of Todo2026. Your data is unchanged.");
            snapshot.AssertEqual(DirectorySnapshot.Capture(target));
        });
    }

    // D-25: 2b applies to the switch of an unavailable Data Path too (2c does not).
    [TestMethod, TestCategory("Wpf")]
    public void Switch_OfAnUnavailableDataPath_ToTheSameFolder_IsRefused_AndCreatesNothing()
    {
        using var root = new TempFolder();
        var missing = root.Combine("gone", "Data");

        DataPathReloadTests.RunReloader(root, missing, (reloader, locator) =>
        {
            AssertRefused(reloader, locator, missing, "The new folder is the current Data Path. Your data is unchanged.");
            Assert.IsFalse(Directory.Exists(root.Combine("gone")), "the folder created by the check is taken back");
        });
    }

    // 4a, Pitfall 20: Cancel moves nothing, puts the current path back in the field and removes the folder this run created.
    [TestMethod, TestCategory("Wpf")]
    public void Cancel_OnMoveData_ChangesNothing_ResetsTheField_AndRemovesTheCreatedFolder()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("new", "Deep");

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var dashboard = (DashboardViewModel)window.DataContext;
            SeedItemsTagAndFile(reloader, old);
            var settingsBefore = File.ReadAllBytes(locator.SettingsFilePath);
            var oldSnapshot = DirectorySnapshot.Capture(old);

            WpfTestHost.Click(OpenSettingsAndType(window, dashboard, target));
            Assert.IsInstanceOfType<ConfirmationDialogViewModel>(dashboard.Dialogs.Current);
            Assert.IsTrue(Directory.Exists(target), "the 2a preparation created the folder");
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Cancel"));

            Assert.IsFalse(dashboard.Dialogs.IsOpen);
            Assert.AreSame(dashboard, window.DataContext, "no reload");
            Assert.AreEqual(old, ((SettingsPageViewModel)dashboard.ActivePage!).DataPathText, "the field shows the current path again");
            Assert.IsFalse(Directory.Exists(root.Combine("new")), "the folders this run created are removed");
            CollectionAssert.AreEqual(settingsBefore, File.ReadAllBytes(locator.SettingsFilePath));
            oldSnapshot.AssertEqual(DirectorySnapshot.Capture(old));
            Assert.AreEqual(2, reloader.Services!.GetRequiredService<BacklogRepository>().GetOrderedBacklog().Count, "the store is still open and usable");
        });
    }

    // 4a, Pitfall 20: a target folder that existed before the run is never removed by Cancel.
    [TestMethod, TestCategory("Wpf")]
    public void Cancel_OnMoveData_KeepsATargetFolderThatExistedBefore()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("existing");
        Directory.CreateDirectory(target);

        DataPathReloadTests.RunReloader(root, old, (reloader, _) =>
        {
            var window = reloader.Window!;
            var dashboard = (DashboardViewModel)window.DataContext;
            SeedItemsTagAndFile(reloader, old);
            WpfTestHost.Click(OpenSettingsAndType(window, dashboard, target));
            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            WpfTestHost.DoEvents();

            Assert.IsTrue(Directory.Exists(target));
            Assert.AreEqual(old, ((SettingsPageViewModel)dashboard.ActivePage!).DataPathText);
        });
    }

    // Pitfall 13, 18: while the busy dialog is open the window cannot be closed, and Esc does not dismiss the dialog.
    [TestMethod, TestCategory("Wpf")]
    public void WhileTheBusyDialogIsOpen_TheWindowCannotBeClosed_AndEscapeDoesNothing()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);

        DataPathReloadTests.RunReloader(root, old, (reloader, _) =>
        {
            var window = reloader.Window!;
            var dashboard = (DashboardViewModel)window.DataContext;
            var busy = new BusyDialogViewModel("Move data", "Moving data…");
            var shown = dashboard.Dialogs.ShowAsync(busy);
            WpfTestHost.DoEvents();

            WpfTestHost.PressKey(WpfTestHost.Find<TextBlock>(window, "BusyDialog.Heading"), System.Windows.Input.Key.Escape);
            Assert.AreSame(busy, dashboard.Dialogs.Current, "Esc does nothing");
            Assert.IsFalse(busy.CancelCommand.CanExecute(null), "no generic dismissal can end the busy state");

            window.Close();
            WpfTestHost.DoEvents();
            Assert.IsNotNull(System.Windows.PresentationSource.FromVisual(window), "the close is cancelled while the move runs");
            Assert.IsTrue(window.IsVisible);

            busy.Finish();
            Assert.IsFalse(dashboard.Dialogs.IsOpen);
            Assert.IsTrue(shown.IsCompleted, "only the code that opened it completes it");
        });
    }

    // 5a in the real window: a managed file locked by another program makes the copy fail; everything is as before.
    [TestMethod, TestCategory("Wpf")]
    public void Move_WhenAFileIsLocked_RollsBack_ReloadsOnTheOldDataPath_AndSaysYourDataIsUnchanged()
    {
        using var root = new TempFolder();
        RunFailingMove(root, (old, _) => new FileStream(Path.Combine(old, ManagedFile), FileMode.Open, FileAccess.Read, FileShare.None));
    }

    // 5a: a copy whose verification fails (a copied file damaged between Copy and Verify) is rolled back the same way.
    [TestMethod, TestCategory("Wpf")]
    public void Move_WhenTheVerificationFails_RollsBack_ReloadsOnTheOldDataPath_AndSaysYourDataIsUnchanged()
    {
        using var root = new TempFolder();
        DataPathMover.AfterCopyForTests = copy => File.WriteAllBytes(copy.CreatedFiles[^1], []);
        try
        {
            RunFailingMove(root, (_, _) => null);
        }
        finally
        {
            DataPathMover.AfterCopyForTests = null;
        }
    }

    // D-27 5a (settings write), Pitfall 20: settings.yaml cannot be replaced after a verified copy. The copies go, the folder the
    // 2a preparation created inside the existing target goes (the target and its unrelated file stay), settings.yaml is
    // byte-identical and the app reloads on the old Data Path with "The data could not be moved". The fault is a handle that
    // shares reading only: the replace needs delete access and fails, while the reload can still read the file.
    [TestMethod, TestCategory("Wpf")]
    public void Move_WhenSettingsYamlCannotBeWritten_RollsBack_RemovesTheCreatedFolder_AndReloadsOnTheOldDataPath()
    {
        using var root = new TempFolder();
        var settingsPath = new SettingsLocator(root.Combine("appdata")).SettingsFilePath;
        RunFailingMove(
            root,
            (_, _) => new FileStream(settingsPath, FileMode.Open, FileAccess.Read, FileShare.Read),
            createdSubfolder: "Data",
            detailStart: "The settings file " + settingsPath + " could not be saved");
    }

    // D-27 step 5 failure: old data that cannot be deleted after a successful move does not undo the move. The app runs on the
    // new Data Path with all ITEMs and the new root lists the full path of every file left in the old folder.
    [TestMethod, TestCategory("Wpf")]
    public void Move_WhenOldDataCannotBeDeleted_KeepsTheMove_AndListsTheFilesLeftInTheOldFolder()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("new");
        var locked = Path.Combine(old, "Files", "2026", "11", "a.txt");
        FileStream? handle = null;

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            var titlesBefore = SeedItemsTagAndFile(reloader, old);
            File.WriteAllText(locked, "a managed file");
            var seen = RecordDialogs(firstDashboard);

            // Locked after the copy: the copy and its verification succeed, only the deletion of the old data meets the lock.
            DataPathMover.AfterCopyForTests = _ => handle = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read);
            try
            {
                WpfTestHost.Click(OpenSettingsAndType(window, firstDashboard, target));
                WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
                var busy = seen.OfType<BusyDialogViewModel>().Single();
                Assert.IsTrue(PumpUntil(() => busy.IsCompleted), "the move ends");
            }
            finally
            {
                DataPathMover.AfterCopyForTests = null;
                handle?.Dispose();
            }

            Assert.AreEqual(target, SettingsFile.Load(locator.SettingsFilePath).StoredDataPath, "the move stands");
            Assert.AreEqual(target, reloader.Startup!.DataPath);
            Assert.AreEqual(StoreStatus.Ready, reloader.Startup.Status);
            CollectionAssert.AreEqual(titlesBefore, reloader.Services!.GetRequiredService<BacklogRepository>().GetOrderedBacklog().Select(item => item.Title).ToList(), "all ITEMs are in the new folder");
            Assert.AreEqual("a managed file", File.ReadAllText(Path.Combine(target, "Files", "2026", "11", "a.txt")));
            Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.FileName)), "the rest of the old data is deleted");

            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.IsInstanceOfType<SettingsPageViewModel>(dashboard.ActivePage);
            Assert.AreEqual(1, dashboard.Notifications.Count, "one notice lists the files left in the old folder");
            var notice = dashboard.Notifications.Single();
            Assert.AreEqual("Some files were left in the old folder", notice.Title);
            Assert.AreEqual(locked + " Your data is in the new folder.", notice.Detail);
        });
    }

    // 5a when the rollback itself meets a lock (another program holds a copied file): the rest is removed, settings.yaml and the
    // old data are unchanged, and the 5a notice names the copied file left in the new folder so the USER can delete it.
    [TestMethod, TestCategory("Wpf")]
    public void Move_WhenACopiedFileCannotBeRemovedByTheRollback_NamesItInTheNotice()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("new");
        FileStream? handle = null;
        string? stuck = null;

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            var titlesBefore = SeedItemsTagAndFile(reloader, old);
            var settingsBefore = File.ReadAllBytes(locator.SettingsFilePath);
            var seen = RecordDialogs(firstDashboard);

            // The copied managed file is damaged (the verification fails) and held open (the rollback cannot delete it).
            DataPathMover.AfterCopyForTests = copy =>
            {
                stuck = copy.CreatedFiles[^1];
                File.WriteAllBytes(stuck, []);
                handle = new FileStream(stuck, FileMode.Open, FileAccess.Read, FileShare.None);
            };
            try
            {
                WpfTestHost.Click(OpenSettingsAndType(window, firstDashboard, target));
                WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
                var busy = seen.OfType<BusyDialogViewModel>().Single();
                Assert.IsTrue(PumpUntil(() => busy.IsCompleted), "the move ends");
            }
            finally
            {
                DataPathMover.AfterCopyForTests = null;
                handle?.Dispose();
            }

            CollectionAssert.AreEqual(settingsBefore, File.ReadAllBytes(locator.SettingsFilePath), "settings.yaml is unchanged");
            Assert.AreEqual(old, reloader.Startup!.DataPath);
            Assert.AreEqual(StoreStatus.Ready, reloader.Startup.Status);
            CollectionAssert.AreEqual(titlesBefore, reloader.Services!.GetRequiredService<BacklogRepository>().GetOrderedBacklog().Select(item => item.Title).ToList());
            Assert.IsFalse(File.Exists(Path.Combine(target, StoreFile.FileName)), "the rest of the copy is removed");
            Assert.IsTrue(File.Exists(stuck), "the held file could not be removed");

            var notice = ((DashboardViewModel)window.DataContext).Notifications.Last();
            Assert.AreEqual("The data could not be moved", notice.Title);
            Assert.AreEqual(
                "The copy could not be verified. Some copied files were left in the new folder: " + stuck + " Your data is unchanged.",
                notice.Detail);
        });
    }

    // Pitfall 22 in the real window: the parent of the current Data Path is a valid target. The store and the Files tree move up,
    // the old folder keeps the USER's file and loses only the old store and Files tree.
    [TestMethod, TestCategory("Wpf")]
    public void Move_ToTheParentOfTheCurrentDataPath_MovesTheDataUp_AndKeepsEveryOtherFile()
    {
        using var root = new TempFolder();
        var parent = root.Combine("parent");
        var old = Path.Combine(parent, "Data");
        Directory.CreateDirectory(old);
        var notes = Path.Combine(old, "notes.txt");
        File.WriteAllText(notes, "the USER's own file");
        var other = Path.Combine(parent, "other.txt");
        File.WriteAllText(other, "another file of the USER");

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            var titlesBefore = SeedItemsTagAndFile(reloader, old);
            var managedBytes = File.ReadAllBytes(Path.Combine(old, ManagedFile));
            var seen = RecordDialogs(firstDashboard);

            WpfTestHost.Click(OpenSettingsAndType(window, firstDashboard, parent));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
            var busy = seen.OfType<BusyDialogViewModel>().Single();
            Assert.IsTrue(PumpUntil(() => busy.IsCompleted), "the move ends");

            Assert.AreEqual(parent, SettingsFile.Load(locator.SettingsFilePath).StoredDataPath);
            Assert.AreEqual(parent, reloader.Startup!.DataPath);
            CollectionAssert.AreEqual(titlesBefore, reloader.Services!.GetRequiredService<BacklogRepository>().GetOrderedBacklog().Select(item => item.Title).ToList());
            Assert.IsTrue(File.Exists(Path.Combine(parent, StoreFile.FileName)), "the store is in the parent");
            CollectionAssert.AreEqual(managedBytes, File.ReadAllBytes(Path.Combine(parent, ManagedFile)), "the Files tree is in the parent");
            Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.FileName)), "the old store is gone");
            Assert.IsFalse(Directory.Exists(Path.Combine(old, "Files")), "the old Files tree is gone");
            Assert.AreEqual("the USER's own file", File.ReadAllText(notes), "the old folder keeps the USER's file");
            Assert.AreEqual("another file of the USER", File.ReadAllText(other));
            Assert.AreEqual(0, ((DashboardViewModel)window.DataContext).Notifications.Count, "a complete move posts no notice");
        });
    }

    // 3a with a settings.yaml that cannot be replaced: nothing changes. No reload, the folder 2a created is removed, the empty
    // store stays, and the notice says the Data Path was not changed.
    [TestMethod, TestCategory("Wpf")]
    public void NoData_Change_WhenSettingsYamlCannotBeWritten_ChangesNothing_AndSaysTheDataPathWasNotChanged()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("new", "Data");

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var dashboard = (DashboardViewModel)window.DataContext;
            var settingsBefore = File.ReadAllBytes(locator.SettingsFilePath);

            using (new FileStream(locator.SettingsFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                WpfTestHost.Click(OpenSettingsAndType(window, dashboard, target));
            }

            Assert.AreSame(dashboard, window.DataContext, "no reload");
            Assert.IsFalse(dashboard.Dialogs.IsOpen, "no confirmation (3a)");
            CollectionAssert.AreEqual(settingsBefore, File.ReadAllBytes(locator.SettingsFilePath));
            Assert.IsFalse(Directory.Exists(root.Combine("new")), "the folders the 2a preparation created are removed");
            Assert.IsTrue(File.Exists(Path.Combine(old, StoreFile.FileName)), "the store stays");
            var notice = dashboard.Notifications.Last();
            Assert.AreEqual("The Data Path was not changed", notice.Title);
            StringAssert.StartsWith(notice.Detail, "The settings file " + locator.SettingsFilePath + " could not be saved");
            StringAssert.EndsWith(notice.Detail, ". Your data is unchanged.");
            Assert.AreEqual(0, reloader.Services!.GetRequiredService<BacklogRepository>().GetOrderedBacklog().Count, "the store is still open");
        });
    }

    // CR-01: a junction under Files refuses the move before the question: nothing changes, and its target is untouched.
    [TestMethod, TestCategory("Wpf")]
    public void Change_WithAJunctionUnderFiles_AndData_IsRefused_AndChangesNothing()
    {
        AssertRefusedForAJunction(@"Files\link", withData: true);
    }

    // CR-01, 3a: a junction that holds only empty folders does not make 3a delete them.
    [TestMethod, TestCategory("Wpf")]
    public void Change_WithAJunctionUnderFiles_AndNoData_IsRefused_AndChangesNothing()
    {
        AssertRefusedForAJunction(@"Files\link", withData: false);
    }

    // CR-01: Files itself is a junction.
    [TestMethod, TestCategory("Wpf")]
    public void Change_WhenFilesIsAJunction_IsRefused_AndChangesNothing()
    {
        AssertRefusedForAJunction("Files", withData: false);
    }

    // CR-01: a junction that appears while the move runs fails it (5a): rolled back, with the link as the cause.
    [TestMethod, TestCategory("Wpf")]
    public void Move_WhenAJunctionAppearsAfterTheCopy_RollsBack_AndNamesTheLink()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("new");
        var outside = root.Combine("outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "thesis.docx"), "years of work");

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            SeedItemsTagAndFile(reloader, old);
            var settingsBefore = File.ReadAllBytes(locator.SettingsFilePath);
            var seen = RecordDialogs(firstDashboard);
            DataPathMoverTests.TemporaryJunction? link = null;
            DataPathMover.AfterCopyForTests = _ => link = DataPathMoverTests.LinkUnder(old, @"Files\link", outside);
            try
            {
                WpfTestHost.Click(OpenSettingsAndType(window, firstDashboard, target));
                WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
                var busy = seen.OfType<BusyDialogViewModel>().Single();
                Assert.IsTrue(PumpUntil(() => busy.IsCompleted), "the move ends");

                CollectionAssert.AreEqual(settingsBefore, File.ReadAllBytes(locator.SettingsFilePath));
                Assert.AreEqual(old, reloader.Startup!.DataPath);
                Assert.IsFalse(File.Exists(Path.Combine(target, StoreFile.FileName)), "the copy is removed");
                Assert.IsTrue(File.Exists(Path.Combine(old, ManagedFile)));
                Assert.AreEqual("years of work", File.ReadAllText(Path.Combine(outside, "thesis.docx")));
                var notice = ((DashboardViewModel)window.DataContext).Notifications.Last();
                Assert.AreEqual("The data could not be moved", notice.Title);
                Assert.AreEqual(ManagedFilesTree.LinkCause(link!.Path) + ". Your data is unchanged.", notice.Detail);
            }
            finally
            {
                DataPathMover.AfterCopyForTests = null;
                link?.Dispose();
            }
        });
    }

    private static void AssertRefusedForAJunction(string linkRelative, bool withData)
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("new", "Data");
        var outside = root.Combine("outside");
        Directory.CreateDirectory(Path.Combine(outside, "empty"));
        if (withData)
        {
            File.WriteAllText(Path.Combine(outside, "thesis.docx"), "years of work");
        }

        var outsideBefore = DirectorySnapshot.Capture(outside);

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            if (withData)
            {
                SeedItemsTagAndFile(reloader, old);
            }

            using var link = DataPathMoverTests.LinkUnder(old, linkRelative, outside);

            AssertRefused(reloader, locator, target, ManagedFilesTree.LinkCause(link.Path) + ". Your data is unchanged.");

            Assert.IsFalse(Directory.Exists(root.Combine("new")), "the folders the check created are gone");
            Assert.IsTrue(File.Exists(Path.Combine(old, StoreFile.FileName)), "the store stays");
            Assert.IsTrue(Directory.Exists(link.Path), "the junction stays");
            outsideBefore.AssertEqual(DirectorySnapshot.Capture(outside));
        });
    }

    // WR-02: the new store cannot be opened by the reload (damaged after the verification). The old data is the only good copy.
    [TestMethod, TestCategory("Wpf")]
    public void Move_WhenTheNewStoreCannotBeOpened_KeepsTheOldData_AndSaysSo()
    {
        AssertOldDataKept(
            (target, _) => Damage(Path.Combine(target, StoreFile.FileName)),
            StoreStatus.Unavailable);
    }

    // WR-02: settings.yaml cannot be read at the reload, so startup falls back to the default Data Path. That store opens, but it
    // is not the new folder.
    [TestMethod, TestCategory("Wpf")]
    public void Move_WhenTheReloadRunsOnAnotherDataPath_KeepsTheOldData_AndSaysSo()
    {
        AssertOldDataKept((_, locator) => File.WriteAllText(locator.SettingsFilePath, "{ not: [valid"), StoreStatus.Ready);
    }

    // WR-02, 3a: the empty old store stays when the new folder cannot be opened. 3a is silent beyond the unavailable notice.
    [TestMethod, TestCategory("Wpf")]
    public void NoData_Change_WhenTheNewStoreCannotBeOpened_KeepsTheOldStore()
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("new");

        DataPathReloadTests.RunReloader(root, old, (reloader, _) =>
        {
            var window = reloader.Window!;
            var dashboard = (DashboardViewModel)window.DataContext;
            reloader.BeforeReloadForTests = () => Damage(Path.Combine(target, StoreFile.FileName));

            WpfTestHost.Click(OpenSettingsAndType(window, dashboard, target));

            Assert.AreEqual(StoreStatus.Unavailable, reloader.Startup!.Status);
            Assert.IsTrue(File.Exists(Path.Combine(old, StoreFile.FileName)), "the old store is not removed");
        });
    }

    // Page-sized foreign bytes: a data file that cannot be opened.
    private static void Damage(string dataFile)
    {
        var garbage = new byte[8192];
        new Random(20261203).NextBytes(garbage);
        File.WriteAllBytes(dataFile, garbage);
    }

    private static void AssertOldDataKept(Action<string, SettingsLocator> breakTheNewLocation, StoreStatus afterReload)
    {
        using var root = new TempFolder();
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("new");

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            SeedItemsTagAndFile(reloader, old);
            var seen = RecordDialogs(firstDashboard);
            reloader.BeforeReloadForTests = () => breakTheNewLocation(target, locator);

            WpfTestHost.Click(OpenSettingsAndType(window, firstDashboard, target));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
            var busy = seen.OfType<BusyDialogViewModel>().Single();
            Assert.IsTrue(PumpUntil(() => busy.IsCompleted), "the move ends");

            Assert.AreEqual(afterReload, reloader.Startup!.Status);
            Assert.IsTrue(File.Exists(Path.Combine(old, StoreFile.FileName)), "the old store is kept");
            Assert.IsTrue(File.Exists(Path.Combine(old, ManagedFile)), "the old managed file is kept");
            var notice = ((DashboardViewModel)window.DataContext).Notifications.Last();
            Assert.AreEqual("The old data was kept", notice.Title);
            Assert.AreEqual($"The new folder {target} could not be opened. Nothing was removed from {old}.", notice.Detail);
        });
    }

    // A move into an existing target with an unrelated file, made to fail by the fault: settings.yaml, the old data and the target
    // are as before, the reload ran on the old Data Path and the new root shows the 5a notice. With createdSubfolder, the typed
    // target is a new folder inside the existing one: the 2a preparation creates it and the rollback removes it (Pitfall 20).
    private static void RunFailingMove(TempFolder root, Func<string, string, IDisposable?> fault, string? createdSubfolder = null, string? detailStart = null)
    {
        var old = root.Combine("old");
        Directory.CreateDirectory(old);
        var target = root.Combine("target");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "notes.txt"), "the USER's own file");
        var targetBefore = DirectorySnapshot.Capture(target);
        var typed = createdSubfolder is null ? target : Path.Combine(target, createdSubfolder);

        DataPathReloadTests.RunReloader(root, old, (reloader, locator) =>
        {
            var window = reloader.Window!;
            var firstDashboard = (DashboardViewModel)window.DataContext;
            var titlesBefore = SeedItemsTagAndFile(reloader, old);
            var managedBytes = File.ReadAllBytes(Path.Combine(old, ManagedFile));
            var settingsBefore = File.ReadAllBytes(locator.SettingsFilePath);

            // The store files change when the store is closed and reopened (checkpoint); their content is compared below.
            var oldBefore = DirectorySnapshot.Capture(old, StoreFile.FileName, StoreFile.LogFileName);

            var seen = new List<DialogViewModel>();
            firstDashboard.Dialogs.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(DialogHost.Current) && firstDashboard.Dialogs.Current is { } current)
                {
                    seen.Add(current);
                }
            };

            WpfTestHost.Click(OpenSettingsAndType(window, firstDashboard, typed));
            Assert.IsTrue(Directory.Exists(typed));
            Exception? escaped = null;
            using (fault(old, target))
            {
                try
                {
                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
                    var busy = seen.OfType<BusyDialogViewModel>().Single();
                    Assert.IsTrue(PumpUntil(() => busy.IsCompleted), "the move ends");
                }
                catch (Exception ex) when (ex is not AssertFailedException)
                {
                    escaped = ex;
                }
            }

            Assert.IsNull(escaped, "a failed move is handled, never thrown: " + escaped);
            CollectionAssert.AreEqual(settingsBefore, File.ReadAllBytes(locator.SettingsFilePath), "settings.yaml is unchanged");
            targetBefore.AssertEqual(DirectorySnapshot.Capture(target));
            oldBefore.AssertEqual(DirectorySnapshot.Capture(old, StoreFile.FileName, StoreFile.LogFileName));
            CollectionAssert.AreEqual(managedBytes, File.ReadAllBytes(Path.Combine(old, ManagedFile)));

            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.AreNotSame(firstDashboard, dashboard, "the app reloaded on the old Data Path");
            Assert.AreEqual(old, reloader.Startup!.DataPath);
            Assert.AreEqual(StoreStatus.Ready, reloader.Startup.Status);
            Assert.IsTrue(dashboard.Entries.Single(entry => entry.ActionId == ActionRegistry.DashboardShowBacklog.Id).IsEnabled, "the BACKLOG is available");
            CollectionAssert.AreEqual(titlesBefore, reloader.Services!.GetRequiredService<BacklogRepository>().GetOrderedBacklog().Select(item => item.Title).ToList());
            var notice = dashboard.Notifications.Last();
            Assert.AreEqual("The data could not be moved", notice.Title);
            Assert.IsTrue(notice.Detail.EndsWith(" Your data is unchanged.", StringComparison.Ordinal), notice.Detail);
            Assert.IsFalse(notice.Detail.Contains("..", StringComparison.Ordinal), notice.Detail);
            if (detailStart is not null)
            {
                StringAssert.StartsWith(notice.Detail, detailStart);
            }
        });
    }

    private static void AssertRefused(AppReloader reloader, SettingsLocator locator, string typed, string expectedDetail)
    {
        var window = reloader.Window!;
        var dashboard = (DashboardViewModel)window.DataContext;
        var settingsBefore = File.ReadAllBytes(locator.SettingsFilePath);

        WpfTestHost.Click(OpenSettingsAndType(window, dashboard, typed));

        Assert.IsFalse(dashboard.Dialogs.IsOpen, "no Move confirmation");
        Assert.AreSame(dashboard, window.DataContext, "no reload");
        var notice = dashboard.Notifications.Last();
        Assert.AreEqual("The Data Path was not changed", notice.Title);
        Assert.AreEqual(expectedDetail, notice.Detail);
        CollectionAssert.AreEqual(settingsBefore, File.ReadAllBytes(locator.SettingsFilePath), "settings.yaml is byte-identical");
    }

    // Two ITEMs (the second created comes first), one TAG and a managed file, written through the app's own services.
    internal static List<string> SeedItemsTagAndFile(AppReloader reloader, string dataPath)
    {
        var services = reloader.Services!;
        var backlog = services.GetRequiredService<BacklogService>();
        backlog.Create("First", "one");
        backlog.Create("Second", "two");
        services.GetRequiredService<TagService>().CreateOrRecolor("Work", "#3F4FA0");
        var managed = Path.Combine(dataPath, ManagedFile);
        Directory.CreateDirectory(Path.GetDirectoryName(managed)!);
        File.WriteAllBytes(managed, [80, 75, 3, 4, 1, 2, 3]);
        return services.GetRequiredService<BacklogRepository>().GetOrderedBacklog().Select(item => item.Title).ToList();
    }

    // Activates SETTINGS through its window command, types into the Data Path field and returns the Change button.
    internal static Button OpenSettingsAndType(System.Windows.Window window, DashboardViewModel dashboard, string text)
    {
        if (dashboard.ActivePage is not SettingsPageViewModel)
        {
            dashboard.CommandsByActionId[ActionRegistry.DashboardShowSetting.Id].Execute(null);
            WpfTestHost.DoEvents();
        }

        WpfTestHost.Find<TextBox>(window, "Settings.DataPath").Text = text;
        WpfTestHost.DoEvents();
        return WpfTestHost.Find<Button>(window, "Settings.ChangeDataPath");
    }

    // The move awaits background work; its continuations run on this dispatcher, so the test pumps it until done.
    internal static bool PumpUntil(Func<bool> condition, int milliseconds = 15000)
    {
        var clock = Stopwatch.StartNew();
        while (!condition())
        {
            if (clock.ElapsedMilliseconds > milliseconds)
            {
                return false;
            }

            WpfTestHost.DoEvents();
            Thread.Sleep(5);
        }

        WpfTestHost.DoEvents();
        return true;
    }
}
