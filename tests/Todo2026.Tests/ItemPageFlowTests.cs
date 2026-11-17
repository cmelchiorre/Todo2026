using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Close ITEM PAGE and the window close in the real window and the real composition (ITEM-20, D-05, D-08).
[TestClass]
public sealed class ItemPageFlowTests
{
    // Creates "Pay rent" through the capture dialog; the new ITEM opens on the ITEM PAGE.
    private static void CreateAndOpen(Window window, string title = "Pay rent")
    {
        WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
        WpfTestHost.Find<TextBox>(window, "Capture.Title").Text = title;
        WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Create"));
        Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));
    }

    private static string FirstCardName(Window window) =>
        AutomationProperties.GetName(WpfTestHost.Find<UserControl>(window, "Backlog.Card"));

    [TestMethod, TestCategory("Wpf")]
    public void EscWithChanges_AsksFirst_DiscardReturnsToTheBacklogWithThePersistedTitle()
    {
        MainWindowHost.Run((window, provider) =>
        {
            CreateAndOpen(window);
            WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text = "Pay the rent";

            WpfTestHost.PressKey(window, Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), "the page is still open behind the dialog");
            Assert.AreEqual("Unsaved changes", WpfTestHost.Find<TextBlock>(window, "UnsavedDialog.Heading").Text);
            var save = WpfTestHost.Find<Button>(window, "UnsavedDialog.Save");
            Assert.AreSame(save, FocusManager.GetFocusedElement(window), "Save has the initial focus");

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "UnsavedDialog.Discard"));
            WpfTestHost.DoIdle();

            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"));
            Assert.IsFalse(WpfTestHost.Exists(window, "Page.Item"));
            Assert.AreEqual("Pay rent", FirstCardName(window));
            var stored = provider.GetRequiredService<ItemRepository>().GetAll().Single();
            Assert.AreEqual("Pay rent", stored.Title, "Discard wrote nothing");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CloseButtonWithChanges_SaveChoice_ReturnsWithTheUpdatedCard()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window);
            WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text = "Pay the rent";

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Close"));
            Assert.IsTrue(WpfTestHost.Exists(window, "UnsavedDialog.Heading"), "the \"×\" asks first");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "UnsavedDialog.Save"));
            WpfTestHost.DoIdle();

            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"));
            Assert.IsFalse(WpfTestHost.Exists(window, "Page.Item"));
            Assert.AreEqual("Pay the rent", FirstCardName(window));
        });
    }

    // A closed window has no presentation source any more.
    private static bool IsOpen(Window window) => PresentationSource.FromVisual(window) is not null;

    [TestMethod, TestCategory("Wpf")]
    public void ClosingTheWindowWithChanges_AsksFirst_CancelKeepsItOpen()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window);
            WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text = "Pay the rent";

            window.Close();
            WpfTestHost.DoIdle();

            Assert.IsTrue(IsOpen(window), "the window is still shown");
            Assert.AreEqual("Unsaved changes", WpfTestHost.Find<TextBlock>(window, "UnsavedDialog.Heading").Text);

            // A second close request (Alt+F4 again) while the dialog is open changes nothing.
            window.Close();
            WpfTestHost.DoIdle();
            Assert.IsTrue(IsOpen(window));
            Assert.IsTrue(WpfTestHost.Exists(window, "UnsavedDialog.Heading"));

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "UnsavedDialog.Cancel"));
            WpfTestHost.DoIdle();

            Assert.IsTrue(IsOpen(window), "Cancel keeps the window open");
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));
            Assert.AreEqual("Pay the rent", WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text, "the draft is intact");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ClosingTheWindowWithChanges_DiscardClosesIt_AndWritesNothing()
    {
        MainWindowHost.Run((window, provider) =>
        {
            CreateAndOpen(window);
            WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text = "Pay the rent";

            window.Close();
            WpfTestHost.DoIdle();
            Assert.IsTrue(IsOpen(window));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "UnsavedDialog.Discard"));
            WpfTestHost.DoIdle();

            Assert.IsFalse(IsOpen(window), "the window closed");
            Assert.AreEqual("Pay rent", provider.GetRequiredService<ItemRepository>().GetAll().Single().Title);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ClosingTheWindowWithChanges_SaveSavesThenCloses()
    {
        MainWindowHost.Run((window, provider) =>
        {
            CreateAndOpen(window);
            WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text = "Pay the rent";

            window.Close();
            WpfTestHost.DoIdle();
            Assert.IsTrue(IsOpen(window));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "UnsavedDialog.Save"));
            WpfTestHost.DoIdle();

            Assert.IsFalse(IsOpen(window), "the window closed");
            Assert.AreEqual("Pay the rent", provider.GetRequiredService<ItemRepository>().GetAll().Single().Title);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ClosingTheWindowWithoutChanges_ClosesAtOnce()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window);

            window.Close();
            WpfTestHost.DoIdle();

            Assert.IsFalse(IsOpen(window), "no unsaved changes: the window closes at once");
        });

        MainWindowHost.Run(window =>
        {
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"));

            window.Close();
            WpfTestHost.DoIdle();

            Assert.IsFalse(IsOpen(window), "the BACKLOG closes at once too");
        });
    }

    // ITEM-09 tracer: Reminder control -> editor dialog -> draft -> Save -> a fresh BACKLOG card that carries it.
    [TestMethod, TestCategory("Wpf")]
    public void ReminderSetInTheEditor_IsSaved_AndTheCardCarriesIt()
    {
        MainWindowHost.Run((window, provider) =>
        {
            CreateAndOpen(window);
            var dashboard = (DashboardViewModel)window.DataContext;
            var page = (ItemPageViewModel)dashboard.ActivePage!;
            var today = DateOnly.FromDateTime(page.TodayDisplayDate);
            var reminderButton = WpfTestHost.Find<Button>(window, "ItemPage.Reminder");
            Assert.AreEqual("", AutomationProperties.GetItemStatus(reminderButton), "no Reminder yet: icon only");

            WpfTestHost.Click(reminderButton);
            WpfTestHost.DoIdle();
            Assert.AreEqual("Reminder", WpfTestHost.Find<TextBlock>(window, "ReminderDialog.Heading").Text);
            Assert.IsFalse(WpfTestHost.Exists(window, "ReminderDialog.Clear"), "no Reminder, nothing to clear");
            WpfTestHost.Find<Calendar>(window, "ReminderDialog.Calendar").SelectedDate = today.ToDateTime(TimeOnly.MinValue);
            WpfTestHost.Find<TextBox>(window, "ReminderDialog.Interval").Text = "7";
            WpfTestHost.DoEvents();
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ReminderDialog.Confirm"));
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "the editor closed");
            Assert.AreEqual(DateText.Format(today) + ", every 7 days", AutomationProperties.GetItemStatus(reminderButton));

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Save"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Close"));
            WpfTestHost.DoIdle();

            var stored = provider.GetRequiredService<ItemRepository>().GetAll().Single();
            Assert.AreEqual(today, stored.Reminder!.Date);
            Assert.AreEqual(7, stored.Reminder.IntervalDays);
            var card = ((BacklogPageViewModel)dashboard.ActivePage!).Items[0];
            Assert.IsTrue(card.HasExpiredReminder, "a Reminder of today is expired");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EscWithChanges_CancelKeepsThePageAndTheDraft()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window);
            WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text = "Pay the rent";

            WpfTestHost.PressKey(window, Key.Escape);
            WpfTestHost.DoIdle();
            Assert.IsTrue(WpfTestHost.Exists(window, "UnsavedDialog.Heading"));

            WpfTestHost.PressKey((IInputElement)FocusManager.GetFocusedElement(window), Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "Esc in the dialog closed it");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), "the page stays");
            Assert.AreEqual("Pay the rent", WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text);
            var dashboard = (DashboardViewModel)window.DataContext;
            Assert.IsTrue(((ItemPageViewModel)dashboard.ActivePage!).HasChanges);
        });
    }
}
