using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The button path of Create New ITEM through the real composition root and the real window (BKLG-03, BKLG-04).
[TestClass]
public sealed class CreateItemFlowTests
{
    [TestMethod, TestCategory("Wpf")]
    public void NewItemButton_CreatesTheItemFirst_AndItPersists()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();

        RunInMainWindow(appData, baseDirectory, window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            WpfTestHost.DoIdle();

            // Create New ITEM step 2: the ITEM PAGE on a new draft, Save disabled, the menu hidden.
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            var save = WpfTestHost.Find<Button>(window, "ItemPage.Save");
            Assert.IsFalse(save.IsEnabled, "empty Title");
            WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text = "Pay rent";
            WpfTestHost.Click(save);
            Assert.IsFalse(WpfTestHost.Exists(window, "Nav.Backlog"));
            Assert.IsFalse(WpfTestHost.Exists(window, "Nav.Archive"));
            Assert.IsFalse(WpfTestHost.Exists(window, "Nav.Settings"));

            // Close returns to a fresh BACKLOG with the menu back and the new ITEM first.
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Close"));

            Assert.IsFalse(WpfTestHost.Exists(window, "Page.Item"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Nav.Backlog"));
            Assert.IsTrue(WpfTestHost.Find<RadioButton>(window, "Nav.Backlog").IsChecked);
            var firstCard = WpfTestHost.Find<UserControl>(window, "Backlog.Card");
            Assert.AreEqual("Pay rent", AutomationProperties.GetName(firstCard));
        });

        // A new start on the same folders: the ITEM is still first, OPEN and Medium.
        var reopened = StartUp(appData, baseDirectory);
        try
        {
            var first = new BacklogRepository(reopened.Database!).GetOrderedBacklog()[0];
            Assert.AreEqual("Pay rent", first.Title);
            Assert.AreEqual(ItemStatus.Open, first.Status);
            Assert.AreEqual(Priority.Medium, first.Priority);
        }
        finally
        {
            reopened.Database?.Dispose();
        }
    }

    // The tracer of Phase 3: type on the ITEM PAGE, Save with the button, and the BACKLOG card shows the saved Title.
    [TestMethod, TestCategory("Wpf")]
    public void EditedTitle_SavedWithTheSaveButton_ShowsOnTheCard()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();

        RunInMainWindow(appData, baseDirectory, window =>
        {
            NewItems.CreateAndOpen(window, "Pay rent");

            var save = WpfTestHost.Find<Button>(window, "ItemPage.Save");
            Assert.IsFalse(save.IsEnabled, "nothing changed yet");

            WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text = "Pay the rent";
            WpfTestHost.Find<TextBox>(window, "ItemPage.Description").Text = "By the 5th";
            Assert.IsTrue(save.IsEnabled);

            WpfTestHost.Click(save);

            var dashboard = (DashboardViewModel)window.DataContext;
            var page = (ItemPageViewModel)dashboard.ActivePage!;
            Assert.IsFalse(page.HasChanges);
            Assert.IsFalse(save.IsEnabled, "Save is disabled after a Save");

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Close"));

            var firstCard = WpfTestHost.Find<UserControl>(window, "Backlog.Card");
            Assert.AreEqual("Pay the rent", AutomationProperties.GetName(firstCard));
        });

        var reopened = StartUp(appData, baseDirectory);
        try
        {
            var first = new BacklogRepository(reopened.Database!).GetOrderedBacklog()[0];
            Assert.AreEqual("Pay the rent", first.Title);
            Assert.AreEqual("By the 5th", first.Description);
            Assert.AreEqual(DateOnly.FromDateTime(DateTime.Now), first.LastModifiedDate);
        }
        finally
        {
            reopened.Database?.Dispose();
        }
    }

    // D-01: a blank Title stays in the draft, with a calm message under the Title and Save disabled.
    [TestMethod, TestCategory("Wpf")]
    public void BlankTitle_ShowsTheRequiredPill_OnThePage()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();

        RunInMainWindow(appData, baseDirectory, window =>
        {
            NewItems.CreateAndOpen(window, "Pay rent");
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            var save = WpfTestHost.Find<Button>(window, "ItemPage.Save");
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.TitleRequired"), "a valid Title shows no message");

            title.Text = "";

            Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.TitleRequired"));
            Assert.AreEqual("A title is required to save.", WpfTestHost.Find<TextBlock>(window, "ItemPage.TitleRequired").Text);
            Assert.IsFalse(save.IsEnabled, "Save is disabled while the Title is blank");
            Assert.AreEqual("A title is required to save.", save.ToolTip);

            title.Text = "P";

            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.TitleRequired"), "the message is gone with a visible character");
            Assert.IsTrue(save.IsEnabled);
        });
    }

    private static StartupResult StartUp(TempFolder appData, TempFolder baseDirectory) =>
        new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();

    // Starts the app in a temp environment, shows the real main window on the shared WPF thread and disposes everything.
    private static void RunInMainWindow(TempFolder appData, TempFolder baseDirectory, Action<Window> body)
    {
        var startup = StartUp(appData, baseDirectory);
        try
        {
            WpfTestHost.Run(() =>
            {
                using var provider = CompositionRoot.Build(startup);
                var window = provider.GetRequiredService<MainWindow>();
                window.Show();
                try
                {
                    WpfTestHost.DoEvents();
                    body(window);
                }
                finally
                {
                    window.Close();
                }
            });
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }
}
