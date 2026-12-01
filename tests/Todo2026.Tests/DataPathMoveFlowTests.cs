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
using Todo2026.Core.Settings;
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
