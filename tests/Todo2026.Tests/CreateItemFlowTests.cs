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
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));

            WpfTestHost.Find<TextBox>(window, "Capture.Title").Text = "Pay rent";
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Create"));

            // Create New ITEM step 7: the new ITEM opens on the ITEM PAGE with the menu hidden.
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));
            Assert.AreEqual("Pay rent", WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text);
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
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            WpfTestHost.Find<TextBox>(window, "Capture.Title").Text = "Pay rent";
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Create"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));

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
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            WpfTestHost.Find<TextBox>(window, "Capture.Title").Text = "Pay rent";
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Create"));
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

    [TestMethod, TestCategory("Wpf")]
    public void CreateButton_IsDisabled_UntilTheTitleHasAVisibleCharacter()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();

        RunInMainWindow(appData, baseDirectory, window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            var create = WpfTestHost.Find<Button>(window, "Capture.Create");
            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            Assert.IsFalse(create.IsEnabled, "empty Title");

            title.Text = "   ";
            Assert.IsFalse(create.IsEnabled, "spaces only");

            title.Text = "\t";
            Assert.IsFalse(create.IsEnabled, "tab only");

            title.Text = " a ";
            Assert.IsTrue(create.IsEnabled, "one visible character with surrounding spaces");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CancelButton_ClosesTheDialog_AndCreatesNothing()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();

        RunInMainWindow(appData, baseDirectory, window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            WpfTestHost.Find<TextBox>(window, "Capture.Title").Text = "Typed";
            WpfTestHost.Find<TextBox>(window, "Capture.Description").Text = "Never stored";

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Cancel"));

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.IsFalse(WpfTestHost.Exists(window, "Backlog.Card"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Backlog.EmptyState"));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TitleField_HasInitialFocus()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();

        RunInMainWindow(appData, baseDirectory, window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            WpfTestHost.DoEvents();

            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            Assert.AreSame(title, FocusManager.GetFocusedElement(window), "logical focus is in the Title field");

            // Real keyboard focus needs an interactive desktop (research A7); assert it when the window is active.
            if (window.IsActive)
            {
                Assert.IsTrue(title.IsKeyboardFocused, "keyboard focus is in the Title field");
            }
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
