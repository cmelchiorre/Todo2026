using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The dialog host is modal (D-08): it traps focus, restores it, blocks the mouse and silences the window shortcuts.
// These tests run in-process; a real keyboard and mouse are covered by the human check and by the plan 02-08 smoke.
[TestClass]
public sealed class DialogOverlayTests
{
    [TestMethod, TestCategory("Wpf")]
    public void Tab_StaysInsideTheDialogPanel()
    {
        MainWindowHost.Run(window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            var overlay = WpfTestHost.Find<UserControl>(window, "Dialog.Overlay");
            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Focus();
            WpfTestHost.DoEvents();

            for (var step = 0; step < 6; step++)
            {
                var focused = (UIElement)FocusManager.GetFocusedElement(window);
                focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                var now = FocusManager.GetFocusedElement(window) as DependencyObject;
                Assert.IsNotNull(now, $"step {step}");
                Assert.IsTrue(IsInside(now, overlay), $"focus left the dialog at step {step}: {now}");
            }

            for (var step = 0; step < 6; step++)
            {
                var focused = (UIElement)FocusManager.GetFocusedElement(window);
                focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Down));
                Assert.IsTrue(IsInside((DependencyObject)FocusManager.GetFocusedElement(window), overlay), $"arrow step {step}");
            }
        });
    }

    // UAT gap 1: Tab visits only the dialog's controls, never the panel or the element that hosts the dialog view.
    [TestMethod, TestCategory("Wpf")]
    public void TabWithATitle_CyclesTitleDescriptionCancelCreate()
    {
        MainWindowHost.Run(window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "Pay rent";
            title.Focus();
            WpfTestHost.DoEvents();

            AssertTabOrder(window, "Capture.Description", "Capture.Cancel", "Capture.Create", "Capture.Title");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TabWithABlankTitle_SkipsTheDisabledCreate()
    {
        MainWindowHost.Run(window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "";
            title.Focus();
            WpfTestHost.DoEvents();

            AssertTabOrder(window, "Capture.Description", "Capture.Cancel", "Capture.Title");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ArchiveDialog_TabCyclesCancelDeleteArchive()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            _ = dashboard.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Pay rent"));
            WpfTestHost.DoEvents();

            WpfTestHost.Find<Button>(window, "ArchiveDialog.Archive").Focus();
            WpfTestHost.DoEvents();

            AssertTabOrder(window, "ArchiveDialog.Cancel", "ArchiveDialog.Delete", "ArchiveDialog.Archive");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Focus_ReturnsToTheNewItemButton_AfterCancel()
    {
        MainWindowHost.Run(window =>
        {
            var newItem = WpfTestHost.Find<Button>(window, "Backlog.NewItem");
            newItem.Focus();
            WpfTestHost.DoEvents();

            WpfTestHost.Click(newItem);
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Cancel"));
            WpfTestHost.DoEvents();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.AreSame(newItem, FocusManager.GetFocusedElement(window), "logical focus is back on New item");
            if (window.IsActive)
            {
                Assert.IsTrue(newItem.IsKeyboardFocused, "keyboard focus is back on New item");
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Focus_FallsBackToThePage_WhenTheInvokerIsGone()
    {
        MainWindowHost.Run(window =>
        {
            var page = WpfTestHost.Find<UserControl>(window, "Page.Backlog");
            var host = (Grid)page.Content;
            var temporary = new Button { Content = "Temporary" };
            host.Children.Add(temporary);
            WpfTestHost.DoEvents();
            temporary.Focus();
            WpfTestHost.DoEvents();

            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId[ActionRegistry.BacklogCreateItem.Id].Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));

            host.Children.Remove(temporary);
            WpfTestHost.DoEvents();
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Cancel"));
            WpfTestHost.DoEvents();

            var focused = FocusManager.GetFocusedElement(window) as DependencyObject;
            Assert.IsNotNull(focused, "something has focus");
            Assert.IsTrue(HasAncestorNamed(focused, "PagePanel"), $"focus is inside the page panel: {focused}");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Scrim_CoversTheMenu()
    {
        MainWindowHost.Run(window =>
        {
            var navigation = WpfTestHost.Find<RadioButton>(window, "Nav.Backlog");
            var beforeDialog = HitAtCentre(window, navigation);
            Assert.IsTrue(IsInside(beforeDialog!, navigation), "without a dialog the menu entry is hit: " + Chain(beforeDialog));

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            var overlay = WpfTestHost.Find<UserControl>(window, "Dialog.Overlay");

            var hit = HitAtCentre(window, navigation);
            Assert.IsNotNull(hit);
            Assert.IsTrue(IsInside(hit, overlay), $"the scrim absorbs the click over the menu: {hit}");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void WindowShortcuts_CannotExecute_WhileADialogIsOpen()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var ids = ActionRegistry.Dashboard.Select(a => a.Id).Append(ActionRegistry.BacklogCreateItem.Id).ToArray();
            foreach (var id in ids)
            {
                Assert.IsTrue(dashboard.CommandsByActionId[id].CanExecute(null), $"{id} before");
            }

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            foreach (var id in ids)
            {
                Assert.IsFalse(dashboard.CommandsByActionId[id].CanExecute(null), $"{id} while the dialog is open");
            }

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Cancel"));
            foreach (var id in ids)
            {
                Assert.IsTrue(dashboard.CommandsByActionId[id].CanExecute(null), $"{id} after Cancel");
            }
        });
    }

    // MoveFocus(Next) runs the same KeyboardNavigation logic as the Tab key. Every step must land on an element with
    // the expected automation id; a ContentControl with an empty id is the container stop of UAT gap 1.
    private static void AssertTabOrder(Window window, params string[] expectedIds)
    {
        for (var step = 0; step < expectedIds.Length; step++)
        {
            var focused = (UIElement)FocusManager.GetFocusedElement(window);
            focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            var now = FocusManager.GetFocusedElement(window) as DependencyObject;
            Assert.IsNotNull(now, $"step {step}: nothing has focus");
            var id = AutomationProperties.GetAutomationId(now);
            Assert.AreEqual(expectedIds[step], id, $"step {step}: focus is on {now.GetType().Name} with id '{id}'");
        }
    }

    private static DependencyObject? HitAtCentre(Window window, FrameworkElement target)
    {
        window.UpdateLayout();
        var centre = target.TranslatePoint(new Point(target.ActualWidth / 2, target.ActualHeight / 2), window);

        // InputHitTest honours Visibility and IsHitTestVisible like the mouse does; VisualTreeHelper.HitTest does not.
        return window.InputHitTest(centre) as DependencyObject;
    }

    private static string Chain(DependencyObject? node)
    {
        var parts = new List<string>();
        for (var current = node; current is not null; current = GetParent(current))
        {
            parts.Add(current.GetType().Name);
        }

        return string.Join(" < ", parts);
    }

    private static bool IsInside(DependencyObject node, DependencyObject ancestor)
    {
        for (var current = node; current is not null; current = GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAncestorNamed(DependencyObject node, string name)
    {
        for (var current = node; current is not null; current = GetParent(current))
        {
            if (current is FrameworkElement { Name: var elementName } && elementName == name)
            {
                return true;
            }
        }

        return false;
    }

    // Visual parent for visuals; logical parent for the rest (a focused TextBox content element, for instance).
    private static DependencyObject? GetParent(DependencyObject node) =>
        (node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : null)
        ?? LogicalTreeHelper.GetParent(node);
}
