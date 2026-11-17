using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The ITEM PAGE in the real window: the page history buttons, the focus visits of the text fields and the native undo
// that stays inside one visit (D-04). Modified gestures cannot be raised in-process (KeyGesture.Matches reads the physical
// modifier state), so the window binding is located and its command executed.
[TestClass]
public sealed class ItemPageViewTests
{
    [TestMethod, TestCategory("Wpf")]
    public void EditTitle_LeaveTheField_UndoButtonRestoresIt_RedoButtonReappliesIt()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            var description = WpfTestHost.Find<TextBox>(window, "ItemPage.Description");

            title.Focus();
            WpfTestHost.DoEvents();
            title.Text = "Pay the rent";
            description.Focus();
            WpfTestHost.DoEvents();

            var undo = WpfTestHost.Find<Button>(window, "History.Undo");
            var redo = WpfTestHost.Find<Button>(window, "History.Redo");
            Assert.IsTrue(undo.IsEnabled, "leaving the field recorded one step");
            Assert.AreEqual("Undo: Edit title", undo.ToolTip);
            Assert.IsFalse(redo.IsEnabled);

            WpfTestHost.Click(undo);
            Assert.AreEqual("Pay rent", title.Text, "Undo brings the persisted Title back");
            Assert.IsFalse(title.CanUndo, "native undo is empty after a page Undo");
            Assert.IsTrue(redo.IsEnabled);
            Assert.AreEqual("Redo: Edit title", redo.ToolTip);

            WpfTestHost.Click(redo);
            Assert.AreEqual("Pay the rent", title.Text, "Redo brings the typed Title again");
        });
    }

    // Creates an ITEM through the capture dialog and leaves the window on its ITEM PAGE.
    private static void CreateAndOpen(MainWindow window, string title)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        dashboard.CommandsByActionId["Backlog.CreateItem"].Execute(null);
        WpfTestHost.DoEvents();
        var capture = WpfTestHost.Find<TextBox>(window, "Capture.Title");
        capture.Text = title;
        WpfTestHost.PressKey(capture, Key.Enter);
        WpfTestHost.DoEvents();
        Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));
    }
}
