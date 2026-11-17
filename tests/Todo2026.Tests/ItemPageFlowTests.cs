using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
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
}
