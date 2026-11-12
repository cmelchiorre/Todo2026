using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Ctrl+N, Enter and Esc through the real composition (BKLG-17). The modified gesture Ctrl+N cannot be raised in-process
// (KeyGesture.Matches reads the physical modifier state), so the window binding is located and its command executed.
[TestClass]
public sealed class KeyboardFlowTests
{
    [TestMethod, TestCategory("Wpf")]
    public void CtrlN_Enter_Esc_CreateOpenAndCloseTheItem()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var ctrlN = WindowBindingFor(window, Key.N, ModifierKeys.Control);
            Assert.AreSame(dashboard.CommandsByActionId["Backlog.CreateItem"], ctrlN.Command);

            ctrlN.Command.Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));

            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "Pay rent";
            WpfTestHost.PressKey(title, Key.Enter);

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), "Enter in the Title field created the ITEM and opened it");
            Assert.AreEqual("Pay rent", WpfTestHost.Find<TextBlock>(window, "ItemPage.Title").Text);

            WpfTestHost.PressKey(window, Key.Escape);

            Assert.IsFalse(WpfTestHost.Exists(window, "Page.Item"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"));
            var firstCard = WpfTestHost.Find<UserControl>(window, "Backlog.Card");
            Assert.AreEqual("Pay rent", AutomationProperties.GetName(firstCard));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EnterWithABlankTitle_DoesNothing()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId["Backlog.CreateItem"].Execute(null);
            WpfTestHost.DoEvents();

            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "   ";
            WpfTestHost.PressKey(title, Key.Enter);

            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"), "the dialog stays open");
            Assert.IsFalse(WpfTestHost.Exists(window, "Page.Item"));
            Assert.IsFalse(WpfTestHost.Exists(window, "Backlog.Card"), "no ITEM was created");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EscInTheDialog_CancelsTheDialog_AndStaysOnTheBacklog()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId["Backlog.CreateItem"].Execute(null);
            WpfTestHost.DoEvents();

            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "Typed but cancelled";
            WpfTestHost.PressKey(title, Key.Escape);

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "Esc cancelled the dialog");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"), "Esc never reached EditItem.Close");
            Assert.IsFalse(WpfTestHost.Exists(window, "Backlog.Card"));
            Assert.IsFalse(dashboard.IsItemPageOpen);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CtrlNWhileTheDialogIsOpen_DoesNotOpenASecondDialog()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var ctrlN = WindowBindingFor(window, Key.N, ModifierKeys.Control);
            ctrlN.Command.Execute(null);
            WpfTestHost.DoEvents();
            var first = dashboard.Dialogs.Current;
            Assert.IsNotNull(first);

            Assert.IsFalse(ctrlN.Command.CanExecute(null), "Ctrl+N cannot execute behind a dialog");
            if (ctrlN.Command.CanExecute(null))
            {
                ctrlN.Command.Execute(null);
            }

            Assert.AreSame(first, dashboard.Dialogs.Current);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CtrlShiftN_HasNoBinding()
    {
        MainWindowHost.Run(window =>
        {
            var bindings = window.InputBindings.OfType<KeyBinding>()
                .Where(binding => binding.Key == Key.N)
                .ToList();

            Assert.AreEqual(1, bindings.Count);
            Assert.AreEqual(ModifierKeys.Control, bindings[0].Modifiers);
        });
    }

    private static KeyBinding WindowBindingFor(Window window, Key key, ModifierKeys modifiers)
    {
        var matches = window.InputBindings.OfType<KeyBinding>()
            .Where(binding => binding.Key == key && binding.Modifiers == modifiers)
            .ToList();
        Assert.AreEqual(1, matches.Count, $"exactly one window binding for {modifiers}+{key}");
        return matches[0];
    }
}
